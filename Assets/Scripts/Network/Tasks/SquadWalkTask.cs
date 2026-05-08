using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Unity.VisualScripting;
using UnityEngine;
using Zenject;

public class SquadWalkTask : ITask
{
    public string UID => $"{GetTaskType()}_{_toPath.Path[^1].x}:{_toPath.Path[^1].z}";
    public bool IsLoadingData() => _isInitialized;
    protected SquadController _squadController;
    protected PathTrack _toPath;
    private JObject _jobject;
    private bool _isInitialized = false;

    protected UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private TaskManager _taskManager;


    [Inject]
    public void Construct(
        UIManager uiManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager,
        TaskManager taskManager)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _taskManager = taskManager;
    }

    public void Initialize(List<Vector3> path, SquadController squadController, DateTime? startTime = null)
    {
        _squadController = squadController;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed, startTime != null ? startTime : null);
        if (!squadController.IsActive)
            squadController.ShowView();

        SendData();
        _isInitialized = true;
    }

    public void SetData(JObject data)
    {
        _jobject = data;
    }

    public virtual string GetLogInfo()
    {
        return $"SquadWalk: {_squadController.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public virtual TaskType GetTaskType() => TaskType.QueueTask;

    public virtual void StartTask()
    {
        if (!_isInitialized)
            LoadData(_jobject);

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
        if (!IsStartTask())
            StartTask();

        if (IsFinished() || !_isInitialized)
            return;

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

    public void UnloadingData()
    {
        if (!_squadController.IsPlayerSquad)
            _squadController = null;

        _isInitialized = false;
    }

    #region ILoadingDataObject
    public void LoadData(JObject data)
    {
        if (_squadController == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _squadController = _worldObjectRegistrationManager.GetObject<SquadController>(runnerUid);
        }
        if (_toPath == null)
        {
            JObject pathData = data["path"] as JObject;
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(pathData);
        }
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

    #region IFromJson
    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType().ToString();
        json["runner"] = _squadController.GetUID();
        json["scene"] = _squadController.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
    #endregion IFromJson
}
