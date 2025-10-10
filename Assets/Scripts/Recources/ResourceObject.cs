using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using Zenject;

public class ResourceObject : CustomOccupieNode, IInteractableObject, ITimerPanelObject
{
    [SerializeField] ResourcesEnum _type;
    [SerializeField] Transform _workerPosition;
    private ResourceSpawnModel _model;
    private ManagerTerrainGrid.RuntimeNodeData _runtimeNode;
    private PlayerData _playerData;
    private ResourceTask _resourceTask = null;
    private TaskManager _taskManager;
    private ManagerTerrainGrid _managerTerrainGrid;
    private UIManager _uiManager;
    public string UID => $"{_model.UID}({transform.position})";
    public int MiningTime => _model.MiningTime;
    public ResourcesEnum Type => _type;
    public int ResourceCount => _model.Count;


    [Inject]
    public void Construct(PlayerData playerData, ManagerTerrainGrid managerTerrainGrid, TaskManager taskManager, UIManager uiManager)
    {
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _taskManager = taskManager;
        _uiManager = uiManager;
    }

    public void Initialize(ResourceSpawnModel model)
    {
        _model = model;
        _runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(transform.position);
        Debug.Log($"Set ObjectOnNode {gameObject.name} on node {_runtimeNode.TerrainNode.WorldPosition}");
        _runtimeNode.ObjectOnNode = this;
        gameObject.SetActive(true);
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
        gameObject.SetActive(false);
        _model = null;
        _uiManager.ObjectPanelPool.RemovePanelObject(this);
    }

    public bool IsExtracted()
    {
        return _model == null && !gameObject.activeSelf;
    }


    #region IInteractableObject
    public void Interact()
    {
        Debug.Log($"Interact ObjectOnNode {gameObject.name}");
        if (_resourceTask != null)
            return;

        WorkerController workerController = _playerData.GetFreeWorker();
        if (workerController == null)
        {
            Debug.Log($"You haven't free workers");
            return;
        }

        Vector3 startPos = workerController.GetPosition();
        Vector3 toPos = _workerPosition ? _workerPosition.transform.position : transform.position;
        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(startPos, toPos, true);
        if (path == null)
        {
            Debug.Log($"You can't go to {gameObject.name}");
        }

        _resourceTask = _taskManager.CreateResourceTask(path, workerController, this);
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
        return transform.position;
    }
    public bool IsNeedToUpdate()
    {
        return _resourceTask.IsMining();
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

    public void GetInitializeValue(out Sprite icon, out string countStr)
    {
        icon = _uiManager.GetResourceSprite(Type);
        countStr = ResourceCount.ToCompactString();
    }
    #endregion

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (_resourceTask == null || _resourceTask.toPath == null || _resourceTask.toPath.Path.Count < 2)
            return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < _resourceTask.toPath.Path.Count - 1; i++)
        {
            Gizmos.DrawLine(_resourceTask.toPath.Path[i] + Vector3.up * 0.1f, _resourceTask.toPath.Path[i + 1] + Vector3.up * 0.1f);
        }

        Gizmos.color = Color.yellow;
        foreach (Vector3 point in _resourceTask.toPath.Path)
        {
            Gizmos.DrawSphere(point + Vector3.up * 0.1f, 0.2f);
        }
    }
#endif
}
