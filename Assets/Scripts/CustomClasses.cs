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
    Game, CutScene, UI, Battle
}

public enum ActionType
{
    None = 0, Move = 1, Pick = 2, Mining = 3, Attack = 4, Building = 5, SquadMovement = 6, Dead = 7, Hit = 8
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

public enum TaskType
{
    ResourceTask, BuildTask, TrainTask, ManualAttackTask, QueueTask, SquadWalkTask, SquadReturnTask, AutoAttackTask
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
}

public class BattleStep
{
    public SquadController SquadTurn;
    public SquadController SquadTarget;
    public int TurnSlotIndex;
    public int TargetSlotIndex;
    public int Value;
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

    public BattleCharacterValue(CharacterBaseController characterController)
    {
        Model = characterController.CharacterModel;
        Attack = characterController.GetAttack;
        Health = characterController.GetHp;
        MaxHealth = characterController.GetMaxHp;
        Def = characterController.GetDef;
    }

    public int TakeDamage(int damage)
    {
        damage -= Def;
        if (damage < 0)
            damage = 0;
        Health -= damage;
        return damage * -1;
    }
}

public class BattleSquadValue
{
    public Dictionary<int, BattleCharacterValue> BattleSlots = new();
    public SquadController SquadController;
    public int Health;
    public BattleSquadValue(SquadController squadController)
    {
        SquadController = squadController;

        foreach (KeyValuePair<int, CharacterBaseController> kvp in squadController.SlotsCharacters)
            BattleSlots.Add(kvp.Key, new BattleCharacterValue(kvp.Value));

        UpdateHealth();
    }

    public List<int> GetPossibleTargetSlotsByClass(CharacterClass attackClass)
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

    public BattleStep ToStep(BattleSquadValue target, int slotTurn)
    {
        if (!BattleSlots.ContainsKey(slotTurn))
            return null;

        BattleCharacterValue attackingCharacter = BattleSlots[slotTurn];
        List<int> possibleTargetSlotsIndexList;
        if (attackingCharacter.Model.GetClass == CharacterClass.Support)
        {
            possibleTargetSlotsIndexList = GetPossibleTargetSlotsByClass(attackingCharacter.Model.GetClass);
        }
        else
        {
            possibleTargetSlotsIndexList = target.GetPossibleTargetSlotsByClass(attackingCharacter.Model.GetClass);
        }

        if (possibleTargetSlotsIndexList.Count == 0)
            return null;

        int targetSlot = -1;
        int currentChangeValue = 0;
        if (attackingCharacter.Model.GetClass == CharacterClass.Support)
        {
            foreach (int targetSlotIndex in possibleTargetSlotsIndexList)
            {
                if (BattleSlots.ContainsKey(targetSlotIndex))
                {
                    if (targetSlot == -1)
                        targetSlot = targetSlotIndex;

                    int tookDamage = BattleSlots[targetSlotIndex].MaxHealth - BattleSlots[targetSlotIndex].Health;
                    currentChangeValue = tookDamage > attackingCharacter.Attack ? attackingCharacter.Attack : tookDamage;
                    targetSlot = targetSlotIndex;
                }
            }
            BattleSlots[targetSlot].Health += attackingCharacter.Attack;
            UpdateHealth();
            return new BattleStep() { SquadTurn = SquadController, SquadTarget = SquadController, TurnSlotIndex = slotTurn, TargetSlotIndex = targetSlot, Value = currentChangeValue };
        }
        else
        {
            targetSlot = possibleTargetSlotsIndexList[UnityEngine.Random.Range(0, possibleTargetSlotsIndexList.Count)];
            currentChangeValue = target.BattleSlots[targetSlot].TakeDamage(attackingCharacter.Attack);
            if (target.BattleSlots[targetSlot].Health <= 0)
                target.BattleSlots.Remove(targetSlot);
            target.UpdateHealth();
            return new BattleStep() { SquadTurn = SquadController, SquadTarget = target.SquadController, TurnSlotIndex = slotTurn, TargetSlotIndex = targetSlot, Value = currentChangeValue };
        }
    }

    public void UpdateHealth()
    {
        Health = 0;
        foreach (BattleCharacterValue battleCharacterValue in BattleSlots.Values)
            Health += battleCharacterValue.Health;
    }
}

#endregion BattleData





