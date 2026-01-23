using UnityEngine;
using Zenject;

public class LocalSceneInstaller : MonoInstaller
{
    [SerializeField] private ManagerTerrainGrid _managerTerrainGrid;
    [SerializeField] private SettlementController _settlementController;
    [SerializeField] private PlayerData _playerData;
    [SerializeField] private MainAnimControllerPool _mainAnimControllerPool;
    [SerializeField] private TaskManager _taskManager;
    [SerializeField] private UIManager _uiManager;
    [SerializeField] private InputManager _inputManager;
    [SerializeField] private CameraManager _cameraManager;
    [SerializeField] private QuestManager _questManager;
    [SerializeField] private WorldObjectRegistrationManager _worldObjectRegistrationManager;


    public override void InstallBindings()
    {
        if (_managerTerrainGrid != null)
        {
            Container.Bind<ManagerTerrainGrid>()
                .FromInstance(_managerTerrainGrid)
                .AsSingle()
                .NonLazy();
        }
        BindIfNotNull(_settlementController);
        BindIfNotNull(_cameraManager);
        BindIfNotNull(_uiManager);
        BindIfNotNull(_taskManager);
        BindIfNotNull(_playerData);
        BindIfNotNull(_mainAnimControllerPool);
        BindIfNotNull(_inputManager);
        BindIfNotNull(_worldObjectRegistrationManager);
        BindIfNotNull(_questManager);
    }

    private void BindIfNotNull<T>(T instance) where T : MonoBehaviour
    {
        if (instance != null)
            Container.Bind<T>().FromInstance(instance).AsSingle();
    }
}
