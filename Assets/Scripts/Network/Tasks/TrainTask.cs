using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;
public class TrainTask : ITask
{
    public string UID => GetTaskType().ToString() + "_" + _militaryYard.UID;
    public bool IsInitialized => _isInitialized;
    private MilitaryYardComponent _militaryYard;
    private WarriorModel _warriorModel;
    private int _count;
    private TimeStamp _tampStamp;
    private JObject _jobject;
    private bool _isInitialized = false;
    private PlayerData _playerData;
    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private TaskManager _taskManager;

    [Inject]
    public void Construct(
      UIManager uiManager, TaskManager taskManager, WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
    }

    public void Initialize(PlayerData playerData, MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count, UIManager uiManager)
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

    public void InitializeData()
    {
        if (!_isInitialized)
            LoadData(_jobject);

        _militaryYard.SetTask(this);
    }

    public void DeinitializationData()
    {
        _militaryYard = null;
        _isInitialized = false;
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
            InitializeData();

        if (DateTime.UtcNow < _tampStamp.FinishTime)
            return;

        _militaryYard.RemoveTask(this);
        _playerData.AddWarriors(_warriorModel, _count, _militaryYard);
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetProfessionSprite(Profession.Instructor);
    }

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

    //     public void Initialize(PlayerData playerData, MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count, UIManager uiManager)
    // {
    //     _militaryYard = militaryYard;
    //     _warriorModel = warriorModel;
    //     _playerData = playerData;
    //     _count = count;
    //     _tampStamp = new TimeStamp();
    //     _tampStamp.StartTime = DateTime.UtcNow;
    //     int durationBySeconds = warriorModel.GetCost[ResourcesEnum.seconds] * count;
    //     _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(durationBySeconds);
    //     _uiManager = uiManager;
    // }
    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["runner"] = _runner.GetUID();
        json["type"] = GetTaskType().ToString();
        json["buildingUid"] = _buildingController.UID;
        json["scene"] = _buildingController.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
    #endregion IFromJson

    #region ILoadingDataObject
    public void LoadData(JObject data)
    {
        if (_runner == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _runner = _worldObjectRegistrationManager.GetObject<PlayerCharacterController>(runnerUid);
        }
        if (_buildingController == null)
        {
            string buildingUid = data["buildingUid"].Value<string>();
            _buildingController = _worldObjectRegistrationManager.GetObject<BuildingController>(buildingUid);
            _buildingController.SetTask(this);
        }
        if (_level == 0)
        {
            _level = _buildingController.GetCurrentLevel + 1;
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
}
