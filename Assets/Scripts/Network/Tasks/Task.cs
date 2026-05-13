using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public abstract class Task<TParameter> : ITask, ISendDataObject, IToJson, ILoadingDataObject
{
    public abstract string UID { get; }
    public abstract TaskType GetTaskType { get; }
    public bool IsLoadingData() => _isInitialized;
    protected JObject _jobject;
    protected bool _isInitialized = false;

    protected TaskManager _taskManager;

    [Inject]
    public void Construct(
    TaskManager taskManager)
    {
        _taskManager = taskManager;
    }

    public virtual void Initialize(TParameter parameter)
    {
        SendData();
        _isInitialized = true;
    }

    public abstract bool IsStartTask();
    public abstract float GetProgress();
    public abstract bool IsFinished();
    public abstract bool IsNeedToUpdateTimerPanel();
    public abstract double GetRemainingTimeInSecond();
    public abstract Sprite GetIcon();
    public abstract DateTime GetFinishTime();

    public void SetData(JObject data)
    {
        _jobject = data;
    }
    public abstract string GetLogInfo();

    public virtual void StartTask()
    {
        if (!_isInitialized)
            LoadData(_jobject);
    }

    public virtual void UpdateTask()
    {
        if (!IsStartTask())
            StartTask();
    }

    public virtual void UnloadingData()
    {
        _isInitialized = false;
    }

    #region ILoadingDataObject
    public virtual void LoadData(JObject data)
    {
        if (data == null)
            return;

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

    #region IToJson
    public abstract JObject ToJson();
    #endregion IToJson
}
