using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Extensions = GoldenBoy.Extension.Extensions;

public class ResourceBuildingComponent : BuildingComponent, ICustomInteractPanel, ISendDataObject
{
    private KeyValuePair<ResourcesEnum, int> _baseProduction;
    private int _currentProductCount;
    private DateTime _lastTimeExtractResource;
    private float _delayForUpdateCount;
    private int _panelValue;
    private int _currentValue;
    private int _lostValue;
    private bool _isActivePanel => _panelValue > 0;

    public override void Enable()
    {
        base.Enable();

        _currentValue = 0;
        _lastTimeExtractResource = DateTime.UtcNow;
        GetBaseProduction();
        UpdateCurrentProduction();
    }

    private void GetBaseProduction()
    {
        if (_baseProduction.Value != 0)
            return;

        Extensions.TryStringToEnumCount<ResourcesEnum>(_buildingModel.GetProduction, out ResourcesEnum resourcesType, out int count);
        _baseProduction = new KeyValuePair<ResourcesEnum, int>(resourcesType, count);
        _delayForUpdateCount = GameSettings.BuildingResourceUpdateTIme;
    }

    private void UpdateCurrentProduction()
    {
        _currentProductCount = CalculateProduction(_buildingController.GetCurrentLevel);
        PlayerCharacterController buildingWorker = _buildingController.GetCurrentWorker;
        if (buildingWorker != null)
            _currentProductCount = (int)(_currentProductCount + (buildingWorker.GetProfessionLevel(_buildingModel.GetWorkerProfession) * GameSettings.ProfessionProductMultiply * _currentProductCount));
    }

    private int CalculateProduction(int Level)
    {
        GetBaseProduction();
        return GameSettings.CalculateIncreasedResourceExtraction(_baseProduction.Value, Level);
    }

    public KeyValuePair<ResourcesEnum, int> GetProduction(int Level)
    {
        GetBaseProduction();
        return new KeyValuePair<ResourcesEnum, int>(_baseProduction.Key, CalculateProduction(Level));
    }

    public override void SetStartTime(DateTime startTime)
    {
        _lastTimeExtractResource = startTime;
        CalculateProductionCount();
    }

    public void Update()
    {
        if (_buildingController.GetCurrentLevel < 1 || _buildingController.IsUpdate())
            return;

        if (_delayForUpdateCount > 0)
        {
            _delayForUpdateCount -= Time.deltaTime;
            return;
        }


        CalculateProductionCount();
        if (IsNeedShowPanel() && !_isActivePanel)
            SetActiveResourcePanel(true);

        _delayForUpdateCount = GameSettings.BuildingResourceUpdateTIme;
    }

    public void CalculateProductionCount()
    {
        double lostSeconds = (DateTime.UtcNow - _lastTimeExtractResource).TotalSeconds;
        _currentValue = (int)(_currentProductCount * (lostSeconds / _buildingModel.GetProductionCost));
    }

    private void SetActiveResourcePanel(bool active)
    {
        if (_isActivePanel == active)
            return;

        if (active)
        {
            _uiManager.ObjectPanelPool.AddPanelObject(this);
        }
        else
        {
            // CalculateProductionCount();
            // _playerData.AddResources(_baseProduction.Key, _currentValue, true);
            _uiManager.ObjectPanelPool.RemovePanelObject(this);
            _panelValue = 0;
        }
    }

    public override void Disable()
    {
        Interact();
    }

    public override void UpdateWorker()
    {
        _lostValue = _currentValue;
        _lastTimeExtractResource = DateTime.UtcNow;
        UpdateCurrentProduction();
        SendDeltaData();
    }

    #region ICustomInteractPanel

    public void Interact()
    {
        if (_currentValue < 1 && _lostValue < 1)
            return;

        ExtractResource();
    }

    public void ExtractResource()
    {
        CalculateProductionCount();
        _playerData.AddResources(_baseProduction.Key, _currentValue + _lostValue);
        _lostValue = 0;
        _currentValue = 0;
        _lastTimeExtractResource = DateTime.UtcNow;
        SetActiveResourcePanel(false);
        SendDeltaData();
    }

    public bool IsNeedToUpdate()
    {
        return _panelValue != _currentValue + _lostValue;
    }

    public Sprite GetPanelIcon()
    {
        return _uiManager.GetResourceSprite(_baseProduction.Key);
    }

    public string GetLabel()
    {
        _panelValue = _currentValue;
        return (_currentValue + _lostValue).ToCompactString();
    }

    public bool IsNeedShowPanel()
    {
        return _currentValue + _lostValue > 0;
    }

    public UnityEngine.Vector3 GetPanelPosition()
    {
        return _buildingController.GetPanelPosition();
    }

    public Vector3 GetPosition()
    {
        return transform.position;
    }

    public bool IsActive => _buildingController.GetCurrentLevel > 0;

    #endregion ICustomInteractPanel

    #region ILoadingDataObject
    public override string UID => _buildingModel.UID + "ResourceComponent";

    public override void LoadData(JObject data)
    {
        if (data == null)
            return;

        if (data.TryGetValue("extractTime", out var token))
            _lastTimeExtractResource = token.Value<long>().FromUnixTimestamp();
        if (data.TryGetValue("lostValue", out var tokenLostValue))
            _lostValue = tokenLostValue.Value<int>();
    }

    #endregion ILoadingDataObject

    #region ISendDataObject
    public void SendDeltaData()
    {
        JObject oldData = _dataManager.LoadData(this) ?? new JObject();
        JObject delta = new JObject();

        SerializationUtility.CheckAndAddDelta(oldData, delta, "extractTime", _lastTimeExtractResource.ToUnixTimestamp());
        SerializationUtility.CheckAndAddDelta(oldData, delta, "lostValue", _lostValue);

        if (delta.HasValues)
            _dataManager.SaveData(this, delta);
    }
    #endregion ISendDataObject
}
