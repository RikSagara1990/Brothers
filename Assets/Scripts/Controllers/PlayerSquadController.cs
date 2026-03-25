using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class PlayerSquadController : SquadController
{
    public event Action<Sprite> ChangeStateEvent;
    public override bool IsPlayerSquad => true;
    private SettlementController _settlementController;
    private SquadPanel _squadPanel;
    private ManagerTerrainGrid _managerTerrainGrid;
    private TaskManager _taskManager;
    private CharacterBridgehead _characterBridgehead;
    private bool _isOnBridgehead = true;

    [Inject]
    public void Construct(SettlementController settlementController, ManagerTerrainGrid managerTerrainGrid, TaskManager taskManager)
    {
        _settlementController = settlementController;
        _characterBridgehead = _settlementController.characterBridgehead;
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

    #region ISelectableObject

    public override List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        List<SelectablePanelButtonData> buttonDatas = new();
        if (_task == null || _task.GetNameUid() != "SquadReturn")
        {
            buttonDatas.Add(new SelectablePanelButtonData
            {
                Icon = _uiManager.OutsideIcon,
                Action = ToReturn
            });
        }
        return buttonDatas;
    }

    #endregion ISelectableObject

    public override void SetTask(ITask task)
    {
        base.SetTask(task);
        ChangeStateEvent?.Invoke(task.GetIcon());
    }

    public override void Create(Dictionary<int, CharacterBaseController> slotsCharactersPair)
    {
        base.Create(slotsCharactersPair);
        FileLogger.Log($"Create player squad : {GetUID()}", gameObject);
        SetSquadPanel();
    }

    public override void UpdateSquad()
    {
        base.UpdateSquad();
        if (_squadPanel == null)
            SetSquadPanel();
        else
            _squadPanel.UpdateHeroIcons();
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

    public override void HideView()
    {
        base.HideView();

        if (_isOnBridgehead)
        {
            foreach (CharacterBaseController character in SlotsCharacters.Values)
            {
                _characterBridgehead.SetCharacter(character);
            }
        }
    }

    public override void ShowView(Transform positionTr = null)
    {
        if (_isOnBridgehead)
        {
            foreach (KeyValuePair<int, CharacterBaseController> slotCharacter in SlotsCharacters)
            {
                _characterBridgehead.RemoveCharacter(slotCharacter.Value);
                slotCharacter.Value.SetSquad(slotCharacter.Key, this);
            }

            _isOnBridgehead = false;
        }

        base.ShowView(positionTr);
    }

    private void ToReturn()
    {
        if (IsHaveTask() && _task.GetNameUid() == "SquadReturn")
            return;

        if (IsHaveTask())
            RemoveTask(_task);

        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(GetPosition(), _characterBridgehead.transform.position, false);
        _taskManager.CreateSquadReturnTask(path, this);
        StartCoroutine(Extensions.InvokeWithPause(() => _uiManager.ObjectPanelPool.RemovePanelObject(this)));
    }
}
