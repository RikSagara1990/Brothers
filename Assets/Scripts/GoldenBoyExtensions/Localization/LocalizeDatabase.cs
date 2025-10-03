using System.Collections.Generic;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "LocalizeDatabase", menuName = "ScriptableObjects/Text/LocalizeDatabase")]
public class LocalizeDatabase : ScriptableObject
{
    public const string PathToResources = "LocalizeDatabase";
    [SerializeField] private SerializedDictionary<string, string> m_localizeTextsDict = new SerializedDictionary<string, string>();

    public void ClearDatabase()
    {
        m_localizeTextsDict.Clear();
    }

    public string GetLocalizeText(string uid)
    {

        if (!m_localizeTextsDict.ContainsKey(uid))
            return null;

        return m_localizeTextsDict[uid];
    }

    public void SetLocalizeTexts(SerializedDictionary<string, string> localizeTextsDict)
    {
#if UNITY_EDITOR
        int addedValueCount = 0, updatedValueCount = 0, removedValueCount = 0;
        foreach (KeyValuePair<string, string> KeyValue in localizeTextsDict)
        {
            if (!m_localizeTextsDict.ContainsKey(KeyValue.Key))
            {
                m_localizeTextsDict.Add(KeyValue.Key, KeyValue.Value);
                addedValueCount++;
            }
            else if (m_localizeTextsDict[KeyValue.Key] != KeyValue.Value)
            {
                m_localizeTextsDict[KeyValue.Key] = KeyValue.Value;
                updatedValueCount++;
            }

        }
        for (int i = 0; i < m_localizeTextsDict.Count; i++)
        {
            string key = m_localizeTextsDict[i].Key;
            if (!localizeTextsDict.ContainsKey(key))
            {
                localizeTextsDict.Remove(key);
                removedValueCount++;
                i--;
            }
        }
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"{this.name} localizeDatabase has been updated : added {addedValueCount} value, updated {updatedValueCount} value and removed {removedValueCount} value.");
#endif
    }
}
