using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class EnemySquadControllerer : SquadController
{
    [SerializeField] private List<SlotValue> slotsValue = new(3);
    private GameSettings _gameSettings;
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(GameSettings gameSettings, ManagerTerrainGrid managerTerrainGrid)
    {
        _gameSettings = gameSettings;
        _managerTerrainGrid = managerTerrainGrid;
    }

    public override void OnEnable()
    {
        transform.position = _managerTerrainGrid.Vector3ToTerrainPos(transform.position);
        
        if (slotsValue.Count == 0)
        {
            HideView();
            gameObject.SetActive(false);
            return;
        }

        List<HeroController> heroes = new(3);
        List<List<KeyValuePair<WarriorModel, int>>> warriors = new(3);
        for (int i = 0; i < 3; i++)
        {
            warriors.Add(new List<KeyValuePair<WarriorModel, int>>());
            heroes.Add(null);
        }

        for (int i = 0; i < slotsValue.Count; i++)
        {
            if (slotsValue[i].heroValue.HeroModel != null && slotsValue[i].heroValue.Level != 0)
            {
                HeroController heroController = new(mainAnimControllerPool: null, slotsValue[i].heroValue.HeroModel, settlementController: null, _gameSettings);
                heroes[i] = heroController;
            }

            warriors[i] = new();
            for (int x = 0; x < slotsValue[i].warriorValues.Count; x++)
            {
                foreach (WarriorValue warriorValue in slotsValue[i].warriorValues)
                {
                    KeyValuePair<WarriorModel, int> warriorCountPair = new(warriorValue.WarriorModel, warriorValue.Count);
                    warriors[i].Add(warriorCountPair);
                }
            }
        }

        Create(heroes, warriors);
        base.OnEnable();
    }

    public override List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        List<SelectablePanelButtonData> buttonDatas = new();
        if (_task == null || _task.GetNameUid() != "SquadReturn")
        {
            buttonDatas.Add(new SelectablePanelButtonData
            {
                Icon = _uiManager.GetActionSprite(ActionType.Attack),
                Action = () => _uiManager.ActionPanel.Show(this)
            });
        }
        return buttonDatas;
    }
}
