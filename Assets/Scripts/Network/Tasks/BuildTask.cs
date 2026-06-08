using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class BuildTask : Task<(List<Vector3> path, ITaskRunner worker, BuildingController buildingController, int level)>
{
    public override string UID => GetTaskType.ToString() + "_" + _buildingController.UID;
    public override TaskType GetTaskType => TaskType.BuildTask;
    private PathTrack _toPath;
    private ITaskRunner _runner;
    private BuildingController _buildingController;
    private DateTime _finishTime;
    private int _level;

    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private PlayerData _playerData;

    [Inject]
    public void Construct(
      UIManager uiManager,
      WorldObjectRegistrationManager worldObjectRegistrationManager,
      PlayerData playerData)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _playerData = playerData;
    }

    public override void Initialize((List<Vector3> path, ITaskRunner worker, BuildingController buildingController, int level) parameter, bool inTaskQueue = false)
    {
        _runner = parameter.worker;
        _level = parameter.level;
        _buildingController = parameter.buildingController;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(parameter.path, GameSettings.CharacterSpeed);
        _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(_buildingController.GetUpdateTime());
        _playerData.RemoveResource(_buildingController.GetPurchaseCost());
        _buildingController.SetTask(this);

        base.Initialize(parameter, inTaskQueue);
    }

    public override string GetLogInfo()
    {
        return $"Build Building: {_buildingController.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public override void StartTask()
    {
        base.StartTask();

        _runner.SetTask(this);
    }

    public override void UnloadingData()
    {
        _buildingController = null;
        base.UnloadingData();
    }

    public override bool IsStartTask()
    {
        return _runner.IsHaveTask(this);
    }

    public override float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _finishTime - _toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime && _buildingController.GetCurrentLevel == _level;
    }

    public override DateTime GetFinishTime()
    {
        return _finishTime;
    }

    private bool IsFinishedBuild()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime;
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return _toPath.IsFinished() && !IsFinished();
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished() || !_isInitialized)
            return;

        if (!_toPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedBuild())
        {
            if (_runner.GetPosition() != _toPath.Path[^1])
                _runner.SetPositionWithRotation(_toPath.Path[^1]);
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
    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _finishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Building);
    }

    #region IFromJson
    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = base.ToJson();

        json["runner"] = _runner.GetUID();
        // json["type"] = GetTaskType.ToString();
        json["buildingUid"] = _buildingController.UID;
        json["level"] = _level;
        // json["scene"] = _buildingController.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        // json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        return json;
    }
    #endregion IFromJson

    #region ILoadingDataObject
    public override void LoadData(JObject data)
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
        if (_finishTime == default)
        {
            _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(_buildingController.GetUpdateTime());
        }

        base.LoadData(data);
    }
    #endregion ILoadingDataObject
}
