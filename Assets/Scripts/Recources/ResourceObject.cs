using System.Collections;
using Cysharp.Threading.Tasks;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class ResourceObject : CustomOccupieNode, IInteractableObject, ITimerPanelObject, IUidObject, IInitializeObject
{
    [SerializeField] public string _uid;
    [SerializeField] ResourcesEnum _type;
    [SerializeField] Transform _workerPosition;
    [SerializeField] ResourceSpawnModel _model;
    [SerializeField] Vector3 PanelOffset = Vector3.up * 15;

    public string UID => _uid;
    public int MiningTime => _model.MiningTime;
    public ResourcesEnum Type => _type;
    public int ResourceCount => _model.Count;
    public Vector3 WorkingPosition => _workerPosition ? _workerPosition.position : transform.position;

    private PlayerData _playerData;
    private ResourceTask _resourceTask = null;
    private TaskManager _taskManager;
    private ManagerTerrainGrid _managerTerrainGrid;
    private UIManager _uiManager;
    private WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private bool _isInitialized;



    [Inject]
    public void Construct(PlayerData playerData, ManagerTerrainGrid managerTerrainGrid, TaskManager taskManager, UIManager uiManager, WorldObjectRegistrationManager wordObjectRegistrationManager)
    {
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _taskManager = taskManager;
        _uiManager = uiManager;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
    }

    private void OnEnable()
    {
        if (_model != null)
            Initialize(_model).Forget();
        else
            gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (_isInitialized)
        {
            _managerTerrainGrid.SetActiveOccupiedNodeObject(this, false);
            _wordObjectRegistrationManager.UnregisterWordObject(this);
        }
    }

    public async UniTask Initialize(ResourceSpawnModel model = null)
    {
        if (model != null)
            _model = model;

        await Initialize();
    }

    public async UniTask Initialize()
    {
        if (_isInitialized)
            return;

        if (_model == null)
        {
            gameObject.SetActive(false);
            _isInitialized = true;
            return;
        }

        gameObject.SetActive(true);
        await SetActiveOccupiedNodeObject();
        _wordObjectRegistrationManager.RegisterWordObject(this, this);

        _isInitialized = true;
    }

    private async UniTask SetActiveOccupiedNodeObject()
    {
        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        _managerTerrainGrid.SetActiveOccupiedNodeObject(this, true);
    }

    public ActionType GetActionType()
    {
        switch (_type)
        {
            case ResourcesEnum.wood:
                return ActionType.Pick;
            case ResourcesEnum.food:
                return ActionType.Pick;
            case ResourcesEnum.copper:
                return ActionType.Mining;
            case ResourcesEnum.iron:
                return ActionType.Mining;
            case ResourcesEnum.gold:
                return ActionType.Mining;

            default:
                return ActionType.None;
        }
    }
    public void Extract()
    {
        if (IsExtracted())
            return;

        _model.GetResource(out ResourcesEnum type, out int count);
        _playerData.AddResources(type, count);
        _resourceTask = null;
        _managerTerrainGrid.SetActiveOccupiedNodeObject(this, false);
        gameObject.SetActive(false);
        _uiManager.ObjectPanelPool.RemovePanelObject(this);
        _wordObjectRegistrationManager.SetEventInRegisterWordObject(this, QuestAction.Extracted);
        FileLogger.Log($"Extract Resource {type} Count : {count} in ObjectOnNode {gameObject.name}", gameObject);
    }

    public bool IsExtracted()
    {
        return !gameObject.activeSelf;
    }

    #region IInteractableObject
    public void Interact()
    {
        FileLogger.Log($"Interact ObjectOnNode {gameObject.name}", gameObject);
        if (_resourceTask != null)
            return;

        _resourceTask = _taskManager.CreateResourceTask(this);
        if (_resourceTask != null)
            _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    #endregion

    #region CustomOccupieNode

    public override bool IsInteractable()
    {
        return _resourceTask == null;
    }

    public override bool IsNodeBlocking()
    {
        return false;
    }

    public override bool IsStaticObject()
    {
        return false;
    }
    #endregion

    #region ITimerPanelObject
    public bool IsNeedShowPanel()
    {
        return _resourceTask != null;
    }

    public Vector3 GetPanelPosition()
    {
        return transform.position + PanelOffset;
    }

    public Vector3 GetPosition()
    {
        return transform.position;
    }

    public bool IsActive => gameObject.activeSelf;
    public bool IsNeedToUpdate()
    {
        return _resourceTask.IsNeedToUpdateTimerPanel();
    }

    public void GetUpdateValue(out float progress, out string remainingTime)
    {
        progress = 0;
        remainingTime = "";
        if (_resourceTask == null)
            return;

        progress = _resourceTask.GetProgress();
        int remainingTimeInSecond = (int)_resourceTask.GetRemainingTimeInSecond();
        remainingTime = remainingTimeInSecond.ToTimeString();
    }

    public string GetInitializeLabel()
    {
        return ResourceCount.ToCompactString();
    }

    public Sprite GetPanelIcon()
    {
        return _uiManager.GetResourceSprite(Type);
    }
    #endregion
}
