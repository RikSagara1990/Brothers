using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;

public class TaskQueue : ITask
{
    private List<ITask> _queue;
    private int _currentIndex = -1;
    public TaskQueue(List<ITask> queue)
    {
        _queue = queue;
    }

    public Sprite GetIcon()
    {
        return _queue[_currentIndex].GetIcon();
    }

    public string GetLogInfo()
    {
        string logInfo = "TaskQueue: ";
        foreach (ITask task in _queue)
            logInfo += task.GetLogInfo();

        return logInfo;
    }
    public TaskType GetTaskType() => TaskType.QueueTask;

    public void InitializeData()
    {
        if (_currentIndex != -1)
            return;

        _currentIndex = 0;
        _queue[_currentIndex].InitializeData(); ;
    }

    public bool IsStartTask()
    {
        return _queue[0].IsStartTask();
    }

    public float GetProgress()
    {
        return _queue[_currentIndex].GetProgress() / (_currentIndex / _queue.Count - 1);
    }

    public double GetRemainingTimeInSecond()
    {
        return _queue[_currentIndex].GetRemainingTimeInSecond();
    }

    public bool IsFinished()
    {
        return _queue[_queue.Count - 1].IsFinished();
    }

    public DateTime GetFinishTime()
    {
        return _queue[_queue.Count - 1].GetFinishTime();
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return _queue[_currentIndex].IsNeedToUpdateTimerPanel();
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            InitializeData();

        _queue[_currentIndex].UpdateTask();

        if (_queue[_currentIndex].IsFinished())
        {
            if (_currentIndex == _queue.Count - 1)
                return;

            _currentIndex++;
            _queue[_currentIndex].InitializeData();
            FileLogger.Log($"next task in queue {_queue[_currentIndex].GetLogInfo()}");
        }
    }
}