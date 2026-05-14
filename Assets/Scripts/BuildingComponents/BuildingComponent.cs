using System;
using UnityEngine;
using Zenject;

public abstract class BuildingComponent : MonoBehaviour, IUidObject
{
    [SerializeField] protected BuildingController _buildingController;
    [SerializeField] protected BuildingModel _buildingModel;
    public BuildingController GetBuildingController => _buildingController;
    protected int _currentLevel => _buildingController.GetCurrentLevel;
    public abstract string UID {get;}
    protected PlayerData _playerData;
    protected UIManager _uiManager;
    protected GameSettings _gameSettings;
    protected SettlementController _settlement;
    public WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(
        PlayerData playerData,
        UIManager uiManager,
        GameSettings gameSettings,
        SettlementController settlementController,
        WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _playerData = playerData;
        _uiManager = uiManager;
        _gameSettings = gameSettings;
        _settlement = settlementController;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
    }

    public virtual void Enable()
    {
        if (_buildingController.GetCurrentLevel == 0 || _buildingController.IsUpdate())
            return;

        _worldObjectRegistrationManager.RegistrationObject(this);
    }
    public abstract void Disable();
    public abstract void SetStartTime(DateTime startTime);
    public virtual void UpdateWorker() { }

    protected void OnDestroy()
    {
        _worldObjectRegistrationManager.UnregistrationObject(this);
    }
}
