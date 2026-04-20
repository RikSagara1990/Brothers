using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuildingController : ObjectState, IPurchasePanelObject, ITimerPanelObject, IUidObject, ISelectableObject, IInitializeObject, IJsonSerialize, ISerializeObject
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
    private CameraManager _cameraManager;
    protected int _currentLevel = -1;
    protected ITask _task;
    private bool _initialized;
    private PlayerCharacterController _currentWorker;
    protected GameSettings _gameSettings;
    protected UIManager _uiManager;
    protected WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private SettlementController _settlementController;
    private PlayerData _playerData;
    private ManagerTerrainGrid _managerTerrainGrid;
    private DataManager _dataManager;

    [Inject]
    public void Construct(
        CameraManager cameraManager,
        GameSettings gameSettings,
        UIManager uiManager,
        SettlementController settlementController,
        WorldObjectRegistrationManager wordObjectRegistrationManager,
        PlayerData playerData,
        ManagerTerrainGrid managerTerrainGrid,
        DataManager dataManager)
    {
        _cameraManager = cameraManager;
        _gameSettings = gameSettings;
        _uiManager = uiManager;
        _settlementController = settlementController;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _dataManager = dataManager;
        _wordObjectRegistrationManager.RegisterWordObject(this, this);
        _buildingView.SetBuildingController(this);
        //Initialize().Forget();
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
            GetData();
            _data.Level = Level;
            FileLogger.Log($"Set active occupiedNodes for Building {_buildingModel.UID} Level : {_currentLevel}", gameObject);
        }
    }

    private void GetData()
    {
        if (_data != null)
            return;
        if (!_playerData.UidBuildingDataPairs.ContainsKey(UID))
        {
            _data = new();
            _playerData.UidBuildingDataPairs.Add(UID, _data);
        }
        else
        {
            _data = _playerData.UidBuildingDataPairs[UID];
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

    public async UniTask Initialize()
    {
        if (_initialized)
            return;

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

        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);

        if (_playerData.UidBuildingDataPairs.ContainsKey(UID))
        {
            BuildingData buildingData = _playerData.UidBuildingDataPairs[UID];
            if (buildingData.Level > 0)
            {
                SetLevel(buildingData.Level);
                if (!string.IsNullOrEmpty(buildingData.workerUid))
                {
                    PlayerCharacterController character = _playerData.GetCharacter(buildingData.workerUid);
                    if (character == null)
                        FileLogger.LogError($"Not found worker in playerData with UID {buildingData.workerUid} for building");
                    else
                        SetWorker(character);
                }
            }
        }
        else
        {
            SetLevel(_buildingModel.GetBaseLevel, false);
        }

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
        GetData();
        _data.workerUid = _currentWorker != null ? _currentWorker.UID : "";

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

    #region IJsonData
    public string ToJson()
    {
        string json = "";
        json += this.UID.WrapJson("UID");
        json += _currentLevel.ToString().WrapJson("level");
        if (GetCurrentWorker != null)
            json += GetCurrentWorker.UID.WrapJson("worker");

        if (BuildingType == BuildingType.Resource && _buildingComponent is ResourceBuildingComponent resourceBuildingComponent)
        {
            string componentJson = resourceBuildingComponent.ToJson();
            if (!string.IsNullOrEmpty(componentJson))
                json += componentJson;
        }

        return json;
    }
    #endregion IJsonData

    #region ISerializeObject

    public async UniTask LoadData()
    {
        await UniTask.WaitUntil(() => _dataManager != null);

        string data = _dataManager.GetData(this);
        if (!string.IsNullOrEmpty(data))
        {
            GetDefaultCharacter();
            return;
        }
    }

    public void SaveData()
    {
        string data = "";

        string resourceStr = SerializationUtility.DictionaryToJson(_currentResources);
        data += resourceStr.WrapJson("resources");

        string charactersStr = "";
        foreach (PlayerCharacterController character in GetCharacters)
            charactersStr += character.ToJson();
        data += resourceStr.WrapJson("characters");

        _dataManager.SaveData(this, data);
    }

    #endregion ISerializeObject
}
