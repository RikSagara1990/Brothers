using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Warrior", menuName = "ScriptableObject/Warrior")]
public class WarriorModel : ScriptableObject, ICharacterModel
{
    public const string PathToResources = "Warriors/Models";
    [SerializeField] private string _uid;
    [SerializeField] private string _uidName;
    [SerializeField] private Sprite _icon;
    [SerializeField] private RareType _rare;
    [SerializeField] private TypeBySquadTurn _class;
    [SerializeField] private int _rang;
    [SerializeField] private int _buildingRequirementLevel;
    [SerializeField] private int _baseAttack;
    [SerializeField] private int _baseDef;
    [SerializeField] private int _baseHp;
    [SerializeField] private int _baseWeight;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _cost;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _improveCost;

    #region ICharacterModel
    public Sprite GetIcon => _icon;
    public string GetUidName => _uidName;
    public RareType GetRareType => _rare;
    public TypeBySquadTurn GetAttackType => _class;
    #endregion ICharacterModel

    public string UID => _uid;
    public TypeBySquadTurn TypeBySquadTurn => _class;
    public Dictionary<ResourcesEnum, int> GetCost => _cost;
    public int GetBaseAttack => _baseAttack;
    public int GetBaseDef => _baseDef;
    public int GetBaseHp => _baseHp;
    public int GetBaseWeight => _baseWeight;
    public int GetRequirementLevel => _buildingRequirementLevel;
    public int Rang => _rang;


    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            WarriorModel warriorModel = Resources.Load<WarriorModel>($"{PathToResources}/{uid}");
            if (!warriorModel)
                warriorModel = EditorMethodsWrapper.CreateObjectInstance<WarriorModel>(uid, PathToResources);

            try
            {
                warriorModel._uid = uid;
                warriorModel._uidName = (string)row["LUidName"];
                warriorModel._rare = ParseEnum<RareType>((string)row["Rare"]);
                warriorModel._class = ParseEnum<TypeBySquadTurn>((string)row["Class"]);
                warriorModel._rang = (int)row["Rang"];
                string requirementsStr = (string)row["Building"];
                if (!string.IsNullOrEmpty(requirementsStr))
                {
                    string[] parts = requirementsStr.Replace(")", "").Split('(');
                    string buildingUid = parts[0];
                    warriorModel._buildingRequirementLevel = int.Parse(parts[1]);
                }
                warriorModel._baseAttack = (int)row["Atk"];
                warriorModel._baseDef = (int)row["Def"];
                warriorModel._baseHp = (int)row["Hp"];
                warriorModel._baseWeight = (int)row["Weight"];
                Dictionary<ResourcesEnum, int> cost = StringToDictionaryEnumCount<ResourcesEnum>((string)row["Cost"]);
                warriorModel._cost = new();
                foreach (KeyValuePair<ResourcesEnum, int> resource in cost)
                    warriorModel._cost.Add(resource.Key, resource.Value);
                Dictionary<ResourcesEnum, int> improveCost = StringToDictionaryEnumCount<ResourcesEnum>((string)row["Cost of improvement"]);
                warriorModel._improveCost = new();
                foreach (KeyValuePair<ResourcesEnum, int> resource in cost)
                    warriorModel._improveCost.Add(resource.Key, resource.Value);

                EditorUtility.SetDirty(warriorModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error WorkerModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }
}
