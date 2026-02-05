using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;

public class ResourceBuildingComponent : BuildingComponent, ICustomInteractPanel
{
    private KeyValuePair<ResourcesEnum, int> _production;
    private DateTime _lastTimeExtractResource;
    private float _delayForUpdateCount;
    private int _panelValue;
    private int _currentValue;
    private bool _isActivePanel => _panelValue > 0;

    public override void Enable()
    {
        base.Enable();

        _currentValue = 0;
        _lastTimeExtractResource = DateTime.UtcNow;
        Extensions.TryStringToEnumCount<ResourcesEnum>(_buildingModel.GetProduction, out ResourcesEnum resourcesType, out int count);
        _production = new KeyValuePair<ResourcesEnum, int>(resourcesType, count);
        _delayForUpdateCount = GameSettings.BuildingResourceUpdateTIme;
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
        _currentValue = (int)(_production.Value * (lostSeconds / _buildingModel.GetProductionCost));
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
            CalculateProductionCount();
            _playerData.AddResources(_production.Key, _currentValue, true);
            _uiManager.ObjectPanelPool.RemovePanelObject(this);
            _panelValue = 0;
        }
    }

    public override void Disable()
    {
        Interact();
    }

    #region ICustomInteractPanel

    public void Interact()
    {
        ExtractResource();
    }

    public void ExtractResource()
    {
        CalculateProductionCount();
        _playerData.AddResources(_production.Key, _currentValue);
        _lastTimeExtractResource = DateTime.UtcNow;
        SetActiveResourcePanel(false);
    }

    public bool IsNeedToUpdate()
    {
        return _panelValue != _currentValue; ;
    }

    public Sprite GetPanelIcon()
    {
        return _uiManager.GetResourceSprite(_production.Key);
    }

    public string GetLabel()
    {
        _panelValue = _currentValue;
        return _currentValue.ToCompactString();
    }

    public bool IsNeedShowPanel()
    {
        return _currentValue > 0;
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
}
