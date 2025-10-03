using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "LocalizeConfig", menuName = "ScriptableObjects/LocalizeConfig")]
public class LocalizeConfig : ScriptableObject
{
    public const string PathToResources = "LocalizeDatabase";
    [SerializeField] private List<SystemLanguage> _availableLanguages = new List<SystemLanguage>();

    public List<SystemLanguage> AvailableLanguages => _availableLanguages;

    public void SetAvailableLanguages(List<SystemLanguage> languages)
    {
        _availableLanguages = languages;
#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }
}
