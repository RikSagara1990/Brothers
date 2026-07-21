using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class BuildTask : Task<(BuildingController buildingController, int level)>
{
    public override string UID => GetTaskType.ToString() + "_" + _buildingController.UID;
    public override TaskType GetTaskType => TaskType.BuildTask;
    private BuildingController _buildingController;
    private DateTime _finishTime;
    private int _level;

    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private PlayerData _playerData;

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

    public override void Initialize((BuildingController buildingController, int level) parameter, bool inTaskQueue = false)
    {
        _level = parameter.level;
        _buildingController = parameter.buildingController;
        _finishTime = DateTime.UtcNow.AddSeconds(_buildingController.GetUpdateTime());
        _playerData.RemoveResource(_buildingController.GetPurchaseCost());
        _buildingController.SetTask(this);

        base.Initialize(parameter, inTaskQueue);
    }

    public override string GetLogInfo()
    {
        return $"Build Building: {_buildingController.UID}. ";
    }

    public override void UnloadingData()
    {
        _buildingController = null;
        base.UnloadingData();
    }

    public override bool IsStartTask()
    {
        return true;
    }

    public override float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = TimeSpan.FromSeconds(_buildingController.GetUpdateTime());
        TimeSpan elapsedTime = currentTime - _finishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime && _buildingController.GetCurrentLevel == _level;
    }

    public override DateTime GetFinishTime()
    {
        return _finishTime;
    }

    private bool IsFinishedBuild()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime;
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished() || !_isInitialized)
            return;

        if (!IsFinishedBuild())
        {
            _buildingController.StartUpdate();
            return;
        }
        else
        {
            _buildingController.SetLevel(_level);
            _buildingController.RemoveTask(this);
        }
    }
    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _finishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Building);
    }

    #region IFromJson
    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = base.ToJson();

        json["buildingUid"] = _buildingController.UID;
        json["level"] = _level;

        return json;
    }
    #endregion IFromJson

    #region ILoadingDataObject
    public override void LoadData(JObject data)
    {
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
        if (_finishTime == default)
        {
            _finishTime = data["finishTime"].Value<long>().FromUnixTimestamp();
        }

        base.LoadData(data);
    }
    #endregion ILoadingDataObject
}
