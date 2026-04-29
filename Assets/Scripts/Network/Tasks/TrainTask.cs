using System;
using UnityEngine;
public class TrainTask : ITask
{
    private MilitaryYardComponent _militaryYard;
    private WarriorModel _warriorModel;
    private int _count;
    private TimeStamp _tampStamp;
    private PlayerData _playerData;
    private UIManager _uiManager;
    public TrainTask(PlayerData playerData, MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count, UIManager uiManager)
    {
        _militaryYard = militaryYard;
        _warriorModel = warriorModel;
        _playerData = playerData;
        _count = count;
        _tampStamp = new TimeStamp();
        _tampStamp.StartTime = DateTime.UtcNow;
        int durationBySeconds = warriorModel.GetCost[ResourcesEnum.seconds] * count;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(durationBySeconds);
        _uiManager = uiManager;
    }
    public string GetLogInfo()
    {
        return $"Train warriors: {_warriorModel.UID}, Count : {_count}, Runner: {_militaryYard.UID}, InBuilding: {_militaryYard.UID}, TimeInfo : {_tampStamp.GetLogInfo()}. ";
    }

    public TaskType GetTaskType() => TaskType.TrainTask;

    public void StartTask()
    {
        _militaryYard.SetTask(this);
    }

    public bool IsStartTask()
    {
        return _militaryYard.IsHaveTask(this);
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _tampStamp.Duration;
        TimeSpan elapsedTime = currentTime - _tampStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _tampStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _tampStamp.FinishTime && !_militaryYard.IsHaveTask(this);
    }

    public DateTime GetFinishTime()
    {
        return _tampStamp.FinishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        if (DateTime.UtcNow < _tampStamp.FinishTime)
            return;

        _militaryYard.RemoveTask(this);
        _playerData.AddWarriors(_warriorModel, _count, _militaryYard);
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetProfessionSprite(Profession.Instructor);
    }
}
