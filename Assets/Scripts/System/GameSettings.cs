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
    [SerializeField] private float heroRareMultiply = 0.05f;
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
    public const string TasksUid = "tasks";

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

    public int GetSquadCount(CharacterModel model, HeroController heroController)
    {
        int classBonus = 0;
        if (model.GetClass == CharacterClass.Tank)
            classBonus = heroTankBonus;
        else if (model.GetClass == CharacterClass.Support)
            classBonus = heroSupportBonus;
        else if (model.GetClass == CharacterClass.Ranged)
            classBonus = heroRangedBonus;

        return 100;
    }

    private float GetHeroRareMultiply(CharacterModel model, int level)
    {
        switch (model.GetRareType)
        {
            case RareType.rare:
                return heroRareMultiply * level;
            case RareType.epic:
                return heroEpicMultiply * level;
            default:
                return heroCommonMultiply * level;
        }
    }

    public int GetHeroAttackStat(CharacterModel model, int level)
    {
        float rareMultiply = GetHeroRareMultiply(model, level);

        float classCoefficient = 0f;
        if (model.GetClass == CharacterClass.Ranged)
            classCoefficient = heroRangerAtkCoefficient;

        return (int)(model.GetBaseAttack * (rareMultiply + classCoefficient)) + model.GetBaseAttack;
    }

    public int GetHeroDefStat(CharacterModel model, int level)
    {
        float rareMultiply = GetHeroRareMultiply(model, level);

        float classCoefficient = 0f;
        if (model.GetClass == CharacterClass.Tank)
            classCoefficient = heroTankDefHpCoefficient;
        else if (model.GetClass == CharacterClass.Support)
            classCoefficient = heroSupportHPDefCoefficient;

        return (int)(model.GetBaseDef * (rareMultiply + classCoefficient));
    }

    public int GetHeroHpStat(CharacterModel model, int level)
    {
        if (level < 2)
            return model.GetBaseHp;

        float rareMultiply = GetHeroRareMultiply(model, level);
        float classCoefficient = 0f;
        if (model.GetClass == CharacterClass.Tank)
            classCoefficient = heroTankDefHpCoefficient;
        else if (model.GetClass == CharacterClass.Support)
            classCoefficient = heroSupportHPDefCoefficient;

        return (int)(model.GetBaseHp  + (model.GetBaseHp * (rareMultiply + classCoefficient)));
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
        BattleSquadValue attackingSquadValue = new(attackingSquad, 0);
        BattleSquadValue defendingSquadValue = new(defendingSquad, 1);
        BattleData battleData = new() { SquadControllersUIDs = new List<string>() { attackingSquad.GetUID(), defendingSquad.GetUID() } };
        List<string> battleLog = new();
        battleLog.Add($"Calculate battle : {attackingSquad.transform.name} attack to {defendingSquad.transform.name}");
        battleLog.Add($"{attackingSquad.transform.name} health: {attackingSquadValue.Health}");
        battleLog.Add($"{defendingSquad.transform.name} health: {defendingSquadValue.Health}");

        int currentSlotTurn = attackingSquadValue.BattleSlots.Keys.Min();
        int maxSlotIndex = Math.Max(attackingSquadValue.BattleSlots.Count, defendingSquadValue.BattleSlots.Count);
        BattleSquadValue currentSquadTurn = attackingSquadValue;
        BattleSquadValue winner = null;
        int stepCount = 0;

        while (winner == null && stepCount < 200)
        {
            if (currentSquadTurn == attackingSquadValue)
            {
                BattleStep step = attackingSquadValue.ToStep(defendingSquadValue, currentSlotTurn);
                if (step != null)
                {
                    battleData.battleSteps.Add(step);

                    if (defendingSquadValue.Health <= 0)
                        winner = attackingSquadValue;

                    battleLog.Add($"Step {battleData.battleSteps.Count}:");
                    battleLog.Add($"{attackingSquad.transform.name} attacked {defendingSquad.transform.name}");
                    foreach (BattleAction action in step.Actions)
                        battleLog.Add($"Attacked {action.CharacterTargetUid} with damage {action.Value}");
                    battleLog.Add($"{defendingSquad.transform.name} have health {defendingSquadValue.Health}");
                }

                currentSquadTurn = defendingSquadValue;
            }
            else
            {
                BattleStep step = defendingSquadValue.ToStep(attackingSquadValue, currentSlotTurn);
                if (step != null)
                {
                    battleData.battleSteps.Add(step);

                    if (attackingSquadValue.Health <= 0)
                        winner = defendingSquadValue;

                    battleLog.Add($"Step {battleData.battleSteps.Count}:");
                    battleLog.Add($"{defendingSquad.transform.name} attacked {attackingSquad.transform.name}");
                    foreach (BattleAction action in step.Actions)
                        battleLog.Add($"Attacked {action.CharacterTargetUid} with damage {action.Value}");
                    battleLog.Add($"{attackingSquad.transform.name} have health {attackingSquadValue.Health}");
                }

                currentSlotTurn++;

                if (currentSlotTurn > maxSlotIndex)
                    currentSlotTurn = 0;


                currentSquadTurn = attackingSquadValue;
            }
            stepCount++;
        }

        for (int i = 0; i < battleLog.Count; i++)
        {
            FileLogger.Log(battleLog[i]);
        }

        return battleData;
    }
}