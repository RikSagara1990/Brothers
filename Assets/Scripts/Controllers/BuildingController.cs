using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;
using static GoldenBoy.Extensions;

public class BuildingController : MonoInitialize, IPurchasePanelObject, ITimerPanelObject, IUidObject, ISelectableObject, ISendDataObject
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
    public BuildingModel model => _buildingModel;
    public bool IsMaxLevel => _currentLevel == _gameSettings.MaxBuildingLv;
    public Vector3 GetExitPosition => _buildingView.GetExitPosition;
    public PlayerCharacterController GetCurrentWorker => _currentWorker;
    public BuildingComponent BuildingComponent => _buildingComponent;
    public bool IsUpdate() => _state == State.Update;
    private CameraManager _cameraManager;
    protected int _currentLevel = -1;
    protected ITask _task;
    private bool _initialized;
    private State _state;
    private PlayerCharacterController _currentWorker;
    protected GameSettings _gameSettings;
    protected UIManager _uiManager;
    protected WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private SettlementController _settlementController;
    private PlayerData _playerData;
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(
        CameraManager cameraManager,
        GameSettings gameSettings,
        UIManager uiManager,
        SettlementController settlementController,
        WorldObjectRegistrationManager wordObjectRegistrationManager,
        PlayerData playerData,
        ManagerTerrainGrid managerTerrainGrid)
    {
        _cameraManager = cameraManager;
        _gameSettings = gameSettings;
        _uiManager = uiManager;
        _settlementController = settlementController;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _wordObjectRegistrationManager.RegistrationObject(this);
        _buildingView.SetBuildingController(this);
    }

    public void StartUpdate()
    {
        ToUpdate();
    }

    private void ToUpdate()
    {
        _state = State.Update;
        _buildingView.ShowDust();
    }

    private void Done()
    {
        _state = State.Done;
    }

    public void SetLevel(int Level, bool PlayAnimation = true)
    {
        Done();
        if (_currentLevel > -1)
            _buildingView.SetActiveOccupiedNode(false);
        _currentLevel = Level;

        _buildingView.SetView(Level, PlayAnimation);
        if (Level > -1)
        {
            _buildingView.SetActiveOccupiedNode(true);
            _wordObjectRegistrationManager.SetEventInRegistredObject(this, QuestAction.Upgraded);
            FileLogger.Log($"Set active occupiedNodes for Building {_buildingModel.UID} Level : {_currentLevel}", gameObject);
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

    public override async UniTask Initialize()
    {
        if (_initialized)
            return;

        FileLogger.Log($"Initialize buildingController with UID {UID}", gameObject);
        if (!_buildingModel)
        {
            Debug.LogError("Missing BuildingModel!");
            gameObject.SetActive(false);
            _initialized = true;
            return;
        }
        if (!_buildingView)
        {
            Debug.LogError("Missing BuildingView!");
            gameObject.SetActive(false);
            _initialized = true;
            return;
        }

        Debug.Log($"WaitWhile _managerTerrainGrid");
        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        Debug.Log($"WaitWhile _playerData.IsInitialized");
        await UniTask.WaitWhile(() => !_playerData.IsLoadedData);

        _playerData.UidBuildingDataPairs.TryGetValue(UID, out JObject data);
        LoadData(data);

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
        if (task == null || _task == task)
            return;

        _task = task;
        if (task is BuildTask)
        {
            ToUpdate();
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
        if (_currentLevel < 0)
            return _buildingView.GetPrefabForLv(1).MainSpriteRendere.sprite;
        return _buildingView.GetPrefabForLv(_currentLevel).MainSpriteRendere.sprite;
    }

    public string GetDescriptionUid()
    {
        string DescriptionUid = $"#{_buildingModel.GetDescription} \n ";
        if (BuildingType == BuildingType.Resource && _buildingComponent is ResourceBuildingComponent resourceBuildingComponent)
        {
            if (_currentLevel > 0)
            {
                DescriptionUid += $"#BuildUpdatePanelProductivity : ";
                KeyValuePair<ResourcesEnum, int> production = resourceBuildingComponent.GetProduction(_currentLevel);
                DescriptionUid += $"<color=\"green\"> {production.Value} #{production.Key} </color>\n";
                DescriptionUid += $"#BuildUpdatePanelNextLevelProductivity : ";
                KeyValuePair<ResourcesEnum, int> nextProduction = resourceBuildingComponent.GetProduction(_currentLevel + 1);
                DescriptionUid += $"<color=\"green\"> {nextProduction.Value} #{nextProduction.Key} </color>\n";
            }
            else
            {
                DescriptionUid += $"#BuildUpdatePanelNextLevelProductivity : ";
                KeyValuePair<ResourcesEnum, int> nextProduction = resourceBuildingComponent.GetProduction(1);
                DescriptionUid += $"<color=\"green\"> {nextProduction.Value} #{nextProduction.Key} </color>\n";
            }
        }
        return DescriptionUid;
    }

    public void SetWorker(PlayerCharacterController workerController = null)
    {
        if (_currentWorker == workerController)
            return;

        if (_currentWorker != null)
            _currentWorker.SetWorkerInBuilding(null);

        _currentWorker = workerController;
        SendData();

        if (workerController == null)
            return;

        if (workerController.CurrentBuilding != this)
            workerController.SetWorkerInBuilding(this);

        _buildingComponent.UpdateWorker();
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

    public List<KeyValuePair<IPurchasePanelObject, int>> GetLockNameRequirements()
    {
        List<KeyValuePair<IPurchasePanelObject, int>> uidNameLevelLockers = new();
        List<StringIntPair> requirements = _buildingModel.GetRequirementsByLevel(_currentLevel < 0 ? 1 : _currentLevel + 1);
        foreach (StringIntPair requirement in requirements)
        {
            BuildingController buildingController = _settlementController.GetBuildingController(requirement.String);
            if (buildingController == null)
                continue;
            if (buildingController._currentLevel < requirement.Value)
                uidNameLevelLockers.Add(new(buildingController, requirement.Value));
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

    #region ISelectableObject

    public bool IsNeedToUpdateSelectedPanelPosition()
    {
        return false;
    }
    public List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        List<SelectablePanelButtonData> buttonDatas = new();
        if (_state != State.Update)
        {
            buttonDatas.Add(new SelectablePanelButtonData
            {
                Icon = _uiManager.BuildingUpgradeIcon,
                Action = () => _uiManager.BuildUpdatePanel.Show(this)
            });
        }
        return buttonDatas;
    }
    public Vector3 GetSelectablePanelPosition()
    {
        return _buildingView.GetSelectEffectPosition + Vector3.down * 10;
    }
    public void ToSelectObject()
    {
        _uiManager.ClickEffectSetPosition(_buildingView.GetSelectEffectPosition);
        _uiManager.ClickEffectSetActive(true);
    }
    public void UnselectObject()
    {
        _uiManager.ClickEffectSetActive(false);
    }
    #endregion ISelectableObject

    #region ILoadingDataObject

    public void LoadData(JObject data)
    {
        if (data == null)
        {
            SetLevel(model.GetBaseLevel, false);
            return;
        }

        if (data.TryGetValue("level", out var token))
        {
            int level = token.Value<int>();
            if (level != model.GetBaseLevel)
                SetLevel(level, false);
        }


        if (data.TryGetValue("worker", out var workenValue))
        {
            string workerUid = workenValue.Value<string>();
            PlayerCharacterController worker = _playerData.GetCharacter(workerUid);
            if (worker != null)
                SetWorker(worker);
        }
    }

    #endregion ILoadingDataObject

    #region ISendDataObject
    public void SendData()
    {
        _playerData.UidBuildingDataPairs.TryGetValue(UID, out JObject oldData);
        JObject deltaData = new JObject();

        SerializationUtility.CheckAndAddDelta(oldData, deltaData, "worker", _currentWorker?.UID);

        if (deltaData.HasValues)
            _playerData.SendData(this, new JObject() { [UID] = deltaData });
    }
    #endregion ISendDataObject
}
