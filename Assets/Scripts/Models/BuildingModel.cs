using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.Extension;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Building", menuName = "ScriptableObject/Building")]
public class BuildingModel : ScriptableObject, IUidObject
{
    public const string PathToResources = "Buildings";
    [SerializeField] private string _uid;
    [SerializeField] private string _uidName;
    [SerializeField] private string _uidDescription;
    [SerializeField] private int _baseLevel = -1;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _baseCost;
    [SerializeField] private int _productionCost;
    [SerializeField] private string _production;
    [SerializeField] private Profession _profession = Profession.None;
    [SerializeField] private BuildingType _type;
    [SerializeField] private SerializedDictionary<int, StringIntPairList> _requirementsByLevel;

    public string UID => _uid;
    public int GetBaseLevel => _baseLevel;
    public BuildingType GetBuildingType => _type;
    public Dictionary<ResourcesEnum, int> GetBaseCost => _baseCost;
    public string GetName => _uidName;
    public string GetDescription => _uidDescription;
    public int GetProductionCost => _productionCost;
    public string GetProduction => _production;
    public Profession GetWorkerProfession => _profession;

    public List<StringIntPair> GetRequirementsByLevel(int level)
    {
        if(_requirementsByLevel.Count == 0)
            return null;

        if (_requirementsByLevel.ContainsKey(level))
        {
            _requirementsByLevel.TryGetValue(level, out StringIntPairList stringIntPairList);
            return stringIntPairList.List;
        }

        KeyValuePair<int, StringIntPairList> lastRequirements = _requirementsByLevel.Last();
        List<StringIntPair> requirements = new List<StringIntPair>();
        int diferentLevels = level - lastRequirements.Key;
        foreach (StringIntPair requirement in lastRequirements.Value.List)
        {
            requirements.Add(new StringIntPair
            {
                String = requirement.String,
                Value = requirement.Value + diferentLevels
            });
        }

        return requirements;
    }

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            BuildingModel buildingModel = Resources.Load<BuildingModel>($"{PathToResources}/{uid}");
            if (!buildingModel)
                buildingModel = Extensions.EditorMethodsWrapper.CreateObjectInstance<BuildingModel>(uid, PathToResources);

            try
            {
                buildingModel._uid = uid;
                buildingModel._uidName = (string)row["LUidName"];
                buildingModel._uidDescription = (string)row["LUidDescription"];
                Dictionary<ResourcesEnum, int> cost = StringToDictionaryEnumCount<ResourcesEnum>((string)row["Cost"]);
                buildingModel._baseCost = new();
                foreach (KeyValuePair<ResourcesEnum, int> resource in cost)
                    buildingModel._baseCost.Add(resource.Key, resource.Value);
                buildingModel._productionCost = Extensions.GetTimeInSeconds((string)row["Production Cost"]);
                buildingModel._production = (string)row["Production"];
                string professionStr = (string)row["Profession"];
                if (!string.IsNullOrEmpty(professionStr))
                    buildingModel._profession = Extensions.ParseEnum<Profession>(professionStr);
                buildingModel._type = Extensions.ParseEnum<BuildingType>((string)row["Type"]);

                buildingModel._requirementsByLevel.Clear();
                string requirementsStr = (string)row["Requirements"];
                if (!string.IsNullOrEmpty(requirementsStr))
                {
                    string[] levelBlocks = requirementsStr.Split(';', StringSplitOptions.RemoveEmptyEntries);

                    foreach (string block in levelBlocks)
                    {
                        string trimmedBlock = block.Trim();
                        int openBracketIndex = trimmedBlock.IndexOf('(');
                        if (openBracketIndex == -1) continue;
                        string levelStr = trimmedBlock.Substring(0, openBracketIndex).Trim();
                        int closeBracketIndex = trimmedBlock.LastIndexOf(')');
                        if (closeBracketIndex == -1 || closeBracketIndex <= openBracketIndex) continue;
                        string content = trimmedBlock.Substring(openBracketIndex + 1, closeBracketIndex - openBracketIndex - 1);
                        if (int.TryParse(levelStr, out int level))
                        {
                            StringIntPairList requirements = new();
                            string[] items = content.Split(',', StringSplitOptions.RemoveEmptyEntries);
                            foreach (string item in items)
                            {
                                string trimmed = item.Trim();

                                int bracketIndex = trimmed.IndexOf('(');
                                if (bracketIndex > 0 && trimmed.EndsWith(")"))
                                {
                                    string buildingName = trimmed.Substring(0, bracketIndex);
                                    string valueStr = trimmed.Substring(bracketIndex + 1, trimmed.Length - bracketIndex - 2);

                                    if (int.TryParse(valueStr, out int value))
                                    {
                                        requirements.List.Add(new StringIntPair
                                        {
                                            String = buildingName,
                                            Value = value
                                        });
                                    }
                                }
                            }
                            if (requirements.List.Count > 0)
                            {
                                buildingModel._requirementsByLevel.Add(level, requirements);
                            }
                        }

                    }
                }

                EditorUtility.SetDirty(buildingModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error BuildingModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }
}
