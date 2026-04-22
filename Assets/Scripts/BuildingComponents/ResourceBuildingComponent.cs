using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.Extension;
using UnityEngine;

public class ResourceBuildingComponent : BuildingComponent, ICustomInteractPanel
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

    #region MonoSerializeObject

    public override string UID => _buildingModel.UID + "ResourceComponent";

    public override void LoadData(string dataStr)
    {
        if (!string.IsNullOrEmpty(dataStr))
        {
            string extractTimeStr = dataStr.UnwrapJson("extractTime");
            if (string.IsNullOrEmpty(extractTimeStr))
                _lastTimeExtractResource = extractTimeStr.FromUnixJson();
                
            string valueStr = dataStr.UnwrapJson("value");
            if (!string.IsNullOrEmpty(valueStr))
                _currentValue = valueStr.ToInt();
            string _lostValueStr = dataStr.UnwrapJson("lostValue");
            if (!string.IsNullOrEmpty(_lostValueStr))
                _lostValue = _lostValueStr.ToInt();
        }
    }

    public void SaveData()
    {
        _dataManager.SaveData(this);
    }

    public string ToJson()
    {
        if (_buildingController.GetCurrentLevel < 1 || (_currentValue == 0 && _lostValue == 0))
            return null;

        string json = "";
        json += SerializationUtility.ToUnixJson(_lastTimeExtractResource).WrapJson("extractTime");
        if (_currentValue != 0)
            json += _currentValue.ToString().WrapJson("value");
        if (_lostValue != 0)
            json += _lostValue.ToString().WrapJson("lostValue");

        return json;
    }
    #endregion MonoSerializeObject
}
