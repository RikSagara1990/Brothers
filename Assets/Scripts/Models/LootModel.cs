using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "New Loot", menuName = "ScriptableObject/Loot")]
public class LootModel : ScriptableObject, IUidObject
{
    public const string PathToResources = "Loots";
    [SerializeField] private string _uid;
    [SerializeField] private string _uidName;
    [SerializeField] private LootType _type;
    [SerializeField] private string _lootStr;
    [SerializeField] private ResourcesEnum _costType;
    [SerializeField] private int _costValue;
    [SerializeField] private string _sellerUid;
    [SerializeField] private int _dropRate;

    public string UID => _uid;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            LootModel lootModel = Resources.Load<LootModel>($"{PathToResources}/{uid}");
            if (!lootModel)
                lootModel = Extensions.EditorMethodsWrapper.CreateObjectInstance<LootModel>(uid, PathToResources);

            try
            {
                lootModel._uid = uid;
                lootModel._uidName = (string)row["LUidName"];
                lootModel._type = Extensions.ParseEnum<LootType>((string)row["Type"]);
                lootModel._lootStr = (string)row["Loot"];
                string costStr = (string)row["Cost"];
                if (!string.IsNullOrEmpty(costStr))
                {
                    if (Extensions.TryStringToEnumCount<ResourcesEnum>(costStr, out ResourcesEnum resourceType, out int count))
                    {
                        lootModel._costType = resourceType;
                        lootModel._costValue = count;
                    }
                    else
                    {
                        Debug.LogError($"Error LootModel parse with UID {uid}: can't parse cost");
                    }
                }
                else
                {
                    lootModel._costValue = 0;
                }

                lootModel._sellerUid = (string)row["Seller"];
                lootModel._dropRate = (int)row["Dropout rate"];

                EditorUtility.SetDirty(lootModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error LootModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }

}
