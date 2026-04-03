using System;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class LoadSceneManager : MonoBehaviour, IInitializable
{
    private string _worldSceneName = "LocalMapOnly";
    private string _combatSceneName = "BattleScene";
    private string _persistentSceneName = "PersistentScene";
    private Scene _currentScene;
    private bool _isLoading = false;
    private SceneDependencies _sceneDependencies;

    public event Action<float> OnLoadingProgress;
    public event Action<string> OnLoadingComplete;
    public event Action StartedUnloadScene;
    public string CurrentSceneName => _currentScene.name;

    [Inject] private ZenjectSceneLoader _sceneLoader;
    [Inject] private UIManager _uiManager;
    [Inject] private ManagerTerrainGrid _managerTerrainGrid;

    public void Initialize()
    {
        LoadWorldScene().Forget();
    }

    public async UniTask LoadWorldScene()
    {
        if (_isLoading) return;

        await UniTask.WaitUntil(() => _uiManager != null);
        _isLoading = true;

        try
        {
            if (!SceneManager.GetSceneByName(_worldSceneName).isLoaded)
                await LoadSceneAdditiveAsync(_worldSceneName);

            _currentScene = SceneManager.GetSceneByName(_worldSceneName);
        }
        finally
        {
            _isLoading = false;
        }
    }

    public async UniTask StartCombatAsync(ManualAttackTask manualAttackTask)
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

        FileLogger.Log($"Start loading scene: {sceneName}");
        _sceneDependencies = null;
        _isLoading = true;

        if (ShowLoading)
            _uiManager.LoadingPanel.Show();

        await UnloadSceneAsync(_currentScene);
        OnLoadingProgress?.Invoke(0.1f);
        await _managerTerrainGrid.LoadRuntimeNodes(_worldSceneName, false);
        OnLoadingProgress?.Invoke(0.2f);
        var op = _sceneLoader.LoadSceneAsync(_worldSceneName, LoadSceneMode.Additive, null, LoadSceneRelationship.Child);
        await op.ToUniTask();
        OnLoadingProgress?.Invoke(0.3f);
        await UniTask.WaitWhile(() => _sceneDependencies == null);
        _sceneDependencies.OnLoadingProgress += progress =>
        {
            float totalProgress = 0.3f + (progress * 0.7f);
            OnLoadingProgress?.Invoke(totalProgress);
        };
        await _sceneDependencies.Initialize();
        OnLoadingProgress?.Invoke(1f);
        
        _currentScene = SceneManager.GetSceneByName(sceneName);
        OnLoadingComplete?.Invoke(_worldSceneName);
        FileLogger.Log($"Finish loading scene: {sceneName}");
    }

    public void SetSceneDependencies(SceneDependencies sceneDependencies)
    {
        _sceneDependencies = sceneDependencies;
    }

    private async UniTask UnloadSceneAsync(Scene scene)
    {
        if (scene == _uiManager.gameObject.scene || scene.name == _persistentSceneName)
            return;

        FileLogger.Log($"Start unloading scene: {scene.name}");
        _currentScene = _uiManager.gameObject.scene;
        StartedUnloadScene?.Invoke();
        if (scene.isLoaded)
        {
            var op = SceneManager.UnloadSceneAsync(scene);
            await op;
        }
        FileLogger.Log($"Finish unloading scene: {scene.name}");
    }
}
