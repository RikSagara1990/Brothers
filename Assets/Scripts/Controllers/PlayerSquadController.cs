using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class PlayerSquadController : SquadController, IUpdatePanelPositionObject
{
    public event Action<Sprite> ChangeStateEvent;
    private PlayerData _playerData;
    private SettlementController _settlementController;
    private SquadPanel _squadPanel;
    private UIManager _uiManager;
    private ManagerTerrainGrid _managerTerrainGrid;
    private TaskManager _taskManager;

    [Inject]
    public void Construct(SettlementController settlementController, PlayerData playerData, UIManager uiManager, ManagerTerrainGrid managerTerrainGrid, TaskManager taskManager)
    {
        _playerData = playerData;
        _settlementController = settlementController;
        _uiManager = uiManager;
        _managerTerrainGrid = managerTerrainGrid;
        _taskManager = taskManager;
    }

    #region CharacterTaskRunner
    public override void RemoveTask(ITask task)
    {
        base.RemoveTask(task);
        if (_settlementController.IsPointInBounds(transform.position) || transform.position == _settlementController.characterBridgehead.transform.position)
        {
            HideView();
            ChangeStateEvent?.Invoke(_uiManager.HomeIcon);
        }
        else
        {
            ChangeStateEvent?.Invoke(_uiManager.OutsideIcon);
        }
    }

    public override Vector3 GetPosition()
    {
        if (_active)
            return transform.position;

        if (IsHaveTask())
            return transform.position;

        else
            return _settlementController.characterBridgehead.transform.position;
    }
    #endregion CharacterTaskRunner

    #region IUpdatePanelPositionObject
    public void Interact()
    {
        if (IsHaveTask())
            RemoveTask(_task);

        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(GetPosition(), _settlementController.characterBridgehead.transform.position, false);
        _taskManager.CreateSquadWalkTask(path, this);
    }

    public bool IsNeedShowPanel()
    {
        return gameObject.activeSelf;
    }

    public Vector3 GetPanelPosition()
    {
        // Debug.LogError($"Squad pos : {transform.position}");
        // Debug.LogError($"Panel pos : {_panelPosition.position}");
        return _panelPosition.position;
    }

    public Sprite GetPanelIcon()
    {
        return _uiManager.HomeIcon;
    }
    public bool IsNeedToUpdatePosition()
    {
        return _isMoving;
    }
    #endregion IUpdatePanelPositionObject

    public override void SetTask(ITask task)
    {
        base.SetTask(task);
        ChangeStateEvent?.Invoke(task.GetIcon());
    }

    public override void OnEnable()
    {
        if (heroes == null || heroes.Count == 0)
        {
            gameObject.SetActive(false);
            FileLogger.LogError($"Can't Initialize SquadController on {this} because missing Heroes");
            return;
        }

        if (!_isInitialized)
            Create(heroes, warriors);
    }

    public override void Create(List<HeroController> heroes, List<List<KeyValuePair<WarriorModel, int>>> warriors = null)
    {
        if (_playerData)
        {
            if (this.heroes.Count != 0)
            {
                foreach (HeroController hero in this.heroes)
                {
                    if (hero != null)
                        hero.squadController = null;
                }
            }

            if (this.warriors.Count != 0)
            {
                foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in this.warriors)
                {
                    foreach (KeyValuePair<WarriorModel, int> warriorCountPair in slotWarriors)
                        _playerData.AddWarriors(warriorCountPair.Key, warriorCountPair.Value);
                }
            }

            if (warriors != null)
            {
                foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in warriors)
                {
                    foreach (KeyValuePair<WarriorModel, int> warriorCountPair in slotWarriors)
                        _playerData.RemoveWarrior(warriorCountPair.Key, warriorCountPair.Value);
                }
            }
        }

        base.Create(heroes, warriors);
        FileLogger.Log($"Create player squad : {GetUID()}");
        SetSquadPanel();
    }

    private void SetSquadPanel()
    {
        if (_squadPanel != null)
            return;

        foreach (SquadPanel squadPanel in _uiManager.SquadPanels)
        {
            if (squadPanel.gameObject.activeSelf == false)
            {
                _squadPanel = squadPanel;
                _squadPanel.Initialize(this);
                return;
            }
        }
    }

    protected override void HideView()
    {
        base.HideView();
        _uiManager.ObjectPanelPool.RemovePanelObject(this);
    }

    protected override void ShowView(Transform positionTr = null)
    {
        Debug.LogError($"Show view , position : {positionTr} ");
        base.ShowView(positionTr);
        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }
}
