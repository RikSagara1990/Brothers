using UnityEngine;

public class BattleSceneInstaller : BaseSceneInstaller
{
    [SerializeField] private BattleUiManager _battleUiManager;
    [SerializeField] private BattleManager _battleManager;

    public override void InstallBindings()
    {
        BindCriticalDependencies(_battleUiManager);
        BindCriticalDependencies(_battleManager);
    }
}
