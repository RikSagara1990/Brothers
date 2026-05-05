using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class SquadWalkTask : ITask
{
    protected SquadController _squadController;
    protected PathTrack _toPath;
    private bool _isInitialized = false;

    protected UIManager _uiManager;
    private TaskManager _taskManager;


    [Inject]
    public void Construct(
        UIManager uiManager,
        TaskManager taskManager)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
    }


    public void Initialize(List<Vector3> path, SquadController squadController, DateTime? startTime = null)
    {
        _squadController = squadController;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed, startTime != null ? startTime : null);
        if (!squadController.IsActive)
            squadController.ShowView();

        _isInitialized = true;
    }

    public virtual string GetLogInfo()
    {
        return $"SquadWalk: {_squadController.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public virtual TaskType GetTaskType() => TaskType.QueueTask;

    public virtual void InitializeData()
    {
        _squadController.SetTask(this);
    }

    public virtual bool IsStartTask()
    {
        return _squadController.IsHaveTask(this);
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _toPath.TimeStamp.Duration;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _toPath.TimeStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _toPath.TimeStamp.FinishTime && !_squadController.IsHaveTask();
    }

    public DateTime GetFinishTime()
    {
        return _toPath.TimeStamp.FinishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public virtual void UpdateTask()
    {
        if (IsFinished() || !_isInitialized)
            return;

        if (!IsStartTask())
            InitializeData();

        if (!_toPath.IsFinished())
        {
            _squadController.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (_squadController.IsHaveTask())
        {
            _squadController.RemoveTask(this);
        }
    }

    public virtual Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Move);
    }
}
