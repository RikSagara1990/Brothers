using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "New Recource Spawn", menuName = "ScriptableObject/Resource")]
public class ResourceSpawnModel : ScriptableObject, IUidObject
{
    public const string PathToResources = "Resources/Models";
    [SerializeField] private string _uid;
    [SerializeField] private int _miningTime;
    [SerializeField] private ResourcesEnum _type;
    [SerializeField] private int _count;

    public string UID => _uid;
    public int MiningTime => _miningTime;
    public ResourcesEnum Type => _type;
    public int Count => _count;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            ResourceSpawnModel resourceSpawnModel = Resources.Load<ResourceSpawnModel>($"{PathToResources}/{uid}");
            if (!resourceSpawnModel)
                resourceSpawnModel = Extensions.EditorMethodsWrapper.CreateObjectInstance<ResourceSpawnModel>(uid, PathToResources);

            try
            {
                resourceSpawnModel._uid = uid;
                resourceSpawnModel._miningTime = Extensions.GetTimeInSeconds((string)row["Mining Time"]);
                if (Extensions.TryStringToEnumCount<ResourcesEnum>((string)row["Production"], out ResourcesEnum resourceType, out int count))
                {
                    resourceSpawnModel._type = resourceType;
                    resourceSpawnModel._count = count;
                }
                else
                {
                    Debug.LogError($"Error ResourceSpawnModel parse with UID {uid}: can't parse Production");
                }
                EditorUtility.SetDirty(resourceSpawnModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error ResourceSpawnModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }

    public void GetResource(out ResourcesEnum type, out int count)
    {
        type = _type;
        count = _count;
        return;
    }
}
