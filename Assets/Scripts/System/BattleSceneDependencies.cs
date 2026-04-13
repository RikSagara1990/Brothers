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
        _battleManager.InitializeBattle(manualAttackTask);
    }
}
