using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class PlayerSquadController : SquadController
{
    public event Action<Sprite> ChangeStateEvent;
    private PlayerData _playerData;
    private SettlementController _settlementController;
    private SquadPanel _squadPanel;
    private UIManager _uiManager;

    [Inject]
    public void Construct(SettlementController settlementController, PlayerData playerData, UIManager uiManager)
    {
        _playerData = playerData;
        _settlementController = settlementController;
        _uiManager = uiManager;
    }

    #region CharacterTaskRunner
    public override void RemoveTask(ITask task)
    {
        base.RemoveTask(task);
        if (_settlementController.IsPointInBounds(transform.position))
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
        Debug.LogError("create player squad");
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
}
