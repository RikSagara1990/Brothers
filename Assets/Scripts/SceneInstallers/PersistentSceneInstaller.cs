using UnityEngine;

[DefaultExecutionOrder(-100)]
public class PersistentSceneInstaller : BaseSceneInstaller
{
    [SerializeField] private PlayerData _playerData;
    [SerializeField] private TaskManager _taskManager;
    [SerializeField] private UIManager _uiManager;
    [SerializeField] private InputManager _inputManager;
    [SerializeField] private CameraManager _cameraManager;
    [SerializeField] private QuestManager _questManager;
    [SerializeField] private LoadSceneManager _loadSceneManager;


    public override void InstallBindings()
    {
        BindCriticalDependencies(_loadSceneManager);
        BindCriticalDependencies(_cameraManager);
        BindCriticalDependencies(_uiManager);
        BindCriticalDependencies(_taskManager);
        BindCriticalDependencies(_playerData);
        BindIfNotNull(_inputManager);
        BindIfNotNull(_questManager);
    }
}
