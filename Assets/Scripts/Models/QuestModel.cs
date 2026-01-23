using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Quest Model", menuName = "ScriptableObject/Quest")]
public class QuestModel : ScriptableObject, IUidObject
{
    public const string PathToResources = "Quests/Models";
    [SerializeField] private string _uid;
    [SerializeField] private string _uidName;
    [SerializeField] private List<string> _conditions;
    [SerializeField] private bool _showHint;
    [SerializeField] private QuestType _questType;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _award;

    public string UID => _uid;
    public string UidText => _uidName;
    public List<string> Conditions => _conditions;
    public bool ShowHint => _showHint;
    public QuestType QuestType => _questType;
    public Dictionary<ResourcesEnum, int> Award => _award;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            QuestModel questModel = Resources.Load<QuestModel>($"{PathToResources}/{uid}");
            if (!questModel)
                questModel = EditorMethodsWrapper.CreateObjectInstance<QuestModel>(uid, PathToResources);

            try
            {
                questModel._uid = uid;
                questModel._uidName = (string)row["LUidName"];

                string conditions = (string)row["Conditions"];
                questModel._conditions = conditions.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                          .Select(x => x.Trim())
                                          .Where(x => !string.IsNullOrEmpty(x))
                                          .ToList();

                questModel._showHint = (bool)row["ShowHint"];
                questModel._questType = (QuestType)Enum.Parse(typeof(QuestType), (string)row["ConditionType"]);
                Dictionary<ResourcesEnum, int> award = StringToDictionaryEnumCount<ResourcesEnum>((string)row["Award"]);
                questModel._award = new();
                foreach (KeyValuePair<ResourcesEnum, int> resource in award)
                    questModel._award.Add(resource.Key, resource.Value);

                EditorUtility.SetDirty(questModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error QuestModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }
}
