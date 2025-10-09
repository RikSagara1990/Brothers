using System.Collections.Generic;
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
    [SerializeField] private int _baseLevel = 0;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _baseCost;
    [SerializeField][Tooltip("By minutes")] private int _constructionTime;
    [SerializeField][Tooltip("By minutes")] private int _productionCost;
    [SerializeField] private string _production;
    [SerializeField] private Profession _profession = Profession.None;
    [SerializeField] private BuildingType _type;

    public string UID => _uid;
    public int GetBaseLevel => _baseLevel;
    public BuildingType GetBuildingType => _type;
    public SerializedDictionary<ResourcesEnum, int> GetBaseCost => _baseCost;
    public int GetBaseBuildingTimeByMinutes => _constructionTime;
    public string GetName => _uidName;
    public string GetDescription => _uidDescription;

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
                buildingModel._constructionTime = Extensions.GetTimeInSeconds((string)row["Construction Time"]);
                buildingModel._productionCost = Extensions.GetTimeInSeconds((string)row["Production Cost"]);
                buildingModel._production = (string)row["Production"];
                string professionStr = (string)row["Profession"];
                if (!string.IsNullOrEmpty(professionStr))
                    buildingModel._profession = Extensions.ParseEnum<Profession>(professionStr);
                buildingModel._type = Extensions.ParseEnum<BuildingType>((string)row["Type"]);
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
