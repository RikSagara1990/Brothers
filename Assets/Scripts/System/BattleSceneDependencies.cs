using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class BattleSceneDependencies : SceneDependencies
{
    [SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad1;
    [SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad2;
    [SerializeField] BattleManager _battleManager;
    [SerializeField] BattleUiManager _battleUiManager;

    [Inject]
    public void Construct(BattleManager battleManager)
    {
        _battleManager = battleManager;
    }

    public void SetBattle(ManualAttackTask manualAttackTask)
    {
        SquadController squad1 = Random.Range(0, 1) == 0 ? manualAttackTask.playerSquad : manualAttackTask.enemySquad;
        SetCharacterAnimControllers(squad1, _characterAnimControllersSquad1);
        SetCharacterAnimControllers(squad1 == manualAttackTask.playerSquad ? manualAttackTask.enemySquad : manualAttackTask.playerSquad, _characterAnimControllersSquad2);
        _battleManager.StartBattle(manualAttackTask);
    }

    private void SetCharacterAnimControllers(SquadController squad, List<BattleCharacterAnimation> animControllers)
    {
        for (int i = 0; i < animControllers.Count; i++)
        {
            if (squad.SlotsCharacters.ContainsKey(i))
            {
                animControllers[i].Initialize(squad.SlotsCharacters[i].CharacterModel, squad.SlotsCharacters[i]);
                squad.SlotsCharacters[i].CharacterAnimController = animControllers[i];
                _battleUiManager.InitializeCharacterBattlePanels(squad.SlotsCharacters[i]);
            }
            else
            {
                animControllers[i].Disable();
            }
        }
    }
}
