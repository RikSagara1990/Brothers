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

public enum SquadState
{
    Idle, Battle
}

public enum HeroClass
{
    Tank, Ranged, Support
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
    None = 0, Move = 1, Pick = 2, Mining = 3, Fight = 4, Building = 5, SquadMovement = 6
}

public enum BuildingType
{
    Resource, Military, Civil
}

public enum TypeBySquadTurn
{
    Hero = 0, Assault = 1, Tank = 3, Ranged = 4, Worker = 5
}
public enum PanelType
{
    TimerPanel, ButtonPanel, InvisibleButtonPanel, ButtonLabelPanel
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
class HeroValue
{
    public HeroModel HeroModel;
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
    public HeroValue heroValue;
    public List<WarriorValue> warriorValues;
}

#region BattleData
public class BattleData
{
    public List<int> HealthLog = new(); //first defendingSquad
    public List<List<KeyValuePair<string, int>>> SurvivorsCharactersAttackingSquad;
    public List<List<KeyValuePair<string, int>>> SurvivorsCharactersDefendingSquad;
}

public class BattleWarriorValue
{
    public WarriorModel warriorModel;
    public int Count;
    public int Attack => warriorModel.GetBaseAttack * Count;
    public int Health;

    public BattleWarriorValue(WarriorModel model, int count)
    {
        warriorModel = model;
        Count = count;
        Health = warriorModel.GetBaseWeight * count;
    }

    public int TakeDamage(int damage)
    {
        int def = warriorModel.GetBaseDef * Count;
        damage -= def;
        if (damage > warriorModel.GetBaseHp)
        {
            int killedCount = damage / warriorModel.GetBaseHp;
            Count -= killedCount;
            damage -= killedCount * warriorModel.GetBaseHp;
        }
        Health -= damage;
        if (Health < 0)
            return Health * -1;

        return 0;
    }
}

public class BattleSlot
{
    public bool IsDefeat = true;
    public List<BattleWarriorValue> WarriorsSlot;
    public List<float> WarriorPercent;
    public int WarriorsCount;
    public BattleHeroValue BattleHeroValue;
    public BattleSlot(List<KeyValuePair<WarriorModel, int>> keyValuePairs, BattleHeroValue BattleHeroValue)
    {
        WarriorsSlot = new();
        foreach (KeyValuePair<WarriorModel, int> keyValuePair in keyValuePairs)
        {
            BattleWarriorValue battleWarriorValue = new(keyValuePair.Key, keyValuePair.Value);
            WarriorsSlot.Add(battleWarriorValue);
        }
        if (BattleHeroValue != null)
            this.BattleHeroValue = BattleHeroValue;

        WarriorPercent = new();

        UpdateValue();
    }

    private void UpdateValue()
    {
        WarriorsCount = 0;
        foreach (BattleWarriorValue battleWarriorValue in WarriorsSlot)
            WarriorsCount += battleWarriorValue.Count;

        for (int i = 0; i < WarriorsSlot.Count; i++)
            WarriorPercent.Add(WarriorsSlot[i].Count / WarriorsCount);
    }

    public void TakeDamage(int damage)
    {
        if (BattleHeroValue != null)
            damage -= BattleHeroValue.Def;

        List<int> damageByPercent = new();
        for (int i = 0; i < WarriorPercent.Count; i++)
            damageByPercent.Add((int)(damage * WarriorPercent[i]));

        int lostDamage = 0;
        if (WarriorsSlot.Count > 0)
        {
            for (int i = 0; i < WarriorsSlot.Count; i++)
            {
                float currentDamage = damageByPercent[i];
                lostDamage = WarriorsSlot[i].TakeDamage((int)currentDamage + lostDamage);
            }

            for (int i = 0; i < WarriorsSlot.Count; i++)
            {
                if (WarriorsSlot[i].Count < 1 || WarriorsSlot[i].Health < 1)
                {
                    WarriorsSlot.RemoveAt(i);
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
            IsDefeat = WarriorsSlot.Count == 0;
        }
    }

    public int GetAttack(BattleSlot target = null)
    {
        int damage = 0;
        foreach (BattleWarriorValue battleWarriorValue in WarriorsSlot)
        {
            float attackMultiplyToAll = 0f;
            if (target.WarriorsSlot.Count != 0)
            {
                for (int i = 0; i < target.WarriorsSlot.Count; i++)
                {
                    BattleWarriorValue targetWarriorValue = target.WarriorsSlot[i];
                    float percentWarriorinSquad = target.WarriorPercent[i];
                    float attackMultiply = GameSettings.GetWarriorAttackMultiply(battleWarriorValue.warriorModel.TypeBySquadTurn, targetWarriorValue.warriorModel.TypeBySquadTurn);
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
    public bool IsDefeat;
    public List<BattleSlot> slotWarriorValuePair = new();
    public int Health;
    public BattleSquadValue(SquadController squadController, GameSettings gameSettings)
    {
        Health = squadController.Health;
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
                slotWarriorValuePair.Add(battleSlot);
            }
        }
    }

    public void ToAttack(BattleSquadValue target, int slotTurn)
    {
        if (slotWarriorValuePair.Count <= slotTurn)
            return;

        int targetWarriorSlotIndex = slotTurn;
        if (target.slotWarriorValuePair.Count <= targetWarriorSlotIndex)
            targetWarriorSlotIndex = 0;

        BattleSlot targetSlot = target.slotWarriorValuePair[targetWarriorSlotIndex];
        int damage = slotWarriorValuePair[slotTurn].GetAttack(targetSlot);
        target.TakeDamage(damage, targetWarriorSlotIndex);
    }


    public void TakeDamage(int damage, int slotTurn)
    {
        if (slotWarriorValuePair.Count <= slotTurn)
            slotTurn = 0;

        BattleSlot battleSlot = slotWarriorValuePair[slotTurn];
        battleSlot.TakeDamage(damage);
        if (battleSlot.WarriorsCount < 1 && (battleSlot.BattleHeroValue == null || battleSlot.BattleHeroValue.Health < 1))
        {
            slotWarriorValuePair.Remove(battleSlot);
            IsDefeat = slotWarriorValuePair.Count == 0;
        }
    }
}

#endregion BattleData





