using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuildingController : ObjectState, IPurchasePanelObject, ITimerPanelObject, IUidObject
{
    [SerializeField] private BuildingModel _buildingModel;
    [SerializeField] private BuildingView _buildingView;
    [SerializeField] private BuildingComponent _buildingComponent;
    [SerializeField] private Transform _panelPosition;

    public int GetCurrentLevel => _currentLevel < 1 ? 0 : _currentLevel;
    public bool IsInitialized => _initialized;

    public BuildingType BuildingType => _buildingModel.GetBuildingType;
    public string UID => _buildingModel.UID;
    public string GetName => _buildingModel.GetName;
    public string GetDescription => _buildingModel.GetDescription;
    public Dictionary<ResourcesEnum, int> Cost => _buildingModel.GetBaseCost;
    public bool IsMaxLevel => _currentLevel == _gameSettings.MaxBuildingLv;
    public Vector3 GetExitPosition => _buildingView.GetExitPosition;
    private CameraManager _cameraManager;
    protected int _currentLevel = -1;
    protected ITask _task;
    private bool _initialized;
    private WorkerController _currentWorker;
    protected GameSettings _gameSettings;
    protected UIManager _uiManager;
    protected WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private SettlementController _settlementController;

    [Inject]
    public void Construct(CameraManager cameraManager, GameSettings gameSettings, UIManager uiManager, SettlementController settlementController, WorldObjectRegistrationManager wordObjectRegistrationManager)
    {
        _cameraManager = cameraManager;
        _gameSettings = gameSettings;
        _uiManager = uiManager;
        _settlementController = settlementController;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _wordObjectRegistrationManager.RegisterWordObject(this, this);
        StartCoroutine(Initialize());
    }

    public void StartUpdate()
    {
        ToUpdate();
    }

    protected override void ToUpdate()
    {
        base.ToUpdate();
        _buildingView.ShowDust();
    }

    public void SetLevel(int Level, bool PlayAnimation = true)
    {
        base.Done();
        if (_currentLevel > -1)
            _buildingView.SetActiveOccupiedNode(false);
        _currentLevel = Level;
        _buildingView.SetView(Level, PlayAnimation);
        if (Level > -1)
        {
            _buildingView.SetActiveOccupiedNode(true);
            _wordObjectRegistrationManager.SetEventInRegisterWordObject(this, QuestAction.Upgraded);
            FileLogger.Log($"Set active occupiedNodes for Building {_buildingModel.UID} Level : {_currentLevel}");
        }
    }

    public void ShowPreview()
    {
        _buildingView.SetView(_currentLevel > 0 ? _currentLevel + 1 : 1, false);
        _buildingView.SetMaterial(_gameSettings.BuildingPreviewMat);
        _cameraManager.ShowPosition(_buildingView.GetViewPosition());
    }

    public void HidePriview()
    {
        _buildingView.SetMaterial(_gameSettings.BuildingStandartMat);
        _buildingView.SetView(_currentLevel, false);
    }

    // private void OnEnable()
    // {
    //     StartCoroutine(Initialize());
    // }

    private IEnumerator Initialize()
    {
        if (_initialized)
            yield break;

        if (!_buildingModel)
        {
            Debug.LogError("Missing BuildingModel!");
            gameObject.SetActive(false);
            yield break;
        }
        if (!_buildingView)
        {
            Debug.LogError("Missing BuildingView!");
            gameObject.SetActive(false);
            yield break;
        }

        yield return new WaitWhile(() => !ManagerTerrainGrid.IsInitialized);

        SetLevel(_buildingModel.GetBaseLevel, false);
        _initialized = true;

        if (_buildingComponent && _currentLevel > 0)
            _buildingComponent.Enable();
    }

    public int GetUpdateTime()
    {
        int baseSeconds = _buildingModel.GetBaseCost[ResourcesEnum.seconds];
        if (_currentLevel == 0)
            return baseSeconds;

        return _gameSettings.CalculateBuildingTime(baseSeconds, _currentLevel + 1);
    }

    private Dictionary<ResourcesEnum, int> GetUpdateCost()
    {
        Dictionary<ResourcesEnum, int> baseCost = _buildingModel.GetBaseCost;
        if (_currentLevel < 1)
            return baseCost;

        Dictionary<ResourcesEnum, int> updateCost = new();
        foreach (KeyValuePair<ResourcesEnum, int> cost in baseCost)
        {
            updateCost.Add(cost.Key, _gameSettings.CalculateBuildingTime(cost.Value, _currentLevel + 1));
        }
        return updateCost;
    }

    public void SetTask(ITask task)
    {
        if (task == null)
            return;

        _task = task;
        if (task is BuildTask)
        {
            base.ToUpdate();
            if (_currentLevel == -1)
                SetLevel(0, false);
        }

        if (_buildingComponent && _currentLevel > 0)
            _buildingComponent.Disable();

        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    public void RemoveTask(ITask task)
    {
        if (_task != task)
            return;

        _task = null;

        _uiManager.ObjectPanelPool.RemovePanelObject(this);

        if (_buildingComponent && _currentLevel > 0)
            _buildingComponent.Enable();
    }

    public bool IsHaveTask(ITask task)
    {
        return _task == task;
    }

    public Sprite GetIcon()
    {
        return _buildingView.GetPrefabForLv(_currentLevel).MainSpriteRendere.sprite;
    }

    #region ICostPanelObject
    public Sprite GetPurchaseIcon()
    {
        return _buildingView.GetPrefabForLv(_currentLevel + 1).MainSpriteRendere.sprite;
    }

    public string GetPurchaseNameUid()
    {
        if (_currentLevel < 1)
            return _buildingModel.GetName;

        return $"#{_buildingModel.GetName} #ShortLevel {_currentLevel + 1}";
    }

    public string GetPurchaseDescriptionUid()
    {
        return _buildingModel.GetDescription;
    }

    public Dictionary<ResourcesEnum, int> GetPurchaseCost()
    {
        return GetUpdateCost();
    }

    public List<KeyValuePair<string, int>> GetLockNameRequirements()
    {
        List<KeyValuePair<string, int>> uidNameLevelLockers = new();
        List<StringIntPair> requirements = _buildingModel.GetRequirementsByLevel(_currentLevel < 0 ? 1 : _currentLevel + 1);
        foreach (StringIntPair requirement in requirements)
        {
            BuildingController buildingController = _settlementController.GetBuildingController(requirement.String);
            if (buildingController == null)
                return null;
            if (buildingController._currentLevel < requirement.Value)
                uidNameLevelLockers.Add(new(buildingController.GetName, requirement.Value));
        }

        return uidNameLevelLockers;
    }
    #endregion ICostPanelObject

    #region ITimerPanelObject
    public bool IsNeedToUpdate()
    {
        return _task != null && _task.IsNeedToUpdateTimerPanel();
    }

    public void GetUpdateValue(out float progress, out string remainingTime)
    {
        progress = 0;
        remainingTime = "";
        if (_task == null)
            return;

        progress = _task.GetProgress();
        int remainingTimeInSecond = (int)_task.GetRemainingTimeInSecond();
        remainingTime = remainingTimeInSecond.ToTimeString();
    }

    public string GetInitializeLabel()
    {
        return "";
    }

    public Sprite GetPanelIcon()
    {
        if (_buildingComponent == null || _task is BuildTask)
            return _gameSettings.buildingIcon;
        if (_buildingComponent is IInteractPanelObject interactPanelObject)
            return interactPanelObject.GetPanelIcon();
        return null;
    }

    public bool IsNeedShowPanel()
    {
        return _task != null;
    }

    public Vector3 GetPanelPosition()
    {
        return _panelPosition.position;
    }

    public Vector3 GetPosition()
    {
        return transform.position;
    }

    public bool IsActive => _currentLevel > 0;


    #endregion ITimerPanelObject
}
