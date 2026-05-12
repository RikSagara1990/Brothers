using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class ResourceTask : Task<(List<Vector3> path, ITaskRunner worker, ResourceObject resource, List<Vector3> pathFrom)>
{
    public override string UID => GetTaskType.ToString() + "_" + _resource.UID;
    public override TaskType GetTaskType => TaskType.ResourceTask;
    private PathTrack _toPath, _fromPath;
    private DateTime _miningFinishTime;
    private ITaskRunner _runner;
    private ResourceObject _resource;

    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(
        UIManager uiManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
    }

    public override void Initialize((List<Vector3> path, ITaskRunner worker, ResourceObject resource, List<Vector3> pathFrom) parameter)
    {
        _runner = parameter.worker;
        _resource = parameter.resource;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(parameter.path, GameSettings.CharacterSpeed);
        _miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(parameter.resource.MiningTime);
        if (parameter.pathFrom == null)
            _fromPath = null;
        else
        {
            _fromPath = _taskManager.CreatePathTrack();
            _fromPath.Initialize(parameter.pathFrom, GameSettings.CharacterSpeed, _miningFinishTime);
        }

        base.Initialize(parameter);
    }

    public override void StartTask()
    {
        base.StartTask();

        _runner.SetTask(this);
    }

    public override bool IsStartTask()
    {
        if (_runner == null)
            return false;

        return _runner.IsHaveTask(this);
    }

    public override string GetLogInfo()
    {
        if (_fromPath != null)
            return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}, FromPath: {_fromPath.GetLogInfo()}. ";
        else
            return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public override float GetProgress()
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

    public override DateTime GetFinishTime()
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

    public override bool IsFinished()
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

    public override void UpdateTask()
    {
        base.UpdateTask();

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

    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _miningFinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return IsMining();
    }

    public override Sprite GetIcon()
    {
        if (!IsFinishedMining())
            return _uiManager.GetResourceSprite(_resource.Type);
        else
            return _uiManager.SquadReturnIcon;
    }

    public override void UnloadingData()
    {
        _resource = null;
        base.UnloadingData();
    }

    public override void LoadData(JObject data)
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

        base.LoadData(data);
    }

    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType.ToString();
        json["runner"] = _runner.GetUID();
        json["scene"] = _resource.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        json["resourceUid"] = _resource.UID;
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
}