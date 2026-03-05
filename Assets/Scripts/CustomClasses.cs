using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ResourcesEnum
{
    wood = 0, food = 1, copper = 2, iron = 3, gold = 4, seconds = 5
}

public enum RareType
{
    common, rare, epic
}

public enum State
{
    Update, Done
}

public enum CharacterClass
{
    None, Tank, Ranged, Support
}

public enum Profession
{
    None, Lumberjack, Farmer, Miner, Instructor, Doctor, Builder
}

public enum LootType
{
    Resources, Boost, War, Heroes, Workers
}

public enum GameState
{
    Game, CutScene, UI
}

public enum ActionType
{
    None = 0, Move = 1, Pick = 2, Mining = 3, Attack = 4, Building = 5, SquadMovement = 6, Dead = 7
}

public enum BuildingType
{
    Resource, Military, Civil
}

public enum TypeBySquadTurn
{
    Hero = 0, Assault = 1, Tank = 3, Ranged = 4, Worker = 5
}

public enum WorldPanelType
{
    Universal, Squad
}

public enum QuestType
{
    ResourceSpawn, Building
}

public enum QuestAction
{
    Upgraded, Extracted, Registered
}

[Serializable]
public class ImageWithText
{
    public Image Image;
    public TextMeshProUGUI Text;

    public void SetActive(bool active)
    {
        Transform parent = Image.transform.parent;
        if (Image.transform.IsChildOf(parent) && Text.transform.IsChildOf(parent))
            parent.gameObject.SetActive(active);
        else
        {
            Image.gameObject.SetActive(active);
            Text.gameObject.SetActive(active);
        }
    }
}

[Serializable]
public class CharacterTalk
{
    public string UidCharacter;
    public List<string> UidTexts;
}

public class SelectablePanelButtonData
{
    public Sprite Icon;
    public Action Action;
}

[Serializable]
public class LootPanel
{
    public Image Icon;
    public TextMeshProUGUI Value;
    public TextMeshProUGUI Count;
}

[Serializable]
class CharacterValue
{
    public CharacterModel Model;
    public int Level;
}
[Serializable]
class WarriorValue
{
    public WarriorModel WarriorModel;
    public int Count;
}

[Serializable]
class SlotValue
{
    public CharacterValue heroValue;
    public List<WarriorValue> warriorValues;
}

[Serializable]
public class StringIntPair
{
    public string String;
    public int Value;
}

[Serializable]
public class StringIntPairList
{
    public List<StringIntPair> List = new List<StringIntPair>();
}

#region BattleData
public class BattleData
{
    public List<BattleStep> battleSteps = new();
    public List<List<KeyValuePair<string, int>>> SurvivorsCharactersAttackingSquad;
    public List<List<KeyValuePair<string, int>>> SurvivorsCharactersDefendingSquad;
}

public class BattleStep
{
    public SquadController SquadTurn;
    public SquadController SquadTarget;
    public int AttackingSlotIndex;
    public int TargetSlotIndex;
    public int Damage;
}

public class BattleWarriorValue
{
    public WarriorModel warriorModel;
    public int Count;
    public int Attack => warriorModel.GetBaseAttack * Count;
    public int Health => Count * warriorModel.GetBaseHp + HealthLeftOneWarrior;
    public int HealthLeftOneWarrior = 0;

    public BattleWarriorValue(WarriorModel model, int count)
    {
        warriorModel = model;
        Count = count;
    }

    // /// <summary>
    // /// Return extra damage
    // /// </summary>
    // public int TakeDamage(int damage)
    // {
    //     int def = warriorModel.GetBaseDef * Count;
    //     damage -= def;
    //     if (damage > warriorModel.GetBaseHp)
    //     {
    //         int killedCount = damage / warriorModel.GetBaseHp;
    //         Count -= killedCount;
    //         damage -= killedCount * warriorModel.GetBaseHp;
    //     }
    //     HealthLeftOneWarrior -= damage;
    //     if (HealthLeftOneWarrior < 0)
    //     {
    //         Count--;
    //         HealthLeftOneWarrior += warriorModel.GetBaseHp;
    //     }
    //     if (Health < 0)
    //         return Health * -1;

    //     return 0;
    // }

    public void TakeDamage(int incomingDamage, out int overflowDamage, out int takenDamage)
    {
        int def = warriorModel.GetBaseDef * Count;
        incomingDamage -= def;
        if (incomingDamage < 0)
        {
            overflowDamage = 0;
            takenDamage = 0;
            return;
        }

        takenDamage = incomingDamage;
        if (incomingDamage > warriorModel.GetBaseHp)
        {
            int killedCount = incomingDamage / warriorModel.GetBaseHp;
            Count -= killedCount;
            incomingDamage -= killedCount * warriorModel.GetBaseHp;
        }
        HealthLeftOneWarrior -= incomingDamage;
        if (HealthLeftOneWarrior < 0)
        {
            Count--;
            HealthLeftOneWarrior += warriorModel.GetBaseHp;
        }

        overflowDamage = Health < 0 ? Health * -1 : 0;
    }
}

public class BattleSlot
{
    public bool IsDefeat = true;
    public List<BattleWarriorValue> Warriors;
    public List<float> WarriorPercent;
    public int WarriorsCount;
    public BattleHeroValue BattleHeroValue;
    public int Health;
    public BattleSlot(List<KeyValuePair<WarriorModel, int>> keyValuePairs, BattleHeroValue BattleHeroValue)
    {
        Warriors = new();
        foreach (KeyValuePair<WarriorModel, int> keyValuePair in keyValuePairs)
        {
            BattleWarriorValue battleWarriorValue = new(keyValuePair.Key, keyValuePair.Value);
            Warriors.Add(battleWarriorValue);
        }
        if (BattleHeroValue != null)
            this.BattleHeroValue = BattleHeroValue;

        WarriorPercent = new();

        UpdateValue();
        UpdateHealth();
    }

    private void UpdateHealth()
    {
        Health = 0;
        foreach (BattleWarriorValue battleWarriorValue in Warriors)
            Health += battleWarriorValue.Health;

        if (BattleHeroValue != null)
            Health += BattleHeroValue.Health;
    }

    private void UpdateValue()
    {
        WarriorsCount = 0;
        foreach (BattleWarriorValue battleWarriorValue in Warriors)
            WarriorsCount += battleWarriorValue.Count;

        for (int i = 0; i < Warriors.Count; i++)
            WarriorPercent.Add(Warriors[i].Count / WarriorsCount);
    }

    /// <summary>
    /// Return taked damage
    /// </summary>
    public int TakeDamage(int damage)
    {
        if (BattleHeroValue != null)
            damage -= BattleHeroValue.Def;

        List<int> damageByPercent = new();
        for (int i = 0; i < WarriorPercent.Count; i++)
            damageByPercent.Add((int)(damage * WarriorPercent[i]));

        int lostDamage = 0;
        int takenDamage = 0;
        if (Warriors.Count > 0)
        {
            for (int i = 0; i < Warriors.Count; i++)
            {
                float currentDamage = damageByPercent[i];
                Warriors[i].TakeDamage((int)currentDamage + lostDamage, out int overflowDamage, out int takenDamageBySlot);
                takenDamage += takenDamageBySlot;
                lostDamage += overflowDamage;
            }

            for (int i = 0; i < Warriors.Count; i++)
            {
                if (Warriors[i].Count < 1 || Warriors[i].Health < 1)
                {
                    Warriors.RemoveAt(i);
                    WarriorPercent.RemoveAt(i);
                }
            }

            UpdateValue();
        }
        else
        {
            lostDamage = damage;
        }

        if (BattleHeroValue != null)
        {
            if (lostDamage != 0)
            {
                BattleHeroValue.TakeDamage(lostDamage);
                IsDefeat = BattleHeroValue.Health < 1;
            }
        }
        else
        {
            IsDefeat = Warriors.Count == 0;
        }
        UpdateHealth();
        return takenDamage;
    }

    public int GetAttack(BattleSlot target = null)
    {
        int damage = 0;
        foreach (BattleWarriorValue battleWarriorValue in Warriors)
        {
            float attackMultiplyToAll = 0f;
            if (target.Warriors.Count != 0)
            {
                for (int i = 0; i < target.Warriors.Count; i++)
                {
                    BattleWarriorValue targetWarriorValue = target.Warriors[i];
                    float percentWarriorinSquad = target.WarriorPercent[i];
                    float attackMultiply = GameSettings.GetWarriorAttackMultiply(battleWarriorValue.warriorModel.GetTypeBySquadTurn(), targetWarriorValue.warriorModel.GetTypeBySquadTurn());
                    attackMultiplyToAll += attackMultiply * percentWarriorinSquad;
                }
            }
            else
            {
                attackMultiplyToAll = 0.7f; //target == hero
            }

            damage += Mathf.FloorToInt(battleWarriorValue.Attack * attackMultiplyToAll);
        }

        if (BattleHeroValue != null)
            damage += BattleHeroValue.Attack;
        return damage;
    }
}

public class BattleHeroValue
{
    public HeroModel heroModel;
    public int Attack;
    public int Health;
    public int Def;

    public BattleHeroValue(HeroModel model, int level, GameSettings gameSettings)
    {
        heroModel = model;
        Attack = gameSettings.GetHeroAttackStat(model, level);
        Health = gameSettings.GetHeroHpStat(model, level);
        Def = gameSettings.GetHeroDefStat(model, level);
    }

    public void TakeDamage(int damage)
    {
        damage -= Def;
        Health -= damage;
    }
}

public class BattleSquadValue
{
    public List<BattleSlot> BattleSlots = new();
    public int Health;
    public bool IsHaveSlot(int slotIndex) => BattleSlots.Count > slotIndex;
    public BattleSquadValue(SquadController squadController, GameSettings gameSettings)
    {
        for (int i = 0; i < squadController.slotsWarriors.Count; i++)
        {
            if (squadController.slotsWarriors[i].Count == 0 && squadController.heroes[i] == null)
                continue;

            BattleHeroValue battleHeroValue = null;
            if (squadController.heroes[i] != null)
                battleHeroValue = new((HeroModel)squadController.heroes[i].CharacterModel, squadController.heroes[i].Level, gameSettings);
            if (squadController.slotsWarriors[i].Count != 0 || battleHeroValue != null)
            {
                BattleSlot battleSlot = new(squadController.slotsWarriors[i], battleHeroValue);
                BattleSlots.Add(battleSlot);
            }
        }
        UpdateHealth();
    }

    public bool ToAttack(BattleSquadValue target, int slotTurn, out int takenDamage, out int targetSlotsIndex)
    {
        if (BattleSlots.Count <= slotTurn)
        {
            takenDamage = 0;
            targetSlotsIndex = -1;
            return false;
        }

        int targetWarriorSlotIndex = slotTurn;
        if (target.BattleSlots.Count <= targetWarriorSlotIndex)
            targetWarriorSlotIndex = 0;

        BattleSlot targetSlot = target.BattleSlots[targetWarriorSlotIndex];
        int damage = BattleSlots[slotTurn].GetAttack(targetSlot);
        target.TakeDamage(damage, targetWarriorSlotIndex, out int takenDamageByTarget, out int damagedSlotsIndex);
        takenDamage = takenDamageByTarget;
        targetSlotsIndex = damagedSlotsIndex;
        return true;
    }


    public void TakeDamage(int damage, int slotTurn, out int takenDamage, out int damagedSlotsIndex)
    {
        damagedSlotsIndex = BattleSlots.Count <= slotTurn ? 0 : slotTurn;

        BattleSlot battleSlot = BattleSlots[damagedSlotsIndex];
        takenDamage = battleSlot.TakeDamage(damage);
        if (battleSlot.WarriorsCount < 1 && (battleSlot.BattleHeroValue == null || battleSlot.BattleHeroValue.Health < 1))
            BattleSlots.Remove(battleSlot);
        UpdateHealth();
    }

    public void UpdateHealth()
    {
        Health = 0;
        foreach (BattleSlot battleSlots in BattleSlots)
            Health += battleSlots.Health;
    }
}

#endregion BattleData





