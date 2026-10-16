using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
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
    None, Tank, Berserk, Sniper, Shooter, OffensiveMage, ControlMage, Healer, Support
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
    None = 0, Move = 1, Pick = 2, Mining = 3, Attack = 4, Building = 5, SquadMovement = 6, Dead = 7, Hit = 8, Idle = 9
}

public enum OutlineType
{
    None, Simple, Select, Current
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

public enum SendDataKey
{
    none, squads, buildings, characters, tookResources, task
}

public enum SlotType
{
    Front, Back
}

public enum Side
{
    Left, Right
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
    public string Text;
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

[Serializable]
public class BattleSlot
{
    public Vector2Int GridPosition;
    public SlotType SlotType;
    public Vector3 Position;
}

#region BattleData
public class BattleData : IToJson
{
    public List<string> SquadControllersUIDs = new(); //attacking squad first
    public List<BattleStep> battleSteps = new();
    public JObject ToJson()
    {
        JObject json = new JObject();
        json["squadControllersUIDs"] = new JArray(SquadControllersUIDs);

        JArray battleStepsArray = new JArray();
        foreach (BattleStep step in battleSteps)
        {
            JObject stepJson = new JObject();
            stepJson["squadTurnIndex"] = step.SquadTurnIndex;
            stepJson["characterTurnUid"] = step.CharacterTurnUid;

            JArray actionsArray = new JArray();
            foreach (BattleAction action in step.Actions)
            {
                JObject actionJson = new JObject();
                actionJson["squadTargetIndex"] = action.SquadTargetIndex;
                actionJson["characterTargetUid"] = action.CharacterTargetUid;
                actionJson["value"] = action.Value;
                actionsArray.Add(actionJson);
            }
            stepJson["actions"] = actionsArray;
            battleStepsArray.Add(stepJson);
        }

        json["battleSteps"] = battleStepsArray;
        return json;
    }

    public static BattleData FromJson(JObject json)
    {
        BattleData data = new BattleData();

        JArray squadUidsArray = json["squadControllersUIDs"] as JArray;
        data.SquadControllersUIDs = squadUidsArray.ToObject<List<string>>();

        JArray battleStepsArray = json["battleSteps"] as JArray;
        if (battleStepsArray != null)
        {
            foreach (JObject stepObj in battleStepsArray)
            {
                BattleStep step = new BattleStep();
                step.SquadTurnIndex = stepObj["squadTurnIndex"]?.Value<int>() ?? 0;
                step.CharacterTurnUid = stepObj["characterTurnUid"]?.Value<string>() ?? "";

                JArray actionsArray = stepObj["actions"] as JArray;
                if (actionsArray != null)
                {
                    foreach (JObject actionObj in actionsArray)
                    {
                        BattleAction action = new BattleAction();
                        action.SquadTargetIndex = actionObj["squadTargetIndex"]?.Value<int>() ?? 0;
                        action.CharacterTargetUid = actionObj["characterTargetUid"]?.Value<string>() ?? "";
                        action.Value = actionObj["value"]?.Value<int>() ?? 0;
                        step.Actions.Add(action);
                    }
                }

                data.battleSteps.Add(step);
            }
        }

        return data;
    }
}

public class BattleStep
{
    public int SquadTurnIndex;
    public string CharacterTurnUid;
    public List<BattleAction> Actions = new();
}

public class BattleAction
{
    public int SquadTargetIndex;
    public string CharacterTargetUid;
    public int Value;
}

public class BattleCharacterValue
{
    public CharacterModel Model;
    public string Uid;
    public int Attack;
    public int Health;
    public int MaxHealth;
    public int Def;

    public BattleCharacterValue(CharacterModel model, int level, GameSettings gameSettings)
    {
        //need to write getUid
        Model = model;
        Attack = gameSettings.GetHeroAttackStat(model, level);
        Health = gameSettings.GetHeroHpStat(model, level);
        MaxHealth = Health;
        Def = gameSettings.GetHeroDefStat(model, level);
    }

    public BattleCharacterValue(CharacterBaseController characterController)
    {
        Uid = characterController.UID;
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
    public int BattleSquadIndex;
    public int Health;
    public BattleSquadValue(SquadController squadController, int battleSquadIndex)
    {
        SquadController = squadController;
        BattleSquadIndex = battleSquadIndex;

        foreach (KeyValuePair<int, CharacterBaseController> kvp in squadController.SlotsCharacters)
            BattleSlots.Add(kvp.Key, new BattleCharacterValue(kvp.Value));

        UpdateHealth();
    }

    public List<int> GetPossibleTargetSlotsForAutoAttack(CharacterClass attackClass)
    {
        List<int> targetSlotsIndex = new();
        if (attackClass is CharacterClass.None or CharacterClass.Tank)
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
        else if (attackClass is CharacterClass.Berserk or CharacterClass.Sniper or CharacterClass.Shooter or CharacterClass.OffensiveMage or CharacterClass.ControlMage)
        {
            for (int i = 0; i < 6; i++)
            {
                if (BattleSlots.ContainsKey(i))
                    targetSlotsIndex.Add(i);
            }
        }
        else if (attackClass is CharacterClass.Support or CharacterClass.Healer)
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
        if (attackingCharacter.Model.GetClass is CharacterClass.Support or CharacterClass.Healer)
        {
            possibleTargetSlotsIndexList = GetPossibleTargetSlotsForAutoAttack(attackingCharacter.Model.GetClass);
        }
        else
        {
            possibleTargetSlotsIndexList = target.GetPossibleTargetSlotsForAutoAttack(attackingCharacter.Model.GetClass);
        }

        if (possibleTargetSlotsIndexList.Count == 0)
            return null;

        int targetSlot = -1;
        int currentChangeValue = 0;
        BattleStep battleStep = new BattleStep() { SquadTurnIndex = BattleSquadIndex, CharacterTurnUid = attackingCharacter.Uid };
        if (attackingCharacter.Model.GetClass is CharacterClass.Support or CharacterClass.Healer)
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
            BattleCharacterValue battleCharacterValue =  BattleSlots[targetSlot];
            battleCharacterValue.Health += attackingCharacter.Attack;
            UpdateHealth();
            BattleAction battleActiont = new() { SquadTargetIndex = BattleSquadIndex, CharacterTargetUid = battleCharacterValue.Uid, Value = currentChangeValue };
            battleStep.Actions.Add(battleActiont);
        }
        else
        {
            targetSlot = possibleTargetSlotsIndexList[UnityEngine.Random.Range(0, possibleTargetSlotsIndexList.Count)];
            BattleCharacterValue battleCharacterValue =  target.BattleSlots[targetSlot];
            currentChangeValue = battleCharacterValue.TakeDamage(attackingCharacter.Attack);
            if (battleCharacterValue.Health <= 0)
                target.BattleSlots.Remove(targetSlot);
            target.UpdateHealth();
            BattleAction battleActiont = new() { SquadTargetIndex = target.BattleSquadIndex, CharacterTargetUid = battleCharacterValue.Uid, Value = currentChangeValue };
            battleStep.Actions.Add(battleActiont);
        }
        return battleStep;
    }

    public void UpdateHealth()
    {
        Health = 0;
        foreach (BattleCharacterValue battleCharacterValue in BattleSlots.Values)
            Health += battleCharacterValue.Health;
    }
}

#endregion BattleData

public enum AuthProviderType
{
    None = 0,

    Device = 1,

    Email = 2,

    Google = 10,

    Apple = 20,

    Yandex = 30,

    Guest = 40,

    Steam = 50,

    Facebook = 60,
}

public class AuthResult
{
    public AuthProviderType Provider;
    /// <summary>
    /// OpenID Connect ID Token (Google, Apple)
    /// </summary>
    public string IdToken;
    /// <summary>
    /// OAuth Access Token
    /// </summary>
    public string AccessToken;
    /// <summary>
    /// Refresh Token 
    /// </summary>
    public string RefreshToken;
    public string ExternalUserId;
    public string Email;
    /// <summary>
    /// Email provider password. Used only for Nakama email auth/link/unlink.
    /// </summary>
    public string Password;
    public string DisplayName;
    public string AvatarUrl;
}





