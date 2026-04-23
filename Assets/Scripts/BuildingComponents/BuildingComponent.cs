using System;
using UnityEngine;
using Zenject;

public abstract class BuildingComponent : MonoLoadingDataObject
{
    [SerializeField] protected BuildingController _buildingController;
    [SerializeField] protected BuildingModel _buildingModel;
    public BuildingController GetBuildingController => _buildingController;
    protected int _currentLevel => _buildingController.GetCurrentLevel;
    protected PlayerData _playerData;
    protected UIManager _uiManager;
    protected GameSettings _gameSettings;
    protected SettlementController _settlement;

    [Inject]
    public void Construct(
        PlayerData playerData, 
        UIManager uiManager, 
        GameSettings gameSettings, 
        SettlementController settlementController)
    {
        _playerData = playerData;
        _uiManager = uiManager;
        _gameSettings = gameSettings;
        _settlement = settlementController;
    }

    public virtual void Enable()
    {
        if (_buildingController.GetCurrentLevel == 0 || _buildingController.IsUpdate())
            return;
    }
    public abstract void Disable();
    public abstract void SetStartTime(DateTime startTime);
    public virtual void UpdateWorker() { }
}
