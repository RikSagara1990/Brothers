using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class TaskManager : MonoLoadingDataObject
{
    private Dictionary<string, List<ITask>> _sceneTasks = new();
    private PlayerData _playerData;
    private ServiceRegistry _serviceRegistry;
    private ManagerTerrainGrid _managerTerrainGrid;
    private LoadSceneManager _loadSceneManager;
    private UIManager _uiManager;
    private GameSettings _gameSettings;
    private DiContainer _container;
    private bool _isInitializedTasks = false;


    [Inject]
    public void Construct(
    PlayerData playerData,
    ManagerTerrainGrid managerTerrainGrid,
    LoadSceneManager loadSceneManager,
    UIManager uiManager,
    GameSettings gameSettings,
    ServiceRegistry serviceRegistry,
    DiContainer container)
    {
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _loadSceneManager = loadSceneManager;
        _uiManager = uiManager;
        _gameSettings = gameSettings;
        _serviceRegistry = serviceRegistry;
        _container = container;
        _loadSceneManager.StartedUnloadScene += DeinitializationTask;
        _loadSceneManager.OnLoadingComplete += InitializationTask;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        _loadSceneManager.StartedUnloadScene -= DeinitializationTask;
        _loadSceneManager.OnLoadingComplete -= InitializationTask;
    }

    public ManualAttackTask CreateManualAttackTask(PlayerSquadController playerSquadController, SquadController enemySquad, bool attack, List<Vector3> path)
    {
        ManualAttackTask task = _container.Instantiate<ManualAttackTask>();
        task.Initialize(path, playerSquadController, enemySquad, attack);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public TaskQueue CreateTaskQueue(PlayerSquadController attackingSquad, SquadController defendingSquad, List<Vector3> path)
    {
        List<ITask> taskList = new();
        SquadWalkTask squadWalkTask = _container.Instantiate<SquadWalkTask>();
        squadWalkTask.Initialize(path, attackingSquad);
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
        SquadReturnTask squadReturnTask = _container.Instantiate<SquadReturnTask>();
        squadReturnTask.Initialize(returnPath, attackingSquad, settlementController.characterBridgehead, attackTask.GetFinishTime());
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
        SquadReturnTask task = _container.Instantiate<SquadReturnTask>();
        task.Initialize(path, squadController, settlementController.characterBridgehead);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public SquadWalkTask CreateSquadWalkTask(List<Vector3> path, SquadController squadController)
    {
        SquadWalkTask task = _container.Instantiate<SquadWalkTask>();
        task.Initialize(path, squadController);
        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
        AddTask(task);
        return task;
    }

    public PathTrack CreatePathTrack()
    {
        return _container.Instantiate<PathTrack>();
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
            task = _container.Instantiate<ResourceTask>();
            task.Initialize(path, workerController, resource);
        }
        else
        {
            Vector3 resourceBuildingExit = settlementController.GetResourcesBuildingExit;
            List<Vector3> fromPath = _managerTerrainGrid.GetPathOnVectors(toPos, resourceBuildingExit, true);
            task = _container.Instantiate<ResourceTask>();
            task.Initialize(path, workerController, resource, fromPath);
        }

        FileLogger.Log($"Create task : {task.GetLogInfo()}", gameObject);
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
        BuildTask task = _container.Instantiate<BuildTask>();
        task.Initialize(path, workerController, buildingController, level);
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

    public void AddTask(ITask task, string sceneName = null)
    {
        if (string.IsNullOrEmpty(sceneName))
            sceneName = _loadSceneManager.CurrentSceneName;

        if (_sceneTasks.ContainsKey(sceneName))
            _sceneTasks[sceneName].Add(task);
        else
        {
            _sceneTasks.Add(sceneName, new List<ITask>() { task });
        }
    }

    private void Update()
    {
        if (!_isInitializedTasks)
            return;

        if (_sceneTasks == null || _sceneTasks.Count == 0 || string.IsNullOrEmpty(_loadSceneManager.CurrentSceneName) || !_sceneTasks.ContainsKey(_loadSceneManager.CurrentSceneName))
            return;

        foreach (ITask task in _sceneTasks[_loadSceneManager.CurrentSceneName])
        {
            task.UpdateTask();
            if (task.IsFinished())
            {
                FileLogger.Log($"Finish task : {task.GetLogInfo()}", gameObject);
                _sceneTasks[_loadSceneManager.CurrentSceneName].Remove(task);
                if (_sceneTasks[_loadSceneManager.CurrentSceneName].Count == 0)
                    _sceneTasks.Remove(_loadSceneManager.CurrentSceneName);
                break;
            }
        }
    }

    private void DeinitializationTask(string sceneName)
    {
        if (!_sceneTasks.ContainsKey(sceneName))
            return;

        foreach (ITask task in _sceneTasks[sceneName])
            task.DeinitializationData();

        _isInitializedTasks = false;
    }

    private void InitializationTask(string sceneName)
    {
        if (!_sceneTasks.ContainsKey(sceneName))
            return;

        foreach (ITask task in _sceneTasks[sceneName])
            task.InitializeData();

        _isInitializedTasks = true;
    }

    public void SendData(ITask task , JObject taskData)
    {
        if (task == null || taskData == null)
            return;

        JObject data = new JObject
        {
            [UID] = taskData
        };

        _dataManager.SendData(this, data);
    }

    #region MonoLoadingDataObject
    public override string UID => GameSettings.TasksUid;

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

        foreach (var taskToken in data)
        {
            JObject taskData = taskToken.Value as JObject;
            if (taskData == null) continue;

            string taskTypeStr = taskData["type"]?.Value<string>();
            if (string.IsNullOrEmpty(taskTypeStr))
            {
                FileLogger.LogError($"Can't get type task from taskTypeStr {taskData}");
                continue;
            }

            if (!Enum.TryParse(taskTypeStr, out TaskType taskType))
            {
                FileLogger.LogError($"Invalid task type: {taskTypeStr}");
                continue;
            }

            ITask task = null;
            switch (taskType)
            {
                case TaskType.ResourceTask:
                    ResourceTask resourceTask = _container.Instantiate<ResourceTask>();
                    resourceTask.SetData(taskData);
                    task = resourceTask;
                    string sceneName = taskData["scene"]?.Value<string>();
                    AddTask(task, sceneName);
                    break;
                default:
                    FileLogger.LogWarning($"Unhandled task type: {taskType}");
                    continue;
            }
        }
    }

    #endregion MonoLoadingDataObject
}
