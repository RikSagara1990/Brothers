using UnityEngine;
using Zenject;

public class LocalSceneInstaller : MonoInstaller
{
    [SerializeField] private LocalPlayerViewCharacterPool _characterPool;
    [SerializeField] private ManagerTerrainGrid _managerTerrainGrid;
    [SerializeField] private TaskManager _taskManager;
    [SerializeField] private UIManager _uiManager;
    [SerializeField] private InputManager _inputManager;
    [SerializeField] private CameraManager _cameraManager;
    [SerializeField] private BuildingViewManager _buildingViewManager;


    public override void InstallBindings()
    {
        if (_managerTerrainGrid != null)
        {
            Container.Bind<ManagerTerrainGrid>()
          .FromInstance(_managerTerrainGrid)
          .AsSingle();
        }
        if (_characterPool != null)
        {
            Container.Bind<LocalPlayerViewCharacterPool>()
                     .FromInstance(_characterPool)
                     .AsSingle();
        }
        if (_taskManager != null)
        {
            Container.Bind<TaskManager>()
                     .FromInstance(_taskManager)
                     .AsSingle();
        }
        if (_uiManager != null)
        {
            Container.Bind<UIManager>()
                     .FromInstance(_uiManager)
                     .AsSingle();
        }
        if (_inputManager != null)
        {
            Container.Bind<InputManager>()
                     .FromInstance(_inputManager)
                     .AsSingle();
        }

        if (_cameraManager != null)
        {
            Container.Bind<CameraManager>()
                     .FromInstance(_cameraManager)
                     .AsSingle();
        }

        if (_buildingViewManager != null)
        {
            Container.Bind<BuildingViewManager>()
                     .FromInstance(_buildingViewManager)
                     .AsSingle();
        }
    }
}
