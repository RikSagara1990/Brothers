using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class BattleSceneDependencies : SceneDependencies
{
    [SerializeField] BattleManager _battleManager;

    [Inject]
    public void Construct(BattleManager battleManager)
    {
        _battleManager = battleManager;
        _loadSceneManager.SetSceneDependencies(this);
    }

    public void SetBattle(ManualAttackTask manualAttackTask)
    {
        _battleManager.InitializeBattle(manualAttackTask);
    }
}
