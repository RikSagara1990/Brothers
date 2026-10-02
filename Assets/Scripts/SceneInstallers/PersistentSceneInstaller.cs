using UnityEngine;

[DefaultExecutionOrder(-100)]
public class PersistentSceneInstaller : BaseSceneInstaller
{
    //[SerializeField] private PlayerData _playerData;
    [SerializeField] private TaskManager _taskManager;
    [SerializeField] private UIManager _uiManager;
    [SerializeField] private AudioManager _audioManager;
    [SerializeField] private InputManager _inputManager;
    [SerializeField] private CameraManager _cameraManager;
    [SerializeField] private LoadSceneManager _loadSceneManager;
    [SerializeField] private ManagerTerrainGrid _managerTerrainGrid;
    [SerializeField] private MainControllerPool _mainAnimControllerPool;
    //[SerializeField] private WorldObjectRegistrationManager _worldObjectRegistrationManager;


    public override void InstallBindings()
    {
        DontDestroyOnLoad(transform.parent.gameObject);
        Container.BindInterfacesAndSelfTo<PlayerData>().AsSingle().NonLazy();
        BindCriticalDependencies(_managerTerrainGrid);
        BindCriticalDependencies(_cameraManager);
        BindCriticalDependencies(_audioManager);
        BindCriticalDependencies(_uiManager);
        BindCriticalDependencies(_taskManager);
        BindCriticalDependencies(_mainAnimControllerPool);
        BindIfNotNull(_inputManager);
        Container.BindInterfacesAndSelfTo<QuestManager>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<LoadSceneManager>()
        .FromInstance(_loadSceneManager)
        .AsSingle()
        .NonLazy();
        //BindIfNotNull(_questManager);
        //BindCriticalDependencies(_worldObjectRegistrationManager);
    }
}
