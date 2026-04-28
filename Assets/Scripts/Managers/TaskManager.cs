using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class TaskManager : MonoLoadingDataObject, ISendDeltaDataObject
{
    private Dictionary<string, List<ITask>> _sceneTasks = new();
    private PlayerData _playerData;
    private ServiceRegistry _serviceRegistry;
    private ManagerTerrainGrid _managerTerrainGrid;
    private LoadSceneManager _loadSceneManager;
    private UIManager _uiManager;
    private GameSettings _gameSettings;
    private DiContainer _container;


    [Inject]
    public void Construct(
    PlayerData playerData,
    ManagerTerrainGrid managerTerrainGrid,
    LoadSceneManager loadSceneManager,
    UIManager uiManager,
    GameSettings gameSettings,
    ServiceRegistry serviceRegistry,
    DiContainer container
    )
    {
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _loadSceneManager = loadSceneManager;
        _uiManager = uiManager;
        _gameSettings = gameSettings;
        _serviceRegistry = serviceRegistry;
        _container = container;
    }

    public ManualAttackTask CreateManualAttackTask(PlayerSquadController playerSquadController, SquadController enemySquad, bool attack, List<Vector3> path)
    {
        ManualAttackTask task = new ManualAttackTask(path, playerSquadController, enemySquad, _uiManager, attack);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public TaskQueue CreateTaskQueue(PlayerSquadController attackingSquad, SquadController defendingSquad, List<Vector3> path)
    {
        List<ITask> taskList = new();
        SquadWalkTask squadWalkTask = new SquadWalkTask(path, attackingSquad, _uiManager);
        taskList.Add(squadWalkTask);
        AutoAttackTask attackTask = new AutoAttackTask(squadWalkTask.GetFinishTime(), attackingSquad, defendingSquad, _uiManager, _gameSettings);
        taskList.Add(attackTask);
        if (!_serviceRegistry.Has<SettlementController>())
        {
            FileLogger.LogError("There is not loggic for scene without SettlementController", gameObject);
            return null;
        }
        SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
        List<Vector3> returnPath = _managerTerrainGrid.GetPathOnVectors(path[path.Count - 1], settlementController.characterBridgehead.transform.position, false);
        SquadReturnTask squadReturnTask = new SquadReturnTask(returnPath, attackingSquad, _uiManager, settlementController.characterBridgehead, attackTask.GetFinishTime());
        taskList.Add(squadReturnTask);

        TaskQueue taskQueue = new TaskQueue(taskList);
        FileLogger.Log($"Create task : {taskQueue.GetLogInfo()}", gameObject);
        AddTask(taskQueue);
        return taskQueue;
    }

    public SquadReturnTask CreateSquadReturnTask(List<Vector3> path, PlayerSquadController squadController)
    {
        if (!_serviceRegistry.Has<SettlementController>())
        {
            FileLogger.LogError("There is not loggic for scene without SettlementController", gameObject);
            return null;
        }
        SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
        SquadReturnTask task = new SquadReturnTask(path, squadController, _uiManager, settlementController.characterBridgehead);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public SquadWalkTask CreateSquadWalkTask(List<Vector3> path, SquadController squadController)
    {
        SquadWalkTask task = new SquadWalkTask(path, squadController, _uiManager);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public ResourceTask CreateResourceTask(ResourceObject resource)
    {
        PlayerCharacterController workerController = _playerData.GetFreeCharacter();
        if (workerController == null)
        {
            FileLogger.Log($"You haven't free workers", gameObject);
            _uiManager.CharactersPanel.Show(_playerData.GetCharacters);
            return null;
        }
        Vector3 startPos = workerController.GetPosition();
        Vector3 toPos = resource.WorkingPosition;
        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(startPos, toPos, true);
        if (path == null)
        {
            FileLogger.Log($"You can't go to {gameObject.name}", gameObject);
            return null;
        }

        ResourceTask task;

        if (!_serviceRegistry.Has<SettlementController>())
        {
            FileLogger.LogError("There is not loggic for scene without SettlementController", gameObject);
            return null;
        }
        SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
        if (settlementController.IsPointInBounds(toPos))
        {
            task = _container.Instantiate<ResourceTask>(new object[] { path, workerController, resource, _uiManager });
        }
        else
        {
            Vector3 resourceBuildingExit = settlementController.GetResourcesBuildingExit;
            List<Vector3> fromPath = _managerTerrainGrid.GetPathOnVectors(toPos, resourceBuildingExit, true);
            task = _container.Instantiate<ResourceTask>(new object[] { path, workerController, resource, _uiManager, fromPath });
        }

        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        JObject data = task.ToJson();
        SendDeltaData(data);
        //to do add in tasks
        AddTask(task);
        return task;
    }

    public BuildTask CreateBuildingTask(BuildingController buildingController, int level)
    {
        if (!_serviceRegistry.Has<SettlementController>())
        {
            FileLogger.LogError("There is not loggic for scene without SettlementController", gameObject);
            return null;
        }
        SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
        PlayerCharacterController workerController = settlementController.GetBuildingController("ImprovementBuilding_Town").GetCurrentWorker;

        if (workerController == null || workerController.IsHaveTask())
            workerController = _playerData.GetFreeCharacter();

        if (workerController == null)
        {
            FileLogger.Log($"You haven't free workers", gameObject);
            _uiManager.CharactersPanel.Show(_playerData.GetCharacters);
            return null;
        }
        Vector3 startPos = workerController.GetPosition();
        Vector3 toPos = buildingController.GetExitPosition;
        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(startPos, toPos, true);
        if (path == null)
        {
            FileLogger.LogError($"You can't go to {gameObject.name}", gameObject);
            return null;
        }
        BuildTask task = new BuildTask(path, workerController, buildingController, level, _uiManager);
        _playerData.RemoveResource(buildingController.GetPurchaseCost());
        buildingController.SetTask(task);
        FileLogger.Log($"Create task : {task.GetLogInfo()}");
        AddTask(task);
        return task;
    }

    public TrainTask CreateTrainTask(MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count)
    {
        TrainTask task = new TrainTask(_playerData, militaryYard, warriorModel, count, _uiManager);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public void AddTask(ITask task)
    {
        if (_sceneTasks.ContainsKey(_loadSceneManager.CurrentSceneName))
            _sceneTasks[_loadSceneManager.CurrentSceneName].Add(task);
        else
        {
            _sceneTasks.Add(_loadSceneManager.CurrentSceneName, new List<ITask>() { task });
        }
    }

    private void Update()
    {
        if (_sceneTasks == null || _sceneTasks.Count == 0 || string.IsNullOrEmpty(_loadSceneManager.CurrentSceneName) || !_sceneTasks.ContainsKey(_loadSceneManager.CurrentSceneName))
            return;

        foreach (ITask task in _sceneTasks[_loadSceneManager.CurrentSceneName])
        {
            if (task.IsFinished())
            {
                FileLogger.Log($"Finish task : {task.GetLogInfo()}", gameObject);
                _sceneTasks[_loadSceneManager.CurrentSceneName].Remove(task);
                if (_sceneTasks[_loadSceneManager.CurrentSceneName].Count == 0)
                    _sceneTasks.Remove(_loadSceneManager.CurrentSceneName);
                break;
            }
            else
            {
                task.UpdateTask();
            }
        }
    }

    #region MonoLoadingDataObject
    public override string UID => "Tasks";

    //     public JObject ToJson()
    // {
    //     var json = new JObject();

    //     json["type"] = GetTaskType().ToString();
    //     json["scene"] = _resource.gameObject.scene.name;
    //     Vector3 startPos = _toPath.Path[0];
    //     json["startPos"] = new JArray { startPos.x, startPos.z };
    //     Vector3 toPos = _toPath.Path[^1];
    //     json["toPos"] = new JArray { toPos.x, toPos.z };
    //     json["resourceUid"] = _resource.UID;
    //     json["miningFinishTime"] = _miningFinishTime.ToUnixTimestamp();
    //     json["scene"] = _resource.gameObject.scene.name;
    //     if (_fromPath != null && _fromPath.Path.Count > 0)
    //     {
    //         var exitPos = _fromPath.Path[^1];
    //         json["exitPos"] = new JArray { exitPos.x, exitPos.z };
    //     }

    //     return json;
    // }
    public override void LoadData(JObject data)
    {
        if (data == null) return;

        foreach (var prop in data.Properties())
        {
            if (Enum.TryParse<TaskType>(prop.Name, out TaskType taskType))
            {
                switch (taskType)
                {
                    case TaskType.Resource:
                        //LoadResourceTask(prop.Value as JObject);
                        break;

                    default:
                        FileLogger.LogError($"Unknown task type {taskType} in saved data", gameObject);
                        break;
                }
            }
        }

        var tasksArray = data["tasks"] as JArray;
        if (tasksArray == null) return;

        foreach (var taskToken in tasksArray)
        {
            var taskData = taskToken as JObject;
            if (taskData == null) continue;

            var taskType = taskData["type"]?.Value<string>();
            if (string.IsNullOrEmpty(taskType)) continue;

            // switch (taskType)
            // {
            //     case "ResourceTask":
            //         LoadResourceTask(taskData);
            //         break;
            //     case "BuildTask":
            //         LoadBuildTask(taskData);
            //         break;
            //     case "TrainTask":
            //         LoadTrainTask(taskData);
            //         break;
            //     case "ManualAttackTask":
            //         LoadManualAttackTask(taskData);
            //         break;
            //     case "TaskQueue":
            //         LoadTaskQueue(taskData);
            //         break;
            //     case "SquadWalkTask":
            //         LoadSquadWalkTask(taskData);
            //         break;
            //     case "SquadReturnTask":
            //         LoadSquadReturnTask(taskData);
            //         break;
            // }
        }
    }

    #endregion MonoLoadingDataObject

    #region ISendDeltaDataObject
    public void SendDeltaData(JObject delta)
    {
        if (delta == null) return;

        _dataManager.SendData(this, delta);

        string sceneName = delta["scene"]?.Value<string>();

        JObject allData = _dataManager.LoadData(this);
        if (allData != null)
        {
            if (allData[sceneName] == null)
                allData[sceneName] = new JObject();

            JObject sceneData = allData[sceneName] as JObject;
            string taskUid = delta["taskUid"]?.Value<string>();
            if (string.IsNullOrEmpty(taskUid))
                
                return;
            sceneData[taskUid] = delta;
        }
        else
        {
            
        }
    }
    #endregion ISendDeltaDataObject
}
