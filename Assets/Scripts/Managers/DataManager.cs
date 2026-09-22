using System;
using System.Collections.Generic;
using System.IO;
using GoldenBoy.FileLogger;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static GoldenBoy.Extensions;
using UnityEngine;
using Zenject;
using Cysharp.Threading.Tasks;
using Nakama;
using System.Linq;

public class DataManager
{
    private Dictionary<string, JObject> _uidData = new Dictionary<string, JObject>();
    private Dictionary<string, ILoadingDataObject> _serializeObjectByUid = new Dictionary<string, ILoadingDataObject>();
    public bool IsInitialized => _isGotData;
    private bool _isGotData = false;
    private GameSettings _gameSettings;
    private ClientManager _clientManager;

    [Inject]
    public void Construct(GameSettings gameSettings, ClientManager clientManager)
    {
        _gameSettings = gameSettings;
        _clientManager = clientManager;

        if (_isGotData)
            return;

        //LoadDataFromFile();
    }

    public void SendData(IUidObject serializeObject, JObject newData, SendDataKey sendDataKey)
    {
        if (serializeObject == null || newData == null)
            return;

        JObject uidData = new()
        {
            [serializeObject.UID] = newData
        };

        SendDataToServer(uidData, true, sendDataKey).Forget();

        //local merge data
        if (!_uidData.ContainsKey(serializeObject.UID))
            _uidData.Add(serializeObject.UID, newData);
        else
            MergeDeep(_uidData[serializeObject.UID], newData);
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

    // private void LoadDataFromFile()
    // {
    //     FileLogger.Log($"Loadling data");
    //     string filePath = Path.Combine(Application.persistentDataPath, "game_data.json");

    //     if (!File.Exists(filePath))
    //         CreateDefaultData();

    //     string json = File.ReadAllText(filePath);
    //     JObject allData = JObject.Parse(json);
    //     CheckDoneTasks(allData);
    //     ParceData(allData);

    //     _uidData.Clear();

    //     foreach (var prop in allData.Properties())
    //     {
    //         string uid = prop.Name;

    //         JObject data = prop.Value as JObject;

    //         if (data != null)
    //         {
    //             _uidData[uid] = data;
    //             if (_serializeObjectByUid.TryGetValue(uid, out var serializeObject))
    //             {
    //                 serializeObject.LoadData(data);
    //             }
    //         }
    //     }

    //     _isGotData = true;
    //     FileLogger.Log($"Finished Loadling data");
    // }

    public async UniTask LoadFromNakamaAsync()
    {
        var session = _clientManager.Session;
        var client = _clientManager.Client;

        var result = await client.ReadStorageObjectsAsync(session, new IApiReadStorageObjectId[]
        {
        new StorageObjectId
        {
            Collection = "save",
            Key = "game_data",
            UserId = session.UserId
        }
        });

        var storageObject = result.Objects.FirstOrDefault();
        if (storageObject == null)
        {
            FileLogger.LogError("Nakama: save/game_data not found");
            return;
        }

        var json = storageObject.Value;
        JObject allData = JObject.Parse(json);

        // await CheckDoneTasks(allData);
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

        _isGotData = true;
        FileLogger.Log($"Finished Loadling data");
    }

    // private void CreateDefaultData()
    // {
    //     JObject defaultData = new JObject
    //     {
    //         ["PlayerData"] = new JObject
    //         {
    //             ["characters"] = new JObject
    //             {
    //                 ["CommonHero1_0"] = new JObject
    //                 {
    //                     ["level"] = 1,
    //                     ["model"] = "CommonHero1"
    //                 }
    //             }
    //         },
    //         ["WorldObjects"] = new JObject
    //         {
    //             ["spawnResources"] = new JObject
    //             {
    //                 ["SpawnFood1"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.food.ToString()
    //                 },
    //                 ["SpawnFood2"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.food.ToString()
    //                 },
    //                 ["SpawnWood2"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.food.ToString()
    //                 },
    //                 ["SpawnStone3"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.food.ToString()
    //                 },
    //                 ["SpawnStone4"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.food.ToString()
    //                 },
    //                 ["SpawnCooper1"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.copper.ToString()
    //                 },
    //                 ["SpawnCooper2"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1000,
    //                     ["type"] = ResourcesEnum.copper.ToString()
    //                 },
    //                 ["SpawnWood1"] = new JObject
    //                 {
    //                     ["miningTime"] = 10,
    //                     ["resourceCount"] = 1500,
    //                     ["type"] = ResourcesEnum.wood.ToString()
    //                 }
    //             }
    //         }
    //     };
    //     GetData(defaultData);
    // }


    private async UniTask SendDataToServer(JObject packedData, bool mergeWithExisting = true, SendDataKey sendDataKey = SendDataKey.none)
    {
        var payload = new JObject
        {
            ["packedData"] = packedData,
            ["mergeWithExisting"] = mergeWithExisting
        };
        var session = _clientManager.Session;
        if (session == null)
            FileLogger.LogError("Session is disable!");
        var client = _clientManager.Client;
        string id = sendDataKey == SendDataKey.tookResources ? "extract_resource":"save_game_data";
        var rpc = await client.RpcAsync(session, "save_game_data", payload.ToString(Formatting.None));
    }
    // / <summary>
    // / Teample saving in local
    // / </summary>
    // private void GetData(JObject packedData, bool mergeWithExisting = true)
    // {
    //     string filePath = Path.Combine(Application.persistentDataPath, "game_data.json");

    //     JObject existingData = new JObject();
    //     if (File.Exists(filePath))
    //     {
    //         string existingJson = File.ReadAllText(filePath);
    //         existingData = JObject.Parse(existingJson);
    //     }

    //     if (mergeWithExisting)
    //     {
    //         PreprocessIncomingData(existingData, packedData);
    //         MergeDeep(existingData, packedData);
    //     }
    //     else
    //     {
    //         existingData = packedData;
    //     }

    //     string json = existingData.ToString(Formatting.Indented);
    //     File.WriteAllText(filePath, json);
    // }

    // private void PreprocessIncomingData(JObject existing, JObject incoming)
    // {
    //     TryToGetExtractResourceData(existing, incoming);
    // }

    // private void TryToGetExtractResourceData(JObject existing, JObject incoming)
    // {
    //     List<string> pathWrapsByExistBuildingsData = new() { "PlayerData", "buildings" };
    //     if (incoming.GetJObjectByKeys(pathWrapsByExistBuildingsData, out JObject buildingsData))
    //     {
    //         foreach (var prop in buildingsData)
    //         {
    //             JObject buildingData = prop.Value as JObject;
    //             if (buildingData["extractTime"] != null)
    //             {
    //                 long nextExtractedTime = buildingData["extractTime"].Value<long>();
    //                 List<string> pathWrapsByExistBuildData = new() { "PlayerData", "buildings", prop.Key };
    //                 if (existing.GetJObjectByKeys(pathWrapsByExistBuildData, out JObject currentBuildData))
    //                 {
    //                     long currentExtractedTime = currentBuildData["extractTime"].Value<long>();
    //                     long longPastTime = nextExtractedTime - currentExtractedTime;
    //                     BuildingModel buildingModel = GameModelManager.GetModel<BuildingModel>(prop.Key);
    //                     TryStringToEnumCount<ResourcesEnum>(buildingModel.GetProduction, out ResourcesEnum resourcesType, out int count);
    //                     int buildingLv = currentBuildData["level"].Value<int>();
    //                     int productCountByBuildLv = GameSettings.CalculateIncreasedResourceExtraction(count, buildingLv);
    //                     if (currentBuildData["worker"] != null)
    //                     {
    //                         int workerProfessionsLv = 0;
    //                         string workerUid = currentBuildData["worker"].Value<string>();
    //                         Profession workerProfession = buildingModel.GetWorkerProfession;
    //                         List<string> pathWrapsByExistWorkerData = new() { "PlayerData", "characters", workerUid };
    //                         if (existing.GetJObjectByKeys(pathWrapsByExistWorkerData, out JObject workerData))
    //                         {
    //                             if (workerData["professions"] != null && workerData["professions"][workerProfession.ToString()] != null)
    //                                 workerProfessionsLv = workerData["professions"][workerProfession.ToString()].Value<int>();
    //                         }
    //                         if (workerProfessionsLv == 0)
    //                         {
    //                             CharacterModel model = GameModelManager.GetModel<CharacterModel>(currentBuildData["worker"].Value<string>());
    //                             workerProfessionsLv = model.GetProfessionLevel(workerProfession);
    //                         }

    //                         productCountByBuildLv = (int)(productCountByBuildLv + (workerProfessionsLv * GameSettings.ProfessionProductMultiply * productCountByBuildLv));
    //                     }
    //                     int productCountByTime = (int)(productCountByBuildLv * (longPastTime / buildingModel.GetProductionCost));
    //                     AddPlayerResources(existing, resourcesType, productCountByTime);
    //                 }

    //             }
    //         }
    //     }
    // }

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

    /* Moved to Nakama server/src/tasks.ts
    private async UniTask CheckDoneTasks(JObject allData)  //todo - need movet to server
    {
        JObject tasksObj = allData["tasks"] as JObject;
        if (tasksObj == null) return;

        long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        List<string> taskKeysForDeleted = new List<string>();

        foreach (var prop in tasksObj)
        {
            JObject taskData = prop.Value as JObject;
            if (taskData == null) continue;
            JToken finishTimeToken = taskData["finishTime"];
            long finishTime = finishTimeToken.Value<long>();

            if (finishTime <= currentTime)
            {
                FinishTask(allData, taskData);
                taskKeysForDeleted.Add(prop.Key);
            }
        }

        if (taskKeysForDeleted.Count > 0)
        {
            foreach (string taskKey in taskKeysForDeleted)
                tasksObj.Remove(taskKey);

            await SendDataToServer(allData, mergeWithExisting: false);
        }
    }
    */

    // private void ParceData(JObject allData)  //Moved to server
    // {
    //     JObject playerData = allData["PlayerData"] as JObject;
    //     if (playerData["tookResources"] != null)
    //     {
    //         JObject WorldData = allData["WorldObjects"] as JObject;
    //         JObject spawnResources = WorldData["spawnResources"] as JObject;
    //         JObject tookResources = allData["PlayerData"]["tookResources"] as JObject;
    //         foreach (var tookResourcePair in tookResources)
    //         {
    //             JObject tookResource = tookResourcePair.Value as JObject;
    //             string resourceUid = tookResource["uid"]?.Value<string>();
    //             spawnResources.Remove(resourceUid);
    //             string resourceType = tookResource["type"]?.Value<string>();
    //             if (Enum.TryParse<ResourcesEnum>(resourceType, out ResourcesEnum type))
    //             {
    //                 int resourceCount = tookResource["count"].Value<int>();
    //                 if (resourceCount > 0)
    //                     AddPlayerResources(allData, type, resourceCount);
    //             }
    //         }
    //         playerData.Remove("tookResources");
    //         GetData(allData, mergeWithExisting: false);
    //     }
    // }

    /* Moved to Nakama server/src/tasks.ts
    private void FinishTask(JObject allData, JObject taskData)
    {
        TaskType taskType = (TaskType)Enum.Parse<TaskType>(taskData["type"]?.Value<string>());
        if (taskType == TaskType.AutoAttackTask || taskType == TaskType.ManualAttackTask)
        {
            BattleData battleData = BattleData.FromJson(taskData["battleData"] as JObject);
            JObject PlayerData = allData["PlayerData"] as JObject;
            JObject charactersData = PlayerData["characters"] as JObject;
            int playerSquadindex = battleData.SquadControllersUIDs.FindIndex(x => x.Contains("PlayerSquad"));
            Dictionary<string, int> playerCharactersHp = new();
            for (int i = 0; i < battleData.battleSteps.Count; i++)
            {
                BattleStep step = battleData.battleSteps[i];
                if (step.SquadTurnIndex == playerSquadindex)
                    continue;

                for (int x = 0; x < step.Actions.Count; x++)
                {
                    BattleAction battleAction = step.Actions[x];
                    if (battleAction.SquadTargetIndex != playerSquadindex)
                        continue;

                    string targetCharacterUid = battleAction.CharacterTargetUid;
                    if (charactersData[targetCharacterUid] == null)
                        continue;


                    if (!playerCharactersHp.ContainsKey(battleAction.CharacterTargetUid))
                    {
                        int currentHp = 0;
                        if (charactersData[targetCharacterUid]["hp"] != null)
                        {
                            currentHp = charactersData[targetCharacterUid]["hp"].Value<int>();
                        }
                        else
                        {
                            string characterModelUid = charactersData[targetCharacterUid]["model"].Value<string>();
                            CharacterModel characterModel = GameModelManager.GetModel<CharacterModel>(characterModelUid);
                            int characterModelLevel = charactersData[targetCharacterUid]["level"].Value<int>();
                            currentHp = _gameSettings.GetHeroHpStat(characterModel, characterModelLevel);
                        }
                        playerCharactersHp.Add(targetCharacterUid, currentHp);
                    }
                    playerCharactersHp[targetCharacterUid] += battleAction.Value;
                }

            }
            bool isPlayerWinner = false;
            foreach (KeyValuePair<string, int> characterHp in playerCharactersHp)
            {
                charactersData[characterHp.Key]["hp"] = characterHp.Value < 0 ? 0 : characterHp.Value;
                if (characterHp.Value > 0)
                    isPlayerWinner = true;
            }
            if (isPlayerWinner)
            {
                string enemySquadUid = battleData.SquadControllersUIDs.Find(x => !x.Contains("PlayerSquad"));
                if (allData["WorldObjects"][enemySquadUid] == null)
                    allData["WorldObjects"][enemySquadUid] = new JObject();
                allData["WorldObjects"][enemySquadUid]["dead"] = true;
            }
            else
            {
                JObject squads = PlayerData["squads"] as JObject;
                string playerSquadUid = battleData.SquadControllersUIDs[playerSquadindex];
                if (squads[playerSquadUid] == null)
                    return;
                JToken squadData = squads[playerSquadUid];
                JToken positionToken = squadData["position"];
                positionToken?.Parent?.Remove();
            }
        }
        else if (taskType == TaskType.BuildTask)
        {
            string buildingUid = taskData["buildingUid"]?.Value<string>();
            if (buildingUid != null)
            {
                JObject playerData = allData["PlayerData"] as JObject;
                JObject BuildingsData = playerData["buildings"] as JObject;
                if (BuildingsData == null)
                {
                    BuildingsData = new();
                    playerData["buildings"] = BuildingsData;
                }

                if (BuildingsData[buildingUid] == null)
                    BuildingsData[buildingUid] = new JObject(); ;
                JObject BuildingData = BuildingsData[buildingUid] as JObject;
                int currentLevel = BuildingData["level"]?.Value<int>() ?? 0;
                int taskLevel = taskData["level"].Value<int>();
                if (taskLevel > currentLevel)
                    BuildingData["level"] = taskLevel;

                if (currentLevel == 0)
                {
                    BuildingModel buildingModel = GameModelManager.GetModel<BuildingModel>(buildingUid);
                    if (buildingModel != null && buildingModel.GetBuildingType == BuildingType.Resource)
                        BuildingData["extractTime"] = taskData["finishTime"];
                }
            }
        }
        else if (taskType == TaskType.QueueTask)
        {
            JArray _queueData = taskData["queue"] as JArray;
            for (int i = 0; i < _queueData.Count; i++)
            {
                JObject queueTaskData = _queueData[i] as JObject;
                FinishTask(allData, queueTaskData);
            }
        }
        else if (taskType == TaskType.ResourceTask)
        {
            string resourceUid = taskData["resourceUid"]?.Value<string>();
            if (resourceUid != null)
            {
                JObject WorldData = allData["WorldObjects"] as JObject;
                JObject spawnResources = WorldData["spawnResources"] as JObject;
                if (spawnResources != null && spawnResources[resourceUid] != null)
                {
                    if (spawnResources[resourceUid] is JObject spawnResourcesObj)
                    {
                        string resourceType = spawnResourcesObj["type"]?.Value<string>();
                        if (Enum.TryParse<ResourcesEnum>(resourceType, out ResourcesEnum type))
                        {
                            int resourceCount = spawnResourcesObj["resourceCount"].Value<int>();
                            if (resourceCount > 0)
                                AddPlayerResources(allData, type, resourceCount);
                        }
                        spawnResources.Remove(resourceUid);
                    }
                }
            }
        }
        else if (taskType == TaskType.SquadReturnTask)
        {
            string squadUid = taskData["runner"].Value<string>();
            JObject playerData = allData["PlayerData"] as JObject;
            JObject squads = playerData["squads"] as JObject;
            if (squads[squadUid] == null)
                return;
            JToken squadData = squads[squadUid];
            JToken positionToken = squadData["position"];
            positionToken?.Parent?.Remove();
        }
        else if (taskType == TaskType.SquadWalkTask)
        {
            string squadUid = taskData["runner"].Value<string>();
            JObject playerData = allData["PlayerData"] as JObject;
            JObject squads = playerData["squads"] as JObject;
            if (squads[squadUid] == null)
                return;
            JObject squadData = squads[squadUid] as JObject;
            JObject path = taskData["path"] as JObject;
            JArray finishPosArray = path["toPos"] as JArray;
            squadData["position"] = finishPosArray;
        }
        else if (taskType == TaskType.TrainTask)
        {

        }
    }
    */

    private void AddPlayerResources(JObject allData, ResourcesEnum resourceType, int resourceCount)
    {
        if (allData["PlayerData"]["resources"] == null)
        {
            allData["PlayerData"]["resources"] = new JObject()
            {
                [resourceType.ToString()] = resourceCount
            };
        }
        else if (allData["PlayerData"]["resources"][resourceType.ToString()] == null)
        {
            allData["PlayerData"]["resources"][resourceType.ToString()] = resourceCount;
        }
        else
        {
            int existingCount = allData["PlayerData"]["resources"][resourceType.ToString()].Value<int>();
            allData["PlayerData"]["resources"][resourceType.ToString()] = existingCount + resourceCount;
        }
    }
}
