using UnityEngine;
using Zenject;

public abstract class BaseSceneInstaller : MonoInstaller
{
    protected void BindCriticalDependencies<T>(T instance) where T : MonoBehaviour
    {
        if (instance != null)
            Container.Bind<T>().FromInstance(instance).AsSingle().NonLazy();
    }

    protected void BindIfNotNull<T>(T instance) where T : MonoBehaviour
    {
        if (instance != null)
            Container.Bind<T>().FromInstance(instance).AsSingle();
    }
}
