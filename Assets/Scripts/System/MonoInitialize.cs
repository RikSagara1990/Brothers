using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

public abstract class MonoInitialize : MonoBehaviour, IInitializeObject
{
    protected LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(LoadSceneManager loadSceneManager)
    {
        _loadSceneManager = loadSceneManager;
        SubscribeDependency().Forget();
    }
    public async UniTask SubscribeDependency()
    {
        await UniTask.WaitWhile(() => _loadSceneManager.GetSceneDependencies() == null);
        SceneDependencies sceneDependencies = _loadSceneManager.GetSceneDependencies();
        sceneDependencies.AddDependency(this);
    }
    public abstract UniTask Initialize();
}
