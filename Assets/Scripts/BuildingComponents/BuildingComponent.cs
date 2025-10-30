using System;
using UnityEngine;
using Zenject;

public abstract class BuildingComponent : MonoBehaviour
{
    [SerializeField] protected BuildingController _buildingController;
    [SerializeField] protected BuildingModel _buildingModel;
    protected int _currentLevel => _buildingController.GetCurrentLevel;
    protected PlayerData _playerData;
    protected UIManager _uiManager;

    [Inject]
    public void Construct(PlayerData playerData, UIManager uiManager)
    {
        _playerData = playerData;
        _uiManager = uiManager;
    }

    public virtual void Enable()
    {
        if (_buildingController.GetCurrentLevel == 0 || _buildingController.IsUpdate())
            return;
    }
    public abstract void Disable();
    public abstract void SetStartTime(DateTime startTime);
}
