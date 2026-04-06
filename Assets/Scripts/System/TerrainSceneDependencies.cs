using Cysharp.Threading.Tasks;
using Zenject;

public class TerrainSceneDependencies : SceneDependencies
{
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid)
    {
        _managerTerrainGrid = managerTerrainGrid;
    }

    public override async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        
        await base.Initialize();
    }
}
