using Cysharp.Threading.Tasks;
using static GoldenBoy.Extensions;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

public class ResourceObject : CustomOccupieNode, ISelectableObject, IUidObject, IInitializeObject, ILoadingDataObject, IInteractableObject, ISendDataObject
{
    [SerializeField] public string _uid;
    [SerializeField] Transform _workerPosition;
    [SerializeField] Vector3 PanelOffset = Vector3.up * 15;

    public string UID => _uid;
    public int MiningTime => _miningTime;
    public ResourcesEnum Type => _type;
    public int ResourceCount => _resourceCount;
    public Vector3 WorkingPosition => _workerPosition ? _workerPosition.position : transform.position;
    public bool IsInitialized => _isInitialized;

    [SerializeField] private int _miningTime;
    [SerializeField] private int _resourceCount;
    [SerializeField] private ResourcesEnum _type;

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
        _wordObjectRegistrationManager.RegistrationObject(this);
    }

    private void OnDestroy()
    {
        _managerTerrainGrid.SetActiveOccupiedNodeObject(this, false);
        _wordObjectRegistrationManager.UnregistrationObject(this);
    }

    public async UniTask Initialize(int miningTime, int resourceCount, ResourcesEnum type)
    {
        _miningTime = miningTime;
        _resourceCount = resourceCount;
        _type = type;

        await Initialize();
    }

    public async UniTask Initialize()
    {
        if (_isInitialized)
            return;

        if (_miningTime <= 0 || _resourceCount <= 0)
        {
            gameObject.SetActive(false);
        }
        else
        {
            gameObject.SetActive(true);
            await SetActiveOccupiedNodeObject();
        }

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

        _playerData.AddResources(Type, ResourceCount);
        _resourceTask = null;
        _managerTerrainGrid.SetActiveOccupiedNodeObject(this, false);
        gameObject.SetActive(false);
        //_uiManager.ObjectPanelPool.RemovePanelObject(this);
        _wordObjectRegistrationManager.SetEventInRegistredObject(this, QuestAction.Extracted);
        FileLogger.Log($"Extract Resource {Type} Count : {ResourceCount} in ObjectOnNode {gameObject.name}", gameObject);
        SendData();
    }

    public bool IsExtracted()
    {
        return !gameObject.activeSelf;
    }

    // public void SetTask(ResourceTask resourceTask)
    // {
    //     _resourceTask = resourceTask;
    //     if (_resourceTask != null)
    //         _uiManager.ObjectPanelPool.AddPanelObject(this);
    // }

    #region IInteractableObject
    public void Interact()
    {
        // FileLogger.Log($"Interact ObjectOnNode {gameObject.name}", gameObject);
        // Extract();
        // return;
        // if (_resourceTask != null)
        //     return;

        // _resourceTask = _taskManager.CreateResourceTask(this);
        // if (_resourceTask != null)
        //     _uiManager.ObjectPanelPool.AddPanelObject(this);

        _uiManager.ObjectSelectedPanel.Show(this);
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
    #endregion CustomOccupieNode

    #region ISelectableObject
    public bool IsNeedToUpdateSelectedPanelPosition()
    {
        return false;
    }
    public List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        if (IsExtracted())
            return null;

        List<SelectablePanelButtonData> buttonDatas = new();
        buttonDatas.Add(new SelectablePanelButtonData
        {
            Icon = _uiManager.GetResourceSprite(Type),
            Text = _resourceCount.ToString(),
            Action = () => Extract()
        });
        return buttonDatas;
    }

    public Vector3 GetSelectablePanelPosition()
    {
        return transform.position;
    }

    // public bool IsActive => gameObject.activeSelf;
    // public bool IsNeedToUpdate()
    // {
    //     return _resourceTask.IsNeedToUpdateTimerPanel();
    // }

    // public void GetUpdateValue(out float progress, out string remainingTime)
    // {
    //     progress = 0;
    //     remainingTime = "";
    //     if (_resourceTask == null)
    //         return;

    //     progress = _resourceTask.GetProgress();
    //     int remainingTimeInSecond = (int)_resourceTask.GetRemainingTimeInSecond();
    //     remainingTime = remainingTimeInSecond.ToTimeString();
    // }

    public string GetInitializeLabel()
    {
        return ResourceCount.ToCompactString();
    }

    // public Sprite GetPanelIcon()
    // {
    //     return _uiManager.GetResourceSprite(Type);
    // }
    public void ToSelectObject()
    {
        _uiManager.ClickEffectSetPosition(transform.position);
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
            gameObject.SetActive(false);
            _isInitialized = true;
            return;
        }

        int miningTime = data["miningTime"].Value<int>();
        int resourceCount = data["resourceCount"].Value<int>();
        string typeString = data["type"].Value<string>();
        if (Enum.TryParse<ResourcesEnum>(typeString, out ResourcesEnum resourceType))
        {
            Initialize(miningTime, resourceCount, resourceType).Forget();
        }
        else
        {
            FileLogger.LogError($"Failed to parse resource type from string: {typeString} in resource data for {UID}");
            gameObject.SetActive(false);
        }

        _isInitialized = true;
    }
    #endregion ILoadingDataObject

    #region ISendDataObject
    public void SendData()
    {
        JObject deltaData = new JObject();
        // deltaData["uid"] = _uid;
        deltaData["count"] = _resourceCount;
        deltaData["type"] = _type.ToString();

        if (deltaData.HasValues)
            _playerData.SendData(this, deltaData);
    }
    #endregion ISendDataObject
}
