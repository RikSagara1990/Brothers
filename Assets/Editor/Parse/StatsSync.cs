using System;
using System.Collections;
using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using TinyJson;

public class StatsSync
{
    public static StatsSync instance;

    private const string SheetParseStopper = "/";
    private const char RowParseStopper = '-';
    public struct LoadingResult
    {
        public bool error;
        public string resultMessage;
    }

    public string balanceTableUrl = "10MK3UD2IXwXePLTpNcZ5ttR9xz6WFIyMB4H9bYagLlk";
    public string localizeTableUrl = "1_OGEStOIl26H7z913nRw9oqSXhwBekr7e66eM5ZnPO8";

    public static void Download(DownloadState tableType)
    {
        if (instance == null)
            instance = new();

        if (instance.loading)
            return;

        instance.m_downloadState = tableType;
        if (instance.m_downloadState == DownloadState.None)
            instance.m_downloadState = DownloadState.Balance;

        instance.OnEnable();
        Debug.Log($"Get {instance.m_downloadState} Table");
        instance.GetData();
    }

    public enum DownloadState { Balance, Localize, None }

    private DownloadState m_downloadState = DownloadState.None;

    private Color GetDownloadButtonColor()
    {
#if UNITY_EDITOR

        if (loading)
            return Color.HSVToRGB(0,
                Mathf.Cos((float)UnityEditor.EditorApplication.timeSinceStartup + 1f) * 0.225f + 0.325f, 1);
#endif
        return Color.green;
    }

    private const bool Runtime = true;
    public bool loading { get; private set; }
    public LoadingResult lastLoadingResult;
    private Logger m_logger;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else if (instance != this)
        {
            //Destroy(gameObject);
            return;
        }
    }

    private IEnumerator Start()
    {
#if !UNITY_EDITOR
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
#endif

        LoadData();
        yield return null;
    }

    private void LoadData()
    {
#if (UNITY_EDITOR)
        GetData();
#endif
    }

    public void GetData()
    {
        if (loading)
            return;
        loading = true;

        lastLoadingResult = new LoadingResult();

        //CloudConnector.Instance.SpreadsheetId = tableUrl;
        if (m_downloadState == DownloadState.Localize)
            CloudConnectorEditor.SpreadsheetId = localizeTableUrl;
        else
            CloudConnectorEditor.SpreadsheetId = balanceTableUrl;

        CloudConnectorCore.GetAllTables(false);
    }

    private void ParseData(CloudConnectorCore.QueryType query, List<string> objTypeNames, List<string> jsonData)
    {
        try
        {
            if (query == CloudConnectorCore.QueryType.getAllTables)
            {
                if (m_downloadState == DownloadState.Balance)
                    ProcessingReceivedData.ProcessingData(objTypeNames, jsonData);
                else if (m_downloadState == DownloadState.Localize)
                {
                    LocalizeManager localizeManager = new();
                    localizeManager.ProcessingLocalizeData(objTypeNames, jsonData);
                }
                // Parse sheets
                // for (int i = 0; i < objTypeNames.Count; i++)
                // {
                //     string[] skipParse =
                //     {
                //         "DLC",
                //         "Titles", "Wiki" // locales
                //     };
                //     if (skipParse.Contains(objTypeNames[i]) || objTypeNames[i].StartsWith("~"))
                //         continue;

                //     UpdateVariables(jsonData[i]);
                //     jsonData[i] = ApplyVariables(jsonData[i]);
                //     string data = jsonData[i].Replace("\\n", "\n");
                //     List<Dictionary<string, object>> tableRaw = data.FromJson<List<Dictionary<string, object>>>();
                //     List<Dictionary<string, object>> table = new List<Dictionary<string, object>>();

                //     if (tableRaw.Count == 0)
                //         Debug.LogError($"Parse error: {objTypeNames[i]} sheet is empty!");

                //     if (objTypeNames[i] == "Text")
                //     {
                //         CharacterLocalizeTexts characterLocalizeTexts =
                //             Resources.Load<CharacterLocalizeTexts>("CharacterLocalizeTexts/CharacterLocalizeTexts");
                //         characterLocalizeTexts.ParseData(tableRaw);
                //         continue;
                //     }

                //     if (table.Count == 0)
                //         continue;
                // }
            }

            OnDataParsed();
            OnDataReceived();
        }
        catch (Exception e)
        {
            Debug.LogError("Data processing error: " + e);
            OnDisable();
            loading = false;
            m_downloadState = DownloadState.None;
        }
    }

    private void OnDataParsed()
    {
    }

    private void OnDataReceived()
    {
        loading = false;

        OnDisable();
        m_downloadState = DownloadState.None;
        loading = false;
        Debug.Log("All data received!");
        //UnityEditor.EditorUtility.SetDirty(this);
    }

    private string ApplyVariables(string jsonData)
    {
        string data = jsonData.Replace("\\n", "\n");
        List<Dictionary<string, object>> dict = data.FromJson<List<Dictionary<string, object>>>();

        if (dict.Count <= 0 || !dict[0].ContainsKey("UID")) return dict.ToJson();

        foreach (Dictionary<string, object> row in dict)
        {
            if (!(row["UID"] is string))
                continue;
            string uid = (string)row["UID"];

            // GameSettings.VariablesForItem variables = gameSettings.variablesForItems.Find(x => x.UID == uid);
            // if (variables == null)
            //     continue;
            // for (int i = 0; i < variables.keys.Count && i < variables.values.Count; i++)
            // {
            //     string variableKey = variables.keys[i];
            //     string variableValue = variables.values[i];
            //
            //     List<string> keys = new List<string>(row.Keys);
            //     foreach (string dictKey in keys.Where(dictKey => row[dictKey] is string))
            //         row[dictKey] = ((string)row[dictKey]).Replace("{" + variableKey + "}", variableValue);
            // }
        }
        return dict.ToJson();
    }

    private void UpdateVariables(string jsonData)
    {
        string data = jsonData.Replace("\\n", "\n");
        List<Dictionary<string, object>> dict = data.FromJson<List<Dictionary<string, object>>>();

        if (dict == null || dict.Count <= 0 || !dict[0].ContainsKey("Variables") || !dict[0].ContainsKey("UID")) return;

        foreach (Dictionary<string, object> row in dict)
        {
            if (!(row["UID"] is string))
                continue;
            if (!(row["Variables"] is string))
                continue;
            string uid = (string)row["UID"];
            string[] powers = ((string)row["Variables"]).Replace(" ", string.Empty).Split(',');

            // GameSettings.VariablesForItem variable = gameSettings.variablesForItems.Find(x => x.UID == uid);
            // if (variable == null)
            // {
            //     variable = new GameSettings.VariablesForItem {UID = uid};
            //     gameSettings.variablesForItems.Add(variable);
            // }
            // else
            // {
            //     variable.keys.Clear();
            //     variable.values.Clear();
            // }

            foreach (string power in powers)
            {
                if (power == "")
                    continue;
                if (!power.Contains("=") || power.IndexOf("=", System.StringComparison.Ordinal) == 0 || power.IndexOf("=", System.StringComparison.Ordinal) == power.Length - 1)
                {
                    Debug.LogWarning("Wrong syntax: " + power);
                    continue;
                }
                string key = power.Substring(0, power.IndexOf("=", System.StringComparison.Ordinal));
                string value = power.Substring(power.IndexOf("=", System.StringComparison.Ordinal) + 1);
                // variable.keys.Add(key);
                // variable.values.Add(value);
            }
            // if (variable.keys.Count == 0)
            //     gameSettings.variablesForItems.Remove(variable);
        }

    }

    private void SheetsCallback(string response)
    {
        bool error = false;
        string logOutput;
        switch (response)
        {
            case CloudConnectorCore.MSG_OBJ_CREATED_OK:
                logOutput = "Object saved correctly.";
                break;

            case CloudConnectorCore.MSG_TBL_CREATED_OK:
                logOutput = "Worksheet table created correctly.";
                break;

            case CloudConnectorCore.MSG_OBJ_DATA:
                logOutput = "Object data received correctly.";
                break;

            case CloudConnectorCore.MSG_TBL_DATA:
                logOutput = "Table data received correctly.";
                break;

            case CloudConnectorCore.MSG_TBLS_DATA:
                logOutput = "All DB data received correctly.";
                break;

            case CloudConnectorCore.MSG_OBJ_UPDT:
                logOutput = "Object updated correctly.";
                break;

            case CloudConnectorCore.MSG_OBJ_DEL:
                logOutput = "Object deleted from DB.";
                break;

            case CloudConnectorCore.MSG_MISS_PARAM:
                logOutput = "Parsing Error: Missing parameters.";
                error = true;
                break;

            case CloudConnectorCore.MSG_TIME_OUT:
                logOutput = "Operation timed out, connection aborted. Check your internet connection and try again.";
                error = true;
                break;

            case CloudConnectorCore.MSG_CONN_ERR:
                logOutput = "Undefined connection error.";
                error = true;
                break;

            case CloudConnectorCore.MSG_BAD_PASS:
                logOutput = "Error: password incorrect.";
                error = true;
                break;

            default:
                logOutput = "Undefined server response: \n" + response;
                error = true;
                break;
        }

        lastLoadingResult = new LoadingResult { error = error, resultMessage = logOutput };
        if (error)
        {
            // TODO: Show error panel
            loading = false;
        }
    }

    private void OnDisable()
    {
        // Remove listeners.
        CloudConnectorCore.processedResponseCallback.RemoveListener(ParseData);
        CloudConnectorCore.rawResponseCallback.RemoveListener(SheetsCallback);
    }

    private void OnEnable()
    {
        // Subscribe for catching cloud responses.
        CloudConnectorCore.processedResponseCallback.AddListener(ParseData);
        CloudConnectorCore.rawResponseCallback.AddListener(SheetsCallback);
    }

    public static bool HaveStringValue(Dictionary<string, object> row, string key, bool countMinus = false)
    {
        bool result = row.ContainsKey(key) && !string.IsNullOrEmpty(row[key].ToString());
        if (countMinus)
            return result;

        return result && row[key].ToString() != "-";
    }

    public static bool TryGetStringValue(Dictionary<string, object> row, string key, out string val, bool countMinus = false)
    {
        val = String.Empty;
        if (!HaveStringValue(row, key, countMinus))
            return false;

        val = row[key].ToString();
        return true;
    }

    public static bool IsStringHaveData(string str)
    {
        return !string.IsNullOrEmpty(str) && str != "-";
    }

    public static bool TryParseIntObject(Dictionary<string, object> row, string field, out int result)
    {
        object obj = row.ContainsKey(field) ? row[field] : null;
        if (obj is "-" or "")
        {
            result = 0;
            return true;
        }
        if (obj is float f)
        {
            result = (int)f;
            return true;
        }
        if (obj is double d)
        {
            result = (int)d;
            return true;
        }
        if (obj is int i)
        {
            result = i;
            return true;
        }

        result = 0;
        return false;
    }

    public static bool TryParseBoolObject(Dictionary<string, object> row, string field, out bool result)
    {
        object obj = row.ContainsKey(field) ? row[field] : null;
        if (obj is bool b)
        {
            result = b;
            return true;
        }

        if (obj is "-" or "")
        {
            result = false;
            return true;
        }

        if (obj is string s)
        {
            result = s.ToLower() == "true";
            return true;
        }

        result = false;
        return false;
    }

    public static bool TryParseIntRangeObject(Dictionary<string, object> row, string field, out Extensions.MinMaxInt result)
    {
        object obj = row.ContainsKey(field) ? row[field] : null;
        if (obj is "-" or "")
        {
            result = default;
            return true;
        }

        if (obj is int i)
        {
            result = new Extensions.MinMaxInt(i);
            return true;
        }

        if (obj is float f)
        {
            result = new Extensions.MinMaxInt((int)f);
            return true;
        }

        if (obj is double d)
        {
            result = new Extensions.MinMaxInt((int)d);
            return true;
        }

        if (obj is string s)
        {
            bool success = Extensions.MinMaxInt.TryParse(s, out result);
            return success;
        }

        result = default;
        return false;
    }
}
