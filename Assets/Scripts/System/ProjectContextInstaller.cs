using UnityEngine;
using Zenject;

public class ProjectContextInstaller : MonoInstaller
{
    [SerializeField] private GameSettings _gameSettings;
    public override void InstallBindings()
    {
        Container.Bind<PlayerData>().AsSingle().NonLazy();
        if (_gameSettings != null)
        {
            Container.Bind<GameSettings>()
                     .FromInstance(_gameSettings)
                     .AsSingle();
        }
    }
}
