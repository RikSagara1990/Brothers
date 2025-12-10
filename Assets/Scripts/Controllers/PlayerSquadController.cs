using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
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
    private CharacterBridgehead _characterBridgehead;
    private bool _isOnBridgehead = true;

    [Inject]
    public void Construct(SettlementController settlementController, PlayerData playerData, UIManager uiManager, ManagerTerrainGrid managerTerrainGrid, TaskManager taskManager)
    {
        _playerData = playerData;
        _settlementController = settlementController;
        _characterBridgehead = _settlementController.characterBridgehead;
        _uiManager = uiManager;
        _managerTerrainGrid = managerTerrainGrid;
        _taskManager = taskManager;
        transform.position = _characterBridgehead.transform.position;
    }

    #region CharacterTaskRunner
    public override void RemoveTask(ITask task)
    {
        base.RemoveTask(task);
        ChangeStateEvent?.Invoke(_uiManager.OutsideIcon);
    }

    public override Vector3 GetPosition()
    {
        if (_active)
            return transform.position;

        if (IsHaveTask())
            return transform.position;

        else
            return _characterBridgehead.transform.position;
    }
    #endregion CharacterTaskRunner

    #region IUpdatePanelPositionObject
    public void Interact()
    {
        if (IsHaveTask() && _task.GetNameUid() == "SquadReturn")
            return;

        if (IsHaveTask())
            RemoveTask(_task);

        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(GetPosition(), _characterBridgehead.transform.position, false);
        _taskManager.CreateSquadReturnTask(path, this);
        StartCoroutine(Extensions.InvokeWithPause(() => _uiManager.ObjectPanelPool.RemovePanelObject(this)));
    }

    public bool IsNeedShowPanel()
    {
        return gameObject.activeSelf;
    }

    public Vector3 GetPanelPosition()
    {
        return _panelPosition.position;
    }

    public Sprite GetPanelIcon()
    {
        if (!IsHaveTask())
            return _uiManager.SquadReturnIcon;

        if (_task.GetNameUid() == "SquadReturn")
            return _uiManager.OutsideIcon;

        return _uiManager.SquadReturnIcon;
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
            Create(heroes, slotsWarriors);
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

            if (this.slotsWarriors.Count != 0)
            {
                foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in this.slotsWarriors)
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

    public void SetOnBridgehead()
    {
        _isOnBridgehead = true;
        HideView();
        ChangeStateEvent?.Invoke(_uiManager.HomeIcon);
    }

    protected override void HideView()
    {
        base.HideView();
        _uiManager.ObjectPanelPool.RemovePanelObject(this);

        if (_isOnBridgehead)
        {
            foreach (HeroController hero in heroes)
            {
                if (hero != null)
                    _characterBridgehead.SetHeroes(hero);
            }


            foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in slotsWarriors)
            {
                foreach (KeyValuePair<WarriorModel, int> warriors in slotWarriors)
                    _characterBridgehead.SetWarriors(warriors);
            }
        }
    }

    protected override void ShowView(Transform positionTr = null)
    {
        if (_isOnBridgehead)
        {
            foreach (HeroController hero in heroes)
            {
                if (hero != null)
                    _characterBridgehead.RemoveHeroes(hero);
            }

            foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in slotsWarriors)
            {
                foreach (KeyValuePair<WarriorModel, int> warriorCountPair in slotWarriors)
                    _characterBridgehead.RemoveCharacter(warriorCountPair);
            }

            _isOnBridgehead = false;
        }

        base.ShowView(positionTr);
        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }
}
