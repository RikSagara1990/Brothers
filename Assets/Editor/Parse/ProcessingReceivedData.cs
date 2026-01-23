using System.Collections.Generic;
using System.Linq;
using TinyJson;
using UnityEngine;

public static class ProcessingReceivedData
{
    public static void ProcessingData(List<string> objTypeNames, List<string> jsonData)
    {
        for (int i = 0; i < objTypeNames.Count; i++)
        {
            string[] skipParse =
            {
                        "DLC",
                        "Titles", "Wiki" // locales
                    };
            if (skipParse.Contains(objTypeNames[i]) || objTypeNames[i].StartsWith("~"))
                continue;

            UpdateVariables(jsonData[i]);
            jsonData[i] = ApplyVariables(jsonData[i]);
            string data = jsonData[i].Replace("\\n", "\n");
            List<Dictionary<string, object>> tableRaw = data.FromJson<List<Dictionary<string, object>>>();
            List<Dictionary<string, object>> table = new List<Dictionary<string, object>>();

            if (tableRaw.Count == 0)
                Debug.LogError($"Parse error: {objTypeNames[i]} sheet is empty!");

            if (objTypeNames[i] == "Buldings")
            {
                BuildingModel.ParseData(tableRaw);
                continue;
            }
            else if (objTypeNames[i] == "Workers")
            {
                WorkerModel.ParseData(tableRaw);
                continue;
            }
            else if (objTypeNames[i] == "ResourceSpawn")
            {
                ResourceSpawnModel.ParseData(tableRaw);
                continue;
            }
            else if (objTypeNames[i] == "Heroes")
            {
                HeroModel.ParseData(tableRaw);
                continue;
            }
            else if (objTypeNames[i] == "Warriors")
            {
                WarriorModel.ParseData(tableRaw);
                continue;
            }
            else if (objTypeNames[i] == "Loots")
            {
                LootModel.ParseData(tableRaw);
                continue;
            }
            else if (objTypeNames[i] == "Quests")
            {
                QuestModel.ParseData(tableRaw);
                continue;
            }

            if (table.Count == 0)
                continue;
        }
    }

    private static void UpdateVariables(string jsonData)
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

    private static string ApplyVariables(string jsonData)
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

}
