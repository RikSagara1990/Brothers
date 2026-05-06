using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class BuildTask : ITask
{
    public string UID => GetTaskType().ToString() + "_" + _buildingController.UID;
    public bool IsLoadingData() => _isInitialized;
    private PathTrack _toPath;
    private ITaskRunner _runner;
    private BuildingController _buildingController;
    private DateTime _finishTime;
    private int _level;
    private JObject _jobject;
    private bool _isInitialized = false;

    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private TaskManager _taskManager;
    private PlayerData _playerData;

    [Inject]
    public void Construct(
      UIManager uiManager, TaskManager taskManager, WorldObjectRegistrationManager worldObjectRegistrationManager, PlayerData playerData)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _playerData = playerData;
    }

    public void Initialize(List<Vector3> path, ITaskRunner worker, BuildingController buildingController, int level)
    {
        _runner = worker;
        _level = level;
        _buildingController = buildingController;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed);
        _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(buildingController.GetUpdateTime());
        _playerData.RemoveResource(buildingController.GetPurchaseCost());
        _buildingController.SetTask(this);

        SendData();
        _isInitialized = true;
    }

    public string GetLogInfo()
    {
        return $"Build Building: {_buildingController.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public void StartTask()
    {
        if (!_isInitialized)
            LoadData(_jobject);

        _runner.SetTask(this);
    }

    public void UnloadingData()
    {
        _buildingController = null;
        _isInitialized = false;
    }

    public bool IsStartTask()
    {
        return _runner.IsHaveTask(this);
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _finishTime - _toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime && _buildingController.GetCurrentLevel == _level;
    }

    public DateTime GetFinishTime()
    {
        return _finishTime;
    }

    private bool IsFinishedBuild()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return _toPath.IsFinished() && !IsFinished();
    }

    public void UpdateTask()
    {
        if (!IsStartTask())
            StartTask();

        if (IsFinished() || !_isInitialized)
            return;

        if (!_toPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedBuild())
        {
            if (!_runner.IsLookToVector(_buildingController.transform.position))
                _runner.LookTo(_buildingController.transform.position);
            _runner.SetAction(ActionType.Building);
            _buildingController.StartUpdate();
            return;
        }
        else if (_runner.IsHaveTask())
        {
            _buildingController.SetLevel(_level);
            _buildingController.RemoveTask(this);
            _runner.SetAction(ActionType.None);
            _runner.RemoveTask(this);
        }
    }
    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _finishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public TaskType GetTaskType() => TaskType.BuildTask;

    public Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Building);
    }
    #region ISendDataObject
    public void SendData()
    {
        if (_jobject != null)
            return;

        _jobject = ToJson();
        _taskManager.SendData(this, _jobject);
    }
    #endregion ISendDataObject

    #region IFromJson
    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["runner"] = _runner.GetUID();
        json["type"] = GetTaskType().ToString();
        json["buildingUid"] = _buildingController.UID;
        json["scene"] = _buildingController.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
    #endregion IFromJson

    #region ILoadingDataObject
    public void LoadData(JObject data)
    {
        if (_runner == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _runner = _worldObjectRegistrationManager.GetObject<PlayerCharacterController>(runnerUid);
        }
        if (_buildingController == null)
        {
            string buildingUid = data["buildingUid"].Value<string>();
            _buildingController = _worldObjectRegistrationManager.GetObject<BuildingController>(buildingUid);
            _buildingController.SetTask(this);
        }
        if (_level == 0)
        {
            _level = _buildingController.GetCurrentLevel + 1;
        }
        if (_toPath == null)
        {
            JObject pathData = data["path"] as JObject;
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(pathData);
        }
        if (_finishTime == null)
        {
            _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(_buildingController.GetUpdateTime());
        }

        _isInitialized = true;
    }
    #endregion ILoadingDataObject
}
