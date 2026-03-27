using System;
using Cysharp.Threading.Tasks;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class LoadSceneManager : IInitializable
{
    private string _worldSceneName = "LocalMapOnly";
    private string _combatSceneName = "BattleScene";
    private string _persistentSceneName = "PersistentScene";
    private Scene _currentScene;
    private bool _isLoading = false;

    public event Action<float> OnLoadingProgress;
    public event Action<string> OnLoadingComplete;
    public string CurrentSceneName => _currentScene.name;

    [Inject] private DiContainer _container;
    private UIManager _uiManager;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }

    public void Initialize()
    {
        InitializeScenesAsync().Forget();
    }

    public async UniTask InitializeScenesAsync()
    {
        if (_isLoading) return;

        await UniTask.WaitUntil(() => _uiManager != null);

        _isLoading = true;

        try
        {
            OnLoadingProgress?.Invoke(0.1f);

            if (!SceneManager.GetSceneByName(_worldSceneName).isLoaded)
            {
                await LoadSceneAdditiveAsync(_worldSceneName);
            }
            else
            {
                _currentScene = SceneManager.GetSceneByName(_worldSceneName);
            }

            OnLoadingProgress?.Invoke(1f);
            FileLogger.Log($"Load scene :{_worldSceneName}");
        }
        finally
        {
            _isLoading = false;
        }
    }

    public async UniTask StartCombatAsync(SquadController attackSquad, SquadController deffendSquad)
    {
        await UnloadSceneAsync(_currentScene);

        _isLoading = true;

        await LoadSceneAdditiveAsync(_combatSceneName);


        // Создаём боевой контекст через фабрику
        // var combatContext = FindObjectOfType<CombatContext>();
        // combatContext.Initialize(args);
    }

    // public async UniTask EndCombatAsync(CombatResult result)
    // {
    //     // Выгружаем сцену боя
    //     await UnloadSceneAsync(_combatScene);

    //     // Возвращаем мир
    //     _worldScene = await LoadSceneAdditiveAsync(worldSceneName);

    //     // Обрабатываем результат боя
    //     var worldManager = Container.Resolve<WorldManager>();
    //     worldManager.OnCombatEnded(result);
    // }

    private async UniTask LoadSceneAdditiveAsync(string sceneName, bool ShowLoading = true)
    {
        if (_currentScene.name == sceneName)
            return;

        _isLoading = true;

        if (ShowLoading)
            _uiManager.LoadingPanel.Show(OnLoadingProgress, OnLoadingComplete);

        await UnloadSceneAsync(_currentScene);
        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        await op;
        _uiManager.StartCoroutine(Extensions.InvokeWithTime(() => OnLoadingComplete?.Invoke(_worldSceneName), 1f));
        _currentScene = SceneManager.GetSceneByName(sceneName); ;
    }

    private async UniTask UnloadSceneAsync(Scene scene)
    {
        if (scene == _uiManager.gameObject.scene || scene.name == _persistentSceneName)
            return;
            
        _currentScene = _uiManager.gameObject.scene;
        if (scene.isLoaded)
        {
            var op = SceneManager.UnloadSceneAsync(scene);
            await op;
        }
    }
}
