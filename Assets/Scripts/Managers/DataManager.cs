using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class DataManager : MonoBehaviour, IInitializeObject
{
    private Dictionary<string, JObject> _uidData = new Dictionary<string, JObject>();
    private Dictionary<string, ILoadingDataObject> _serializeObjectByUid = new Dictionary<string, ILoadingDataObject>();
    public bool IsInitialized => _initialized;
    private bool _initialized = false;

    public async UniTask Initialize()
    {
        if (_initialized)
            return;

        LoadDataFromFile();
        _initialized = true;
    }

    public void SendData(IUidObject serializeObject, JObject newData)
    {
        if (serializeObject == null || newData == null)
            return;

        JObject packedData = new JObject();
        packedData[serializeObject.UID] = newData;
        SaveData(packedData);
    }

    public JObject LoadData(ILoadingDataObject serializeObject)
    {
        return _uidData.TryGetValue(serializeObject.UID, out JObject data) ? data : null;
    }

    public void SubscribeSerializeObject(ILoadingDataObject serializeObject)
    {
        if (!_serializeObjectByUid.ContainsKey(serializeObject.UID))
            _serializeObjectByUid.Add(serializeObject.UID, serializeObject);

        JObject data = LoadData(serializeObject);
        if (data != null)
            serializeObject.LoadData(data);
    }

    public void UnsubscribeSerializeObject(ILoadingDataObject serializeObject)
    {
        if (_serializeObjectByUid.ContainsKey(serializeObject.UID))
            _serializeObjectByUid.Remove(serializeObject.UID);
    }

    private void LoadDataFromFile()
    {
        string filePath = Path.Combine(Application.persistentDataPath, "game_data.json");

        if (!File.Exists(filePath))
            CreateDefaultData();

        string json = File.ReadAllText(filePath);
        JObject allData = JObject.Parse(json);
        CheckDoneTasks(allData);

        _uidData.Clear();

        foreach (var prop in allData.Properties())
        {
            string uid = prop.Name;
            JObject data = prop.Value as JObject;

            if (data != null)
            {
                _uidData[uid] = data;
                if (_serializeObjectByUid.TryGetValue(uid, out var serializeObject))
                {
                    serializeObject.LoadData(data);
                }
            }
        }
    }

    private void CreateDefaultData()
    {
        JObject defaultData = new JObject
        {
            ["PlayerData"] = new JObject
            {
                ["characters"] = new JObject { ["CommonHero1"] = new JObject { ["level"] = 1 } }
            },
            ["spawnResources"] = new JObject
            {
                ["SpawnFood1"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1000,
                    ["type"] = ResourcesEnum.food.ToString()
                },
                ["SpawnWood2"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1000,
                    ["type"] = ResourcesEnum.food.ToString()
                },
                ["SpawnStone3"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1000,
                    ["type"] = ResourcesEnum.food.ToString()
                },
                ["SpawnStone4"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1000,
                    ["type"] = ResourcesEnum.food.ToString()
                },
                ["SpawnCooper1"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1000,
                    ["type"] = ResourcesEnum.copper.ToString()
                },
                ["SpawnCooper2"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1000,
                    ["type"] = ResourcesEnum.copper.ToString()
                },
                ["SpawnWood1"] = new JObject
                {
                    ["miningTime"] = 10,
                    ["resourceCount"] = 1500,
                    ["type"] = ResourcesEnum.wood.ToString()
                }
            }
        };
        SaveData(defaultData);
    }

    private void SaveData(JObject packedData)
    {
        string filePath = Path.Combine(Application.persistentDataPath, "game_data.json");

        JObject existingData = new JObject();
        if (File.Exists(filePath))
        {
            string existingJson = File.ReadAllText(filePath);
            existingData = JObject.Parse(existingJson);
        }

        MergeDeep(existingData, packedData);

        string json = existingData.ToString(Formatting.Indented);
        File.WriteAllText(filePath, json);
    }

    private void MergeDeep(JObject target, JObject source)
    {
        foreach (var sourceProp in source.Properties())
        {
            var targetToken = target[sourceProp.Name];

            if (targetToken == null)
            {
                target[sourceProp.Name] = sourceProp.Value.DeepClone();
            }
            else if (sourceProp.Value is JObject sourceObj && targetToken is JObject targetObj)
            {
                MergeDeep(targetObj, sourceObj);
            }
            else if (sourceProp.Value is JArray sourceArray && targetToken is JArray targetArray)
            {
                if (!JToken.DeepEquals(sourceArray, targetArray))
                {
                    target[sourceProp.Name] = sourceArray.DeepClone();
                }
            }
            else
            {
                if (!JToken.DeepEquals(targetToken, sourceProp.Value))
                {
                    target[sourceProp.Name] = sourceProp.Value.DeepClone();
                }
            }
        }
    }

    private void CheckDoneTasks(JObject allData)
    {
        JArray tasksArray = allData["tasks"] as JArray;
        if (tasksArray == null) return;

        long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        foreach (JToken taskToken in tasksArray)
        {
            JObject taskData = taskToken as JObject;
            if (taskData == null) continue;

            JToken finishTimeToken = taskData["finishTime"];
            if (finishTimeToken == null)
            {
                long finishTime = finishTimeToken.Value<long>();
                if (finishTime <= currentTime)
                {
                    TaskType taskType = (TaskType)Enum.Parse<TaskType>(taskData["type"]?.Value<string>());
                    switch (taskType)
                    {
                        case TaskType.ResourceTask:
                            string resourceUid = taskData["resourceUid"]?.Value<string>();
                            break;
                    }
                }
            }
        }
    }
}
