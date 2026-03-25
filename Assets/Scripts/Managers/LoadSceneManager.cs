using System;
using Cysharp.Threading.Tasks;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class LoadSceneManager : MonoBehaviour
{
    [SerializeField] private string worldSceneName = "LocalMapOnly";
    [SerializeField] private string combatSceneName = "BattleScene";
    private Scene _currentScene;
    private bool _isLoading = false;

    public event Action<float> OnLoadingProgress;
    public event Action<string> OnLoadingComplete;
    public string CurrentSceneName => _currentScene.name;

    [Inject] private DiContainer _container;
    private UIManager _uiManager;

    [Inject]
    public void Initialize(UIManager uiManager)
    {
        _uiManager = uiManager;
        InitializeScenesAsync().Forget();
    }

    public async UniTask InitializeScenesAsync()
    {
        if (_isLoading) return;

        await UniTask.WaitUntil(() => _uiManager != null);

        _isLoading = true;
        _uiManager.LoadingPanel.Show(OnLoadingProgress, OnLoadingComplete);

        try
        {
            OnLoadingProgress?.Invoke(0.1f);

            if (!SceneManager.GetSceneByName(worldSceneName).isLoaded)
            {
                _currentScene = await LoadSceneAdditiveAsync(worldSceneName);
            }
            else
            {
                _currentScene = SceneManager.GetSceneByName(worldSceneName);
            }

            OnLoadingProgress?.Invoke(1f);
            FileLogger.Log($"Load scene :{worldSceneName}");
            StartCoroutine(Extensions.InvokeWithTime(() => OnLoadingComplete?.Invoke(worldSceneName), 1f));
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
        _uiManager.LoadingPanel.Show(OnLoadingProgress, OnLoadingComplete);

        _currentScene = await LoadSceneAdditiveAsync(combatSceneName);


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

    private async UniTask<Scene> LoadSceneAdditiveAsync(string sceneName, bool ShowLoading = true)
    {
        if (_currentScene.name == sceneName)
            return _currentScene;
            
        _isLoading = true;

        if (ShowLoading)
            _uiManager.LoadingPanel.Show(OnLoadingProgress, OnLoadingComplete);

        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        await op;
        _currentScene = sceneNameж
        return SceneManager.GetSceneByName(sceneName);
    }

    private async UniTask UnloadSceneAsync(Scene scene)
    {
        _currentScene = _uiManager.gameObject.scene;
        if (scene.isLoaded)
        {
            var op = SceneManager.UnloadSceneAsync(scene);
            await op;
        }
    }
}
