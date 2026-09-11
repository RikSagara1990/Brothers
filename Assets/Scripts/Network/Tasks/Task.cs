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
    private bool _isInTaskQueue;

    protected TaskManager _taskManager;
    protected PlayerData _playerData;
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(
    TaskManager taskManager, LoadSceneManager loadSceneManager)
    {
        _taskManager = taskManager;
        _loadSceneManager = loadSceneManager;
    }

    public virtual void Initialize(TParameter parameter, bool inTaskQueue = false)
    {
        _isInTaskQueue = inTaskQueue;
        if(!_isInTaskQueue)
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
        if (_jobject != null || _isInTaskQueue)
            return;

        _jobject = ToJson();
        _taskManager.SendData(this, _jobject);
    }

    public SendDataKey GetDataKey() => SendDataKey.task;
    #endregion ISendDataObject

    #region IToJson
    public virtual JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();
        json["type"] = GetTaskType.ToString();
        json["scene"] = _loadSceneManager.CurrentSceneName;
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();
        return json;
    }
    #endregion IToJson
}
