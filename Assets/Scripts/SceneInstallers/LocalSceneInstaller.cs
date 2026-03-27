using UnityEngine;

[DefaultExecutionOrder(-100)]
public class LocalSceneInstaller : BaseSceneInstaller
{
    [SerializeField] private SettlementController _settlementController;

    public override void InstallBindings()
    {
        BindCriticalDependencies(_settlementController);
    }
}
