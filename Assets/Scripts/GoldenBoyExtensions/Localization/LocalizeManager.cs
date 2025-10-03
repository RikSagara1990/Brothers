using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using TinyJson;
using Unity.VisualScripting;
using UnityEngine;
using Zenject;
using static GoldenBoy.Extension.Extensions;

[System.Serializable]
public class LocalizeManager
{
    public Action m_updateLocalize;
    [SerializeField] private LocalizeDatabase m_localizeDatabase;
    [SerializeField] private LocalizeConfig _localizeConfig;
    private List<SystemLanguage> _availableLanguages => _localizeConfig.AvailableLanguages;
    private SystemLanguage _currentLanguage;
    private FileLogger _logger;

    public LocalizeManager()
    {
#if UNITY_EDITOR
        _logger = new();
        LoadConfig();
#endif
    }

    [Inject]
    private LocalizeManager(FileLogger fileLogger, LocalizeConfig localizeConfig)
    {
        _logger = fileLogger;
        if (localizeConfig == null)
            LoadConfig();
        else
            _localizeConfig = localizeConfig;
        SetSystemLanguage();
    }

    public string GetLocalizeText(string uid)
    {
        if (!m_localizeDatabase)
            return uid;

        return m_localizeDatabase.GetLocalizeText(uid);
    }

    private void SetSystemLanguage()
    {
        SystemLanguage systemLanguage = Application.systemLanguage;
        if (_availableLanguages.Contains(systemLanguage))
        {
            _currentLanguage = systemLanguage;
            LoadLocalizeDatabase(systemLanguage);
        }
        else
        {
            LoadDefaultLanguage();
        }
    }

    private void LoadDefaultLanguage()
    {
        if (_availableLanguages.Contains(SystemLanguage.English))
            _currentLanguage = SystemLanguage.English;
        else
            _currentLanguage = _availableLanguages[0];

        LoadLocalizeDatabase(_currentLanguage);
    }

    public void ChangeLanguage(SystemLanguage language)
    {
        if (!_availableLanguages.Contains(language))
            return;

        _currentLanguage = language;
        LoadLocalizeDatabase(_currentLanguage);
    }

    public SystemLanguage GetCurrentLanguage()
    {
        return _currentLanguage;
    }

    private void LoadLocalizeDatabase(SystemLanguage language)
    {
        string path = $"{LocalizeDatabase.PathToResources}/{language}";
        _logger.Log($"Loading {language} Localize DataBase with path: {path}");
        m_localizeDatabase = Resources.Load<LocalizeDatabase>(path);
        if (m_localizeDatabase == null)
        {
            _logger.LogError($"Can't load Localize DataBase with {path}");
            return;
        }
        m_updateLocalize?.Invoke();
    }

    private void LoadConfig()
    {
        string path = $"{LocalizeConfig.PathToResources}/LocalizeConfig";
        _localizeConfig = Resources.Load<LocalizeConfig>(path);
#if UNITY_EDITOR
        if (!_localizeConfig)
        {
            _localizeConfig = Extensions.EditorMethodsWrapper.CreateObjectInstance<LocalizeConfig>("LocalizeConfig", LocalizeConfig.PathToResources);
        }
#endif
    }

    public void ParseLocalizeData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR

        SerializedDictionary<SystemLanguage, SerializedDictionary<string, string>> m_localizeTextDict = new();

        foreach (SystemLanguage language in Enum.GetValues(typeof(SystemLanguage)))
        {
            if (!data[0].ContainsKey(language.ToString()))
                continue;

            m_localizeTextDict.Add(language, new());
        }

        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;


            foreach (SystemLanguage language in m_localizeTextDict.Keys)
            {
                string text = (string)row[language.ToString()];
                if (!string.IsNullOrEmpty(text))
                {
                    if (m_localizeTextDict[language].ContainsKey(uid))
                    {
                        Debug.LogError($"Duplicate keys detected with UID \"{uid}\"");
                    }
                    else
                    {
                        m_localizeTextDict[language].Add(uid, text);
                    }
                }
            }
        }

        for (int i = 0; i < _availableLanguages.Count; i++)
        {
            SystemLanguage language = _availableLanguages[i];
            if (!m_localizeTextDict.ContainsKey(language))
            {
                Debug.LogWarning($"Language {language} deleted!");
                _availableLanguages.RemoveAt(i);
                i--;
            }
        }

        foreach (SystemLanguage language in m_localizeTextDict.Keys)
        {
            if (!_availableLanguages.Contains(language))
            {
                _availableLanguages.Add(language);
                Debug.Log($"Language {language} discovered!");
                Extensions.EditorMethodsWrapper.CreateObjectInstance<LocalizeDatabase>(language.ToString(), LocalizeDatabase.PathToResources);
                Debug.Log($"Created LocalizeDatabase for {language}");
                UnityEditor.EditorUtility.SetDirty(_localizeConfig);
            }

            LoadLocalizeDatabase(language);
            m_localizeDatabase.SetLocalizeTexts(m_localizeTextDict[language]);
        }
#endif
    }

    public void ProcessingLocalizeData(List<string> objTypeNames, List<string> jsonData)
    {
#if UNITY_EDITOR
        List<Dictionary<string, object>> allTableRaw = new();
        for (int i = 0; i < objTypeNames.Count; i++)
        {
            string[] skipParse =
            {
                        "DLC","Wiki" // locales
                    };
            if (skipParse.Contains(objTypeNames[i]) || objTypeNames[i].StartsWith("~"))
                continue;

            string data = jsonData[i].Replace("\\n", "\n");
            List<Dictionary<string, object>> tableRaw = data.FromJson<List<Dictionary<string, object>>>();

            if (tableRaw.Count == 0)
                Debug.LogError($"Parse error: {objTypeNames[i]} sheet is empty!");

            allTableRaw.AddRange(tableRaw);
        }
        ParseLocalizeData(allTableRaw);
#endif
    }
}
