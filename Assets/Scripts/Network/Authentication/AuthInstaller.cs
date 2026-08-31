using UnityEngine;
using Zenject;

public class AuthInstaller : MonoInstaller
{
    [SerializeField] private NakamaSettings _serverSettings;
    public override void InstallBindings()
    {
        Container.BindInstance(_serverSettings).AsSingle();

        Container.Bind<ClientManager>().AsSingle();
        Container.Bind<AuthManager>().AsSingle();
        Container.Bind<NakamaAuthService>().AsSingle();

        Container.Bind<IAuthProvider>().To<DeviceAuthProvider>().AsSingle();
        Container.Bind<IAuthProvider>().To<GooglePlayGamesAuthProvider>().AsSingle();
        Container.Bind<IAuthProvider>().To<EmailAuthProvider>().AsSingle();
    }
}

