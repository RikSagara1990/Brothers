using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class EnemySquadControllerer : SquadController
{
    [Serializable]
    class HeroValue
    {
        public HeroModel HeroModel;
        public int Level;
    }
    [Serializable]
    class WarriorValue
    {
        public WarriorModel WarriorModel;
        public int Count;
    }
    [SerializeField] private List<HeroValue> heroValues;
    [SerializeField] private List<List<WarriorValue>> warriorValues = new(3);

    private GameSettings _gameSettings;

    [Inject]
    public void Construct(GameSettings gameSettings)
    {
        _gameSettings = gameSettings;
    }

    public override void OnEnable()
    {
        if (heroValues.Count == 0 && warriorValues.Count == 0)
        {
            HideView();
            gameObject.SetActive(false);
            return;
        }

        List<HeroController> heroes = new();
        foreach (HeroValue heroValue in heroValues)
        {
            HeroController heroController = new(mainAnimControllerPool: null, heroValue.HeroModel, settlementController: null, _gameSettings);
            heroes.Add(heroController);
        }
        List<List<KeyValuePair<WarriorModel, int>>> warriors = new(3);
        for (int i = 0; i < warriorValues.Count; i++)
        {
            if (warriors[i] == null)
                warriors[i] = new();
            foreach (WarriorValue warriorValue in warriorValues[i])
            {
                KeyValuePair<WarriorModel, int> warriorCountPair = new(warriorValue.WarriorModel, warriorValue.Count);
                warriors[i].Add(warriorCountPair);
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
                Icon = _uiManager.GetActionSprite(ActionType.Fight),
                Action = ()=> _uiManager.ActionPanel.Show(this)
            });
        }
        return buttonDatas;
    }
}
