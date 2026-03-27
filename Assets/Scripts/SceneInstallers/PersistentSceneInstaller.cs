using UnityEngine;

[DefaultExecutionOrder(-100)]
public class PersistentSceneInstaller : BaseSceneInstaller
{
    [SerializeField] private PlayerData _playerData;
    [SerializeField] private TaskManager _taskManager;
    [SerializeField] private UIManager _uiManager;
    [SerializeField] private InputManager _inputManager;
    [SerializeField] private CameraManager _cameraManager;
    //[SerializeField] private QuestManager _questManager;
    //[SerializeField] private LoadSceneManager _loadSceneManager;
    [SerializeField] private ManagerTerrainGrid _managerTerrainGrid;
    [SerializeField] private MainAnimControllerPool _mainAnimControllerPool;
    //[SerializeField] private WorldObjectRegistrationManager _worldObjectRegistrationManager;


    public override void InstallBindings()
    {
        DontDestroyOnLoad(transform.parent.gameObject);
        BindCriticalDependencies(_managerTerrainGrid);
        BindCriticalDependencies(_cameraManager);
        BindCriticalDependencies(_uiManager);
        Container.BindInterfacesAndSelfTo<LoadSceneManager>().AsSingle().NonLazy();
        BindCriticalDependencies(_taskManager);
        BindCriticalDependencies(_playerData);
        BindCriticalDependencies(_mainAnimControllerPool);
        BindIfNotNull(_inputManager);
        Container.BindInterfacesAndSelfTo<QuestManager>().AsSingle().NonLazy();
        //BindIfNotNull(_questManager);
        //BindCriticalDependencies(_worldObjectRegistrationManager);
    }

    protected override void BindCriticalDependencies<T>(T instance)
    {
        base.BindCriticalDependencies(instance);
    }

    protected override void BindIfNotNull<T>(T instance)
    {
        base.BindIfNotNull(instance);
    }
}
