using GoldenBoy.FileLogger;
using Zenject;

public class ProjectContextInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.Bind<PlayerData>().AsSingle().NonLazy();
        Container.BindInterfacesTo<FileLogger>().AsSingle().NonLazy();
    }
}
