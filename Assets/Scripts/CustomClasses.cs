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

public class BattleCharacterValue
{
    public CharacterModel Model;
    public int Attack;
    public int Health;
    public int MaxHealth;
    public int Def;

    public BattleCharacterValue(CharacterModel model, int level, GameSettings gameSettings)
    {
        Model = model;
        Attack = gameSettings.GetHeroAttackStat(model, level);
        Health = gameSettings.GetHeroHpStat(model, level);
        MaxHealth = Health;
        Def = gameSettings.GetHeroDefStat(model, level);
    }

    public BattleCharacterValue(CharacterBaseController characterController, GameSettings gameSettings)
    {
        Model = characterController.CharacterModel;
        Attack = characterController.GetAttack;
        Health = characterController.GetHp;
        MaxHealth = gameSettings.GetHeroHpStat(Model, characterController.Level);
        Def = characterController.GetDef;
    }

    public void TakeDamage(int damage)
    {
        damage -= Def;
        Health -= damage;
    }
}

public class BattleSquadValue
{
    public Dictionary<int, BattleCharacterValue> BattleSlots = new();
    public int Health;
    public BattleSquadValue(SquadController squadController, GameSettings gameSettings)
    {
        foreach (KeyValuePair<int, CharacterBaseController> kvp in squadController.SlotsCharacters)
            BattleSlots.Add(kvp.Key, new BattleCharacterValue(kvp.Value, gameSettings));

        UpdateHealth();
    }

    public List<int> GetPossibleSlotsByClass(CharacterClass attackClass)
    {
        List<int> targetSlotsIndex = new();
        if (attackClass == CharacterClass.None || attackClass == CharacterClass.Tank)
        {
            for (int i = 0; i < 3; i++)
            {
                if (BattleSlots.ContainsKey(i))
                {
                    targetSlotsIndex.Add(i);
                }
                else
                {
                    if (BattleSlots.ContainsKey(i + 3))
                        targetSlotsIndex.Add(i + 3);
                }
            }
        }
        else if (attackClass == CharacterClass.Ranged)
        {
            for (int i = 0; i < 6; i++)
            {
                if (BattleSlots.ContainsKey(i))
                    targetSlotsIndex.Add(i);
            }
        }
        else if (attackClass == CharacterClass.Support)
        {
            for (int i = 0; i < 6; i++)
            {
                if (BattleSlots.ContainsKey(i) || BattleSlots[i].Health != BattleSlots[i].MaxHealth)
                {
                    targetSlotsIndex.Add(i);
                }
            }
        }
        return targetSlotsIndex;
    }

    public bool ToAttack(BattleSquadValue target, int slotTurn, out int takenDamage, out int targetSlotsIndex)
    {
        // int targetWarriorSlotIndex = slotTurn;
        // if (target.BattleSlots.Count <= targetWarriorSlotIndex)
        //     targetWarriorSlotIndex = 0;

        // BattleSlot targetSlot = target.BattleSlots[targetWarriorSlotIndex];
        // int damage = BattleSlots[slotTurn].GetAttack(targetSlot);
        // target.TakeDamage(damage, targetWarriorSlotIndex, out int takenDamageByTarget, out int damagedSlotsIndex);
        // takenDamage = takenDamageByTarget;
        // targetSlotsIndex = damagedSlotsIndex;
        // return true;

        takenDamage = 0;
        targetSlotsIndex = 0;
        if (!BattleSlots.ContainsKey(slotTurn))
            return false;

        BattleCharacterValue attackingCharacter = BattleSlots[slotTurn];
        List<int> possibleTargetSlotsIndexList;
        if (attackingCharacter.Model.GetClass == CharacterClass.Support)
        {
            possibleTargetSlotsIndexList = this.GetPossibleSlotsByClass(attackingCharacter.Model.GetClass);
        }
        else
        {
            possibleTargetSlotsIndexList = target.GetPossibleSlotsByClass(attackingCharacter.Model.GetClass);
        }

        if (possibleTargetSlotsIndexList.Count == 0)
            return false;

        BattleCharacterValue targetSlot = null;
        if (attackingCharacter.Model.GetClass == CharacterClass.Support)
        {
            int currentTookDamage = 0;
            foreach (int targetSlotIndex in possibleTargetSlotsIndexList)
            {
                if (BattleSlots.ContainsKey(targetSlotIndex))
                {
                    if (targetSlot == null)
                        targetSlot = BattleSlots[targetSlotIndex];

                    int tookDamage = BattleSlots[targetSlotIndex].MaxHealth - BattleSlots[targetSlotIndex].Health;
                    if (tookDamage > currentTookDamage)
                    {
                        currentTookDamage = tookDamage;
                        targetSlot = BattleSlots[targetSlotIndex];
                    }
                }
            }
            target
        }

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

    public void Treatment(int heal, int treatedSlotsIndex)
    {
        if (!BattleSlots.ContainsKey(treatedSlotsIndex))
            return;
        BattleCharacterValue battleSlot = BattleSlots[treatedSlotsIndex];
        int treatedHealth = battleSlot.Treatment(heal);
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





