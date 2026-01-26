using UnityEngine;
using Zenject;

[DefaultExecutionOrder(-100)]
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
        BindCriticalDependencies(_managerTerrainGrid);
        BindCriticalDependencies(_settlementController);
        BindCriticalDependencies(_cameraManager);
        BindCriticalDependencies(_uiManager);
        BindCriticalDependencies(_taskManager);
        BindCriticalDependencies(_playerData);
        BindCriticalDependencies(_mainAnimControllerPool);
        BindIfNotNull(_inputManager);
        BindCriticalDependencies(_worldObjectRegistrationManager);
        BindIfNotNull(_questManager);
    }

    private void BindCriticalDependencies<T>(T instance) where T : MonoBehaviour
    {
        if (instance != null)
            Container.Bind<T>().FromInstance(instance).AsSingle().NonLazy();
    }

    private void BindIfNotNull<T>(T instance) where T : MonoBehaviour
    {
        if (instance != null)
            Container.Bind<T>().FromInstance(instance).AsSingle();
    }
}
