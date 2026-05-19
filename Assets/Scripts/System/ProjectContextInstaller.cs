using UnityEngine;
using Zenject;

public class ProjectContextInstaller : MonoInstaller
{
    [SerializeField] private GameSettings _gameSettings;
    [SerializeField] private LocalizeConfig _localizeConfig;
    //[SerializeField] private GameObject _playerData;
    //[SerializeField] private GameObject _taskManager;
    //[SerializeField] private GameObject _mainAnimControllerPool;
    //[SerializeField] private GameObject _managerTerrainGrid;
    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<DataManager>().AsSingle().NonLazy();
        if (_localizeConfig != null)
        {
            Container.Bind<LocalizeConfig>()
                     .FromInstance(_localizeConfig)
                     .AsSingle();
        }
        Container.Bind<LocalizeManager>().AsSingle().NonLazy();
        if (_gameSettings != null)
        {
            Container.Bind<GameSettings>()
                     .FromInstance(_gameSettings)
                     .AsSingle();
        }
        Container.Bind<ServiceRegistry>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldObjectRegistrationManager>().AsSingle().NonLazy();
        //Container.Bind<TaskManager>().FromComponentInNewPrefab(_taskManager).AsSingle().NonLazy();
        //Container.Bind<PlayerData>().FromComponentInNewPrefab(_playerData).AsSingle().NonLazy();

        //need UIManager
        //Container.BindInterfacesAndSelfTo<LoadSceneManager>().AsSingle().NonLazy();
        //Container.Bind<ManagerTerrainGrid>().FromComponentInNewPrefab(_managerTerrainGrid).AsSingle().NonLazy();

    }
}
