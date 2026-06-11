using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class SquadWalkTask<TSquad> : Task<(List<Vector3> path, TSquad squadController, DateTime? startTime)>
    where TSquad : SquadController
{
    public override string UID => $"{GetTaskType}_{_toPath.Path[^1].x}:{_toPath.Path[^1].z}";
    public override TaskType GetTaskType => TaskType.SquadWalkTask;
    protected TSquad _squadController;
    protected PathTrack _toPath;
    protected UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    protected MainControllerPool _mainControllerPool;


    [Inject]
    public void Construct(
        UIManager uiManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager,
        MainControllerPool mainControllerPool)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _mainControllerPool = mainControllerPool;
    }

    public override void Initialize((List<Vector3> path, TSquad squadController, DateTime? startTime) parameter, bool inTaskQueue)
    {
        _squadController = parameter.squadController;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(parameter.path, GameSettings.CharacterSpeed, parameter.startTime != null ? parameter.startTime : null);
        if (!parameter.squadController.IsActive)
            parameter.squadController.ShowView();

        base.Initialize(parameter, inTaskQueue);
    }

    public override string GetLogInfo()
    {
        return $"SquadWalk: {_squadController.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public override void StartTask()
    {
        base.StartTask();

        _squadController.SetTask(this);
        _mainControllerPool.SetPathLine(_toPath.Path);
    }

    public override bool IsStartTask()
    {
        return _squadController.IsHaveTask(this);
    }

    public override float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _toPath.TimeStamp.Duration;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _toPath.TimeStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override bool IsFinished()
    {
        if (!_toPath.IsFinished() || !IsFinishedPath())
            return false;

        return !_squadController.IsHaveTask();
    }

    public bool IsFinishedPath()
    {
        float distance = Vector3.Distance(_squadController.GetPosition(), _toPath.Path[^1]);
        if (distance > 0.01f)
            return false;
        return _toPath.IsFinished();
    }

    public override DateTime GetFinishTime()
    {
        return _toPath.TimeStamp.FinishTime;
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (!_isInitialized)
            return;

        if (!IsFinishedPath())
        {
            _squadController.SetPositionWithRotation(_toPath.GetCurrentPosition());
        }
        else
        {
            if (_squadController.IsHaveTask())
            {
                _squadController.RemoveTask(this);
                _mainControllerPool.DisablePathLine(_toPath.Path);
            }
        }
    }

    public override Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Move);
    }

    public override void UnloadingData()
    {
        if (!_squadController.IsPlayerSquad)
            _squadController = null;

        base.UnloadingData();
    }

    public override void LoadData(JObject data)
    {
        if (_squadController == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _squadController = _worldObjectRegistrationManager.GetObject<TSquad>(runnerUid);
        }
        if (_toPath == null)
        {
            JObject pathData = data["path"] as JObject;
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(pathData);
        }

        base.LoadData(data);
    }

    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = base.ToJson();

        // json["type"] = GetTaskType.ToString();
        json["runner"] = _squadController.GetUID();
        // json["scene"] = _squadController.gameObject.scene.name;
        json["path"] = _toPath.ToJson();

        return json;
    }
}
