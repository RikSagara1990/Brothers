using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;
public class TrainTask : Task<(MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count)>
{
    public override string UID => GetTaskType.ToString() + "_" + _militaryYard.UID;
    public override TaskType GetTaskType => TaskType.TrainTask;
    private MilitaryYardComponent _militaryYard;
    private WarriorModel _warriorModel;
    private int _count;
    private TimeStamp _tampStamp;
    private PlayerData _playerData;
    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(
      UIManager uiManager,
      WorldObjectRegistrationManager worldObjectRegistrationManager,
      PlayerData playerData)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _playerData = playerData;
    }

    public override void Initialize((MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count) parameter)
    {
        _militaryYard = parameter.militaryYard;
        _warriorModel = parameter.warriorModel;
        _count = parameter.count;
        _tampStamp = new TimeStamp();
        _tampStamp.StartTime = DateTime.UtcNow;
        int durationBySeconds = parameter.warriorModel.GetCost[ResourcesEnum.seconds] * parameter.count;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(durationBySeconds);
        _militaryYard.GetBuildingController.SetTask(this);

        base.Initialize(parameter);
    }
    public override string GetLogInfo()
    {
        return $"Train warriors: {_warriorModel.UID}, Count : {_count}, Runner: {_militaryYard.UID}, InBuilding: {_militaryYard.UID}, TimeInfo : {_tampStamp.GetLogInfo()}. ";
    }

    public override void StartTask()
    {
        base.StartTask();

        _militaryYard.SetTask(this);
    }

    public override void UnloadingData()
    {

        _militaryYard = null;
        base.UnloadingData();
    }

    public override bool IsStartTask()
    {
        return _militaryYard.IsHaveTask(this);
    }

    public override float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _tampStamp.Duration;
        TimeSpan elapsedTime = currentTime - _tampStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _tampStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _tampStamp.FinishTime && !_militaryYard.IsHaveTask(this);
    }

    public override DateTime GetFinishTime()
    {
        return _tampStamp.FinishTime;
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished())
            return;

        if (DateTime.UtcNow < _tampStamp.FinishTime)
            return;

        _militaryYard.RemoveTask(this);
        _playerData.AddWarriors(_warriorModel, _count, _militaryYard);
    }

    public override Sprite GetIcon()
    {
        return _uiManager.GetProfessionSprite(Profession.Instructor);
    }

    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType.ToString();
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

    public override void LoadData(JObject data)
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

        base.LoadData(data);
    }
}
