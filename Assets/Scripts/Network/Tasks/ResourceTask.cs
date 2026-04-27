using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class ResourceTask : ITask, ILoadingDataObject, IToJson
{
    private PathTrack _toPath, _fromPath;
    private DateTime _miningFinishTime;
    private ITaskRunner _runner;
    private ResourceObject _resource;
    private JObject _jobject;

    [Inject] private UIManager _uiManager;
    [Inject] private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    public ResourceTask(List<Vector3> path, ITaskRunner worker, ResourceObject resource, List<Vector3> pathFrom = null)
    {
        _runner = worker;
        _resource = resource;
        _toPath = new(path, GameSettings.CharacterSpeed);
        _miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(resource.MiningTime);
        if (pathFrom == null)
            _fromPath = null;
        else
            _fromPath = new(pathFrom, GameSettings.CharacterSpeed, _miningFinishTime);

        _jobject = ToJson();
    }

    public ResourceTask(PlayerData playerData, JObject jobject)
    {
        string runnerUid = jobject["runner"].Value<string>();
        _runner = playerData.GetCharacter(runnerUid);
        string resourceUid = jobject["resourceUid"].Value<string>();
        IPanelObject panelObject = _worldObjectRegistrationManager.GetPanelObject(resourceUid);
        _resource =
    }

    public void LoadData(JObject data)
    {
        if (_runner == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _runner = _worldObjectRegistrationManager.GetObject<PlayerCharacterController>(runnerUid);
        }
    }

    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        var json = new JObject();

        json["type"] = GetTaskType().ToString();
        json["runner"] = _runner.GetUID();
        json["scene"] = _resource.gameObject.scene.name;
        Vector3 startPos = _toPath.Path[0];
        json["startPos"] = new JArray { startPos.x, startPos.z };
        Vector3 toPos = _toPath.Path[^1];
        json["toPos"] = new JArray { toPos.x, toPos.z };
        json["resourceUid"] = _resource.UID;
        json["miningFinishTime"] = _miningFinishTime.ToUnixTimestamp();
        json["scene"] = _resource.gameObject.scene.name;
        if (_fromPath != null && _fromPath.Path.Count > 0)
        {
            var exitPos = _fromPath.Path[^1];
            json["exitPos"] = new JArray { exitPos.x, exitPos.z };
        }

        _jobject = json;
        return json;
    }

    public void StartTask()
    {
        _runner.SetTask(this);
    }

    public bool IsStartTask()
    {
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
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        if (!_toPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedMining())
        {
            _runner.SetAction(GetActionType());
            return;
        }
        else if (!_resource.IsExtracted())
        {
            _runner.SetAction(GetActionType());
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

    public TaskType GetTaskType() => TaskType.Resource;

    public Sprite GetIcon()
    {
        if (!IsFinishedMining())
            return _uiManager.GetResourceSprite(_resource.Type);
        else
            return _uiManager.SquadReturnIcon;
    }
}