using UnityEngine;
using Zenject;

public class ProjectContextInstaller : MonoInstaller
{
    [SerializeField] private GameSettings _gameSettings;
    [SerializeField] private LocalizeConfig _localizeConfig;
    public override void InstallBindings()
    {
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
        Container.BindInterfacesAndSelfTo<DataManager>().AsSingle().NonLazy();
        Container.Bind<ServiceRegistry>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldObjectRegistrationManager>().AsSingle().NonLazy();
    }
}
