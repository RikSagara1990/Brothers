using UnityEngine;
using Zenject;

public class LocalSceneInstaller : MonoInstaller
{
    [SerializeField] private SettlementController _settlementController;
    [SerializeField] private PlayerData _playerData;
    [SerializeField] private MainAnimControllerPool _mainAnimControllerPool;
    [SerializeField] private ManagerTerrainGrid _managerTerrainGrid;
    [SerializeField] private TaskManager _taskManager;
    [SerializeField] private UIManager _uiManager;
    [SerializeField] private InputManager _inputManager;
    [SerializeField] private CameraManager _cameraManager;


    public override void InstallBindings()
    {
        BindIfNotNull(_settlementController);
        BindIfNotNull(_playerData);
        BindIfNotNull(_managerTerrainGrid);
        BindIfNotNull(_mainAnimControllerPool);
        BindIfNotNull(_taskManager);
        BindIfNotNull(_uiManager);
        BindIfNotNull(_inputManager);
        BindIfNotNull(_cameraManager);
    }

    private void BindIfNotNull<T>(T instance) where T : MonoBehaviour
    {
        if (instance != null)
            Container.Bind<T>().FromInstance(instance).AsSingle();
    }
}
