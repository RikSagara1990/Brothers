using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

[CreateAssetMenu(fileName = "GameSettings", menuName = "Installers/GameSettings")]
public class GameSettings : ScriptableObjectInstaller<GameSettings>
{
    public int MaxBuildingLv = 25;
    public Material BuildingPreviewMat;
    public Material BuildingStandartMat;
    public Sprite buildingIcon;
    public Sprite addCharacterIcon;
    [SerializeField] private int squadHeroMultiplyCount = 10;
    [SerializeField] private int heroTankBonus = 50;
    [SerializeField] private int heroRangedBonus = 25;
    [SerializeField] private int heroSupportBonus = 10;
    [SerializeField] private float heroCommonMultiply = 0.0175f;
    [SerializeField] private float heroRareMultiply = 0.025f;
    [SerializeField] private float heroEpicMultiply = 0.03f;
    [SerializeField] private float heroTankDefHpCoefficient = 0.75f;
    [SerializeField] private float heroRangerAtkCoefficient = 0.75f;
    [SerializeField] private float heroSupportHPDefCoefficient = 0.5f;
    [SerializeField] private int battleSurvivorsRate = 20;
    public static float CharacterSpeed = 9;
    public static float SquadSpeedMultiplier = 0.1f;
    public static int SquadHeroCount = 3;
    public static int SquadWarriorViewCountForSlot = 5;
    public const float SquadLineXDistance = 5f;
    public const float SquadLineZDistance = 5f;
    public const float TalkPause = 0.1f;
    public const int BaseProfessionExpirience = 50;
    public const float WorkerEpicModifier = 1.6f;
    public const float WorkerRareModifier = 1.3f;
    public const float WorkerCommonModifier = 1f;
    public const float BuildingResourceUpdateTIme = 1f;
    public const int MaxWarriorsCount = 100000;
    public const float AttackTimeInSecond = 2f;
    public const float ProfessionProductMultiply = 0.5f;

    public int CalculateBuildingTime(int constructionTime, int buildingLevel)
    {
        return (int)Math.Ceiling(constructionTime * Math.Pow(1.2, buildingLevel - 1));
    }

    public int CalculateBuildingCost(int basicCost, int buildingLevel)
    {
        return (int)Math.Ceiling(basicCost * Math.Pow(1.35, buildingLevel - 1));
    }

    public int GetMaxProfessionExperience(int level, RareType rare)
    {
        float workerRareModifier;
        switch (rare)
        {
            case RareType.epic:
                workerRareModifier = WorkerEpicModifier;
                break;
            case RareType.rare:
                workerRareModifier = WorkerRareModifier;
                break;
            default:
                workerRareModifier = WorkerCommonModifier;
                break;
        }

        return (int)(BaseProfessionExpirience * Mathf.Pow(level, 1.8f) * workerRareModifier);
    }

    public int GetMaxTrainTroops(int baseCount, int buildingLv)
    {
        return Mathf.FloorToInt(baseCount * (1 + 0.02f * buildingLv));
    }

    public int GetMaxWarriorCount(int baseCount, int buildingLv)
    {
        if (buildingLv < 1) return 0;

        double soldiers = baseCount * Math.Pow(1.3105, buildingLv - 1);
        return (int)Math.Round(soldiers);
    }

    public int GetSquadCount(HeroModel heroModel, HeroController heroController)
    {
        int classBonus = 0;
        if (heroModel.GetClass == CharacterClass.Tank)
            classBonus = heroTankBonus;
        else if (heroModel.GetClass == CharacterClass.Support)
            classBonus = heroSupportBonus;
        else if (heroModel.GetClass == CharacterClass.Ranged)
            classBonus = heroRangedBonus;

        return heroModel.GetBaseSquadCount + (heroController.Level * squadHeroMultiplyCount) + classBonus;
    }

    private float GetHeroRareMultiply(HeroModel heroModel, int level)
    {
        switch (heroModel.GetRareType)
        {
            case RareType.rare:
                return heroRareMultiply * level;
            case RareType.epic:
                return heroEpicMultiply * level;
            default:
                return heroCommonMultiply * level;
        }
    }

    public int GetHeroAttackStat(HeroModel heroModel, int level)
    {
        float rareMultiply = GetHeroRareMultiply(heroModel, level);

        float classCoefficient = 0f;
        if (heroModel.GetClass == CharacterClass.Ranged)
            classCoefficient = heroRangerAtkCoefficient;

        return (int)(heroModel.GetBaseAttack * (rareMultiply + classCoefficient));
    }

    public int GetHeroDefStat(HeroModel heroModel, int level)
    {
        float rareMultiply = GetHeroRareMultiply(heroModel, level);

        float classCoefficient = 0f;
        if (heroModel.GetClass == CharacterClass.Tank)
            classCoefficient = heroTankDefHpCoefficient;
        else if (heroModel.GetClass == CharacterClass.Support)
            classCoefficient = heroSupportHPDefCoefficient;

        return (int)(heroModel.GetBaseDef * (rareMultiply + classCoefficient));
    }

    public int GetHeroHpStat(HeroModel heroModel, int level)
    {
        float rareMultiply = GetHeroRareMultiply(heroModel, level);

        float classCoefficient = 0f;
        if (heroModel.GetClass == CharacterClass.Tank)
            classCoefficient = heroTankDefHpCoefficient;
        else if (heroModel.GetClass == CharacterClass.Support)
            classCoefficient = heroSupportHPDefCoefficient;

        return (int)(heroModel.GetBaseHp * (rareMultiply + classCoefficient));
    }

    public static List<KeyValuePair<WarriorModel, int>> CalculateWarriorViewCount(List<KeyValuePair<WarriorModel, int>> currentWarriorsSlot, int countForOneObject)
    {
        List<KeyValuePair<WarriorModel, int>> pairsModelIconsCount = new();
        int warriorCount = 0;
        int allWarriorIconsCount = 0;

        foreach (KeyValuePair<WarriorModel, int> warriors in currentWarriorsSlot)
        {
            int iconCount = warriors.Value / countForOneObject;
            if (iconCount == 0)
                iconCount = 1;
            pairsModelIconsCount.Add(new KeyValuePair<WarriorModel, int>(warriors.Key, iconCount));
            warriorCount += warriors.Value;
            allWarriorIconsCount += iconCount;
        }

        pairsModelIconsCount = pairsModelIconsCount.OrderByDescending(w => w.Value).ToList();
        if (pairsModelIconsCount.Count > GameSettings.SquadWarriorViewCountForSlot)
        {
            for (int i = pairsModelIconsCount.Count - 1; i > GameSettings.SquadWarriorViewCountForSlot; i++)
            {
                allWarriorIconsCount -= pairsModelIconsCount[i].Value;
                pairsModelIconsCount.RemoveAt(i);
            }
        }

        while (allWarriorIconsCount > GameSettings.SquadWarriorViewCountForSlot)
        {
            int extraIconCount = allWarriorIconsCount - GameSettings.SquadWarriorViewCountForSlot;
            for (int i = pairsModelIconsCount.Count - 1; i > -1 && allWarriorIconsCount > GameSettings.SquadWarriorViewCountForSlot; i--)
            {
                if (pairsModelIconsCount[i].Value == 1)
                    continue;

                KeyValuePair<WarriorModel, int> pairModelIconsCount = pairsModelIconsCount[i];
                pairsModelIconsCount[i] = new KeyValuePair<WarriorModel, int>(pairModelIconsCount.Key, pairModelIconsCount.Value - 1);
                allWarriorIconsCount -= 1;
            }
        }

        return pairsModelIconsCount;
    }

    public static float GetWarriorAttackMultiply(TypeBySquadTurn attackingType, TypeBySquadTurn defendingType)
    {
        if (attackingType == TypeBySquadTurn.Tank && defendingType == TypeBySquadTurn.Ranged)
            return 1.5f;
        else if (attackingType == TypeBySquadTurn.Ranged && defendingType == TypeBySquadTurn.Assault)
            return 1.6f;
        else if (attackingType == TypeBySquadTurn.Assault && defendingType == TypeBySquadTurn.Tank)
            return 1.4f;

        return 1f;
    }

    public static int CalculateIncreasedResourceExtraction(int baseCount, int buildingLevel)
    {
        return (int)Math.Floor(baseCount * Math.Pow(1.25, buildingLevel - 1));
    }

    public BattleData CalculateBattle(SquadController attackingSquad, SquadController defendingSquad)
    {
        BattleSquadValue attackingSquadValue = new(attackingSquad, this);
        BattleSquadValue defendingSquadValue = new(defendingSquad, this);
        BattleData battleData = new();
        List<string> battleLog = new();
        battleLog.Add($"Start battle : {attackingSquad.transform.parent.name} attack to {defendingSquad.transform.parent.name}");
        battleLog.Add($"{attackingSquad.transform.parent.name} health: {attackingSquadValue.Health}");
        battleLog.Add($"{defendingSquad.transform.parent.name} health: {defendingSquadValue.Health}");

        int currentSlotTurn = 0;
        int maxSlotIndex = Math.Max(attackingSquadValue.BattleSlots.Count, defendingSquadValue.BattleSlots.Count);
        BattleSquadValue currentSquadTurn = attackingSquadValue;
        BattleSquadValue winner = null;
        int count = 0;
        while (winner == null && count < 50)
        {
            if (currentSquadTurn == attackingSquadValue)
            {
                if (attackingSquadValue.ToAttack(defendingSquadValue, currentSlotTurn, out int takenDamage, out int targetSlot))
                {
                    battleData.battleSteps.Add(new() { SquadTurn = attackingSquad, SquadTarget = defendingSquad, AttackingSlotIndex = currentSlotTurn, TargetSlotIndex = targetSlot, Damage = takenDamage });

                    if (defendingSquadValue.Health <= 0)
                        winner = attackingSquadValue;

                    battleLog.Add($"{attackingSquad.transform.parent.name} attacked {defendingSquad.transform.parent.name} with damage {takenDamage}");
                    battleLog.Add($"{defendingSquad.transform.parent.name} have health {defendingSquadValue.Health}");
                }

                currentSquadTurn = defendingSquadValue;
            }
            else
            {
                if (defendingSquadValue.ToAttack(attackingSquadValue, currentSlotTurn, out int takenDamage, out int targetSlot))
                {
                    battleData.battleSteps.Add(new() { SquadTurn = defendingSquad, SquadTarget = attackingSquad, AttackingSlotIndex = currentSlotTurn, TargetSlotIndex = targetSlot, Damage = takenDamage });

                    if (attackingSquadValue.Health <= 0)
                        winner = defendingSquadValue;

                    battleLog.Add($"{defendingSquad.transform.parent.name} attacked {attackingSquad.transform.parent.name} with damage {takenDamage}");
                    battleLog.Add($"{attackingSquad.transform.parent.name} have health {attackingSquadValue.Health}");
                }

                currentSlotTurn++;

                if (currentSlotTurn > maxSlotIndex)
                    currentSlotTurn = 0;


                currentSquadTurn = attackingSquadValue;
            }
            count++;
        }

        foreach (string log in battleLog)
            FileLogger.Log(log);


        battleData.SurvivorsCharactersAttackingSquad = new();
        foreach (BattleSlot battleSlot in attackingSquadValue.BattleSlots)
        {
            List<KeyValuePair<string, int>> survivorsCharacterCount = new();
            foreach (BattleWarriorValue battleWarriorValue in battleSlot.Warriors)
                survivorsCharacterCount.Add(new(battleWarriorValue.warriorModel.UID, battleWarriorValue.Count));
            if (battleSlot.BattleHeroValue != null && battleSlot.BattleHeroValue.Health > 0)
                survivorsCharacterCount.Add(new(battleSlot.BattleHeroValue.heroModel.UID, 1));

            battleData.SurvivorsCharactersAttackingSquad.Add(survivorsCharacterCount);
        }

        battleData.SurvivorsCharactersDefendingSquad = new();
        foreach (BattleSlot battleSlot in defendingSquadValue.BattleSlots)
        {
            List<KeyValuePair<string, int>> survivorsCharacterCount = new();
            foreach (BattleWarriorValue battleWarriorValue in battleSlot.Warriors)
                survivorsCharacterCount.Add(new(battleWarriorValue.warriorModel.UID, battleWarriorValue.Count));
            if (battleSlot.BattleHeroValue != null && battleSlot.BattleHeroValue.Health > 0)
                survivorsCharacterCount.Add(new(battleSlot.BattleHeroValue.heroModel.UID, 1));

            battleData.SurvivorsCharactersDefendingSquad.Add(survivorsCharacterCount);
        }

        return battleData;
    }
}