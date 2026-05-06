using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;
public class TrainTask : ITask
{
    public string UID => GetTaskType().ToString() + "_" + _militaryYard.UID;
    public bool IsLoadingData() => _isInitialized;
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
      UIManager uiManager, TaskManager taskManager, WorldObjectRegistrationManager worldObjectRegistrationManager, PlayerData playerData)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _playerData = playerData;
    }

    public void Initialize(MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count)
    {
        _militaryYard = militaryYard;
        _warriorModel = warriorModel;
        _count = count;
        _tampStamp = new TimeStamp();
        _tampStamp.StartTime = DateTime.UtcNow;
        int durationBySeconds = warriorModel.GetCost[ResourcesEnum.seconds] * count;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(durationBySeconds);
        _militaryYard.GetBuildingController.SetTask(this);

        SendData();
        _isInitialized = true;
    }
    public string GetLogInfo()
    {
        return $"Train warriors: {_warriorModel.UID}, Count : {_count}, Runner: {_militaryYard.UID}, InBuilding: {_militaryYard.UID}, TimeInfo : {_tampStamp.GetLogInfo()}. ";
    }

    public TaskType GetTaskType() => TaskType.TrainTask;

    public void StartTask()
    {
        if (!_isInitialized)
            LoadData(_jobject);

        _militaryYard.SetTask(this);
    }

    public void UnloadingData()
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
        if (!IsStartTask())
            StartTask();
            
        if (IsFinished())
            return;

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
    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType().ToString();
        json["buildingUid"] = _militaryYard.GetBuildingController.UID;
        json["warriorModel"] = _warriorModel.UID;
        json["count"] = _count;
        json["scene"] = _militaryYard.gameObject.scene.name;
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
        if (_militaryYard == null)
        {
            string buildingUid = data["buildingUid"].Value<string>();
            BuildingController buildingController = _worldObjectRegistrationManager.GetObject<BuildingController>(buildingUid);
            buildingController.SetTask(this);
            _militaryYard = (MilitaryYardComponent)buildingController.BuildingComponent;
        }
        if (_warriorModel == null)
        {
            string modelUid = data["warriorModel"].Value<string>();
            _warriorModel = GameModelManager.GetModel<WarriorModel>(modelUid);
        }
        if (_count == 0)
        {
            _count = data["count"].Value<int>();
        }

        if (_tampStamp == null)
        {
            _tampStamp = new TimeStamp();
            long finishTimeUnix = data["finishTime"].Value<long>();
            _tampStamp.FinishTime = finishTimeUnix.FromUnixTimestamp();
            int durationBySeconds = _warriorModel.GetCost[ResourcesEnum.seconds] * _count;
            _tampStamp.StartTime = _tampStamp.FinishTime.AddSeconds(-durationBySeconds);
        }

        _isInitialized = true;
    }
    #endregion ILoadingDataObject
}
