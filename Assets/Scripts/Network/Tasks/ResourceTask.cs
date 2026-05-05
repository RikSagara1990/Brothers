using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class ResourceTask : ITask
{
    public string UID => GetTaskType().ToString() + "_" + _resource.UID;
    public bool IsInitialized => _isInitialized;
    private PathTrack _toPath, _fromPath;
    private DateTime _miningFinishTime;
    private ITaskRunner _runner;
    private ResourceObject _resource;
    private JObject _jobject;
    private bool _isInitialized = false;

    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private TaskManager _taskManager;

    [Inject]
    public void Construct(
        UIManager uiManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager,
        TaskManager taskManager)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _taskManager = taskManager;
    }

    public void Initialize(List<Vector3> path, ITaskRunner worker, ResourceObject resource, List<Vector3> pathFrom = null)
    {
        _runner = worker;
        _resource = resource;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed);
        _miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(resource.MiningTime);
        if (pathFrom == null)
            _fromPath = null;
        else
        {
            _fromPath = _taskManager.CreatePathTrack();
            _fromPath.Initialize(pathFrom, GameSettings.CharacterSpeed, _miningFinishTime);
        }

        SendData();
        _isInitialized = true;
    }

    public void SetData(JObject data)
    {
        _jobject = data;
    }

    public void InitializeData()
    {
        if (!_isInitialized)
            LoadData(_jobject);

        _runner.SetTask(this);
    }

    public bool IsStartTask()
    {
        if (_runner == null)
            return false;

        return _runner.IsHaveTask(this);
    }

    public string GetLogInfo()
    {
        if (_fromPath != null)
            return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}, FromPath: {_fromPath.GetLogInfo()}. ";
        else
            return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime;
        if (_fromPath != null)
            totalTime = _fromPath.TimeStamp.StartTime - _toPath.TimeStamp.FinishTime;
        else
            totalTime = _miningFinishTime - _toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public DateTime GetFinishTime()
    {
        return _fromPath != null ? _fromPath.TimeStamp.FinishTime : _miningFinishTime;
    }

    private bool IsFinishedMining()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _miningFinishTime;
    }

    private bool IsMining()
    {
        return _toPath.IsFinished() && !IsFinishedMining();
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return _resource.IsExtracted() && !_runner.IsHaveTask() && (_fromPath == null || currentTime >= _fromPath.TimeStamp.FinishTime);
    }

    private ActionType GetActionType()
    {
        if (IsMining())
            return _resource.GetActionType();
        return ActionType.None;
    }

    public void UpdateTask()
    {
        if (!IsStartTask())
            InitializeData();

        if (IsFinished())
            return;

        if (!_toPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedMining())
        {
            if (_runner.GetPosition() != _toPath.Path[^1])
            {
                _runner.SetPositionWithRotation(_toPath.Path[^1]);
                _runner.LookTo(_resource.transform.position);
            }

            _runner.SetAction(GetActionType());
            return;
        }
        else if (!_resource.IsExtracted())
        {
            //_runner.SetAction(GetActionType());
            _resource.Extract();
        }
        else if (_fromPath != null && !_fromPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_fromPath.GetCurrentPosition());
            return;
        }
        else if (_runner.IsHaveTask())
        {
            _runner.RemoveTask(this);
        }
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _miningFinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return IsMining();
    }

    public TaskType GetTaskType() => TaskType.ResourceTask;

    public Sprite GetIcon()
    {
        if (!IsFinishedMining())
            return _uiManager.GetResourceSprite(_resource.Type);
        else
            return _uiManager.SquadReturnIcon;
    }

    public void DeinitializationData()
    {
        _resource = null;
        _isInitialized = false;
    }

    #region ILoadingDataObject
    public void LoadData(JObject data)
    {
        if (_runner == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _runner = _worldObjectRegistrationManager.GetObject<PlayerCharacterController>(runnerUid);
        }
        if (_resource == null)
        {
            string resourceUid = data["resourceUid"].Value<string>();
            _resource = _worldObjectRegistrationManager.GetObject<ResourceObject>(resourceUid);
            _resource.SetTask(this);
        }
        if (_toPath == null)
        {
            JObject pathData = data["path"] as JObject;
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(pathData);
        }
        if (_miningFinishTime == default)
        {
            _miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(_resource.MiningTime);
        }

        if (_fromPath == null && data.TryGetValue("exitPos", out var exitPosToken))
        {
            Vector3 exitPos = new Vector3(exitPosToken[0].Value<float>(), 0, exitPosToken[1].Value<float>());
            _fromPath = _taskManager.CreatePathTrack();
            _fromPath.Initialize(_toPath.Path[^1], exitPos, GameSettings.CharacterSpeed, _miningFinishTime);
        }
        _isInitialized = true;
    }
    #endregion ILoadingDataObject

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

        json["type"] = GetTaskType().ToString();
        json["runner"] = _runner.GetUID();
        json["scene"] = _resource.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        json["resourceUid"] = _resource.UID;
        json["scene"] = _resource.gameObject.scene.name;
        if (_fromPath != null && _fromPath.Path.Count > 0)
        {
            var exitPos = _fromPath.Path[^1];
            json["exitPos"] = new JArray { exitPos.x, exitPos.z };
        }
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
    #endregion IFromJson
}