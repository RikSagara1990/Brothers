using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class BuildTask : ITask
{
    private PathTrack _toPath;
    private ITaskRunner _runner;
    private BuildingController _buildingController;
    private DateTime _finishTime;
    private int _level;
    private bool _isInitialized = false;
    private UIManager _uiManager;
    private TaskManager _taskManager;

    [Inject]
    public void Construct(
      UIManager uiManager, TaskManager taskManager)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
    }
    
    public void Initialize(List<Vector3> path, ITaskRunner worker, BuildingController buildingController, int level)
    {
        _runner = worker;
        _level = level;
        _buildingController = buildingController;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed);
        _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(buildingController.GetUpdateTime());
        _buildingController.SetTask(this);

        _isInitialized = true;
    }

    public string GetLogInfo()
    {
        return $"Build Building: {_buildingController.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public void StartTask()
    {
        _runner.SetTask(this);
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
        if (IsFinished() || !_isInitialized)
            return;

        if (!IsStartTask())
            StartTask();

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
}
