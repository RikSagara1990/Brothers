using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class TaskQueue : Task<List<ITask>>
{
    public override string UID => GetUID();
    public override TaskType GetTaskType => TaskType.QueueTask;
    private List<ITask> _queue;
    private int _currentIndex = -1;

    public override void Initialize(List<ITask> queue, bool inTaskQueue = false)
    {
        _queue = queue;

        base.Initialize(queue, inTaskQueue);
    }

    private string GetUID()
    {
        string uidTask = GetTaskType.ToString() + "_";
        foreach (ITask task in _queue)
            uidTask += task.UID + "_";
        return uidTask;
    }

    public override Sprite GetIcon()
    {
        return _queue[_currentIndex].GetIcon();
    }

    public override string GetLogInfo()
    {
        string logInfo = "TaskQueue: ";
        foreach (ITask task in _queue)
            logInfo += task.GetLogInfo();

        return logInfo;
    }

    public override void StartTask()
    {
        base.StartTask();

        if (_currentIndex != -1)
            return;

        _currentIndex = 0;
        _queue[_currentIndex].StartTask(); ;
    }

    public override bool IsStartTask()
    {
        return _queue[0].IsStartTask();
    }

    public override float GetProgress()
    {
        return _queue[_currentIndex].GetProgress() / (_currentIndex / _queue.Count - 1);
    }

    public override double GetRemainingTimeInSecond()
    {
        return _queue[_currentIndex].GetRemainingTimeInSecond();
    }

    public override bool IsFinished()
    {
        return _queue[_queue.Count - 1].IsFinished();
    }

    public override DateTime GetFinishTime()
    {
        return _queue[_queue.Count - 1].GetFinishTime();
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return _queue[_currentIndex].IsNeedToUpdateTimerPanel();
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished())
            return;

        _queue[_currentIndex].UpdateTask();

        if (_queue[_currentIndex].IsFinished())
        {
            if (_currentIndex == _queue.Count - 1)
                return;

            _currentIndex++;
            _queue[_currentIndex].StartTask();
            FileLogger.Log($"next task in queue {_queue[_currentIndex].GetLogInfo()}");
        }
    }

    public override void UnloadingData()
    {
        foreach (ITask task in _queue)
            task.UnloadingData();

        base.UnloadingData();
    }
    public override void LoadData(JObject data)
    {
        _queue ??= new List<ITask>();

        JArray _queueData = data["queue"] as JArray;
        for (int i = 0; i < _queueData.Count; i++)
        {
            JObject taskData = _queueData[i] as JObject;
            if (_queue.Count > i)
            {
                if (_queue[i].IsLoadingData())
                    _queue[i].LoadData(taskData);
            }
            else
            {
                TaskType taskType = Enum.Parse<TaskType>(taskData["type"].Value<string>());
                ITask task = _taskManager.CreateTask(taskType);
                task.SetData(taskData);
                task.LoadData(taskData);
                _queue.Add(task);
            }
        }

        base.LoadData(data);
    }

    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = base.ToJson();
        JArray jArray = new JArray();
        for (int i = 0; i < _queue.Count; i++)
            jArray.Add(_queue[i].ToJson());

        json["queue"] = jArray;
        return json;
    }
}