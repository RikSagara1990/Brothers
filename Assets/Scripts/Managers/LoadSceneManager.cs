using System;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class LoadSceneManager : MonoBehaviour, IInitializable
{
    public bool IsLoading = false;
    public event Action<float> OnLoadingProgress;
    public event Action<string> OnLoadingComplete;
    public event Action<string> StartedUnloadScene;
    public string CurrentSceneName => _currentScene.name;

    private string _worldSceneName = "LocalMapOnly";
    private string _combatSceneName = "BattleScene";
    private string _persistentSceneName = "PersistentScene";
    private Scene _currentScene;
    private SceneDependencies _sceneDependencies;
    private BattleSceneDependencies _battleSceneDependencies;
    private ManualAttackTask _loadedTask;

    [Inject] private ZenjectSceneLoader _sceneLoader;
    [Inject] private UIManager _uiManager;
    [Inject] private ManagerTerrainGrid _managerTerrainGrid;

    public void Initialize()
    {
        LoadBaseScenes().Forget();
    }

    public async UniTask LoadBaseScenes()
    {
        _currentScene = SceneManager.GetActiveScene();
        await UniTask.WaitUntil(() => _uiManager != null);
        await UniTask.WaitWhile(() => _sceneDependencies == null);

        _uiManager.LoadingPanel.Show();
        await _sceneDependencies.Initialize();

        OnLoadingProgress?.Invoke(0.1f);
        LoadWorldScene().Forget();
    }

    public async UniTask LoadWorldScene()
    {
        if (IsLoading) return;

        await UniTask.WaitUntil(() => _uiManager != null);


        if (!SceneManager.GetSceneByName(_worldSceneName).isLoaded)
            await LoadSceneAdditiveAsync(_worldSceneName);

        _loadedTask = null;
    }

    public bool IsCurrentLoadTask(ITask task)
    {
        return _loadedTask == task;
    }

    public async UniTask StartCombatAsync(ManualAttackTask manualAttackTask)
    {
        if (_currentScene.name == _combatSceneName)
            return;

        _loadedTask = manualAttackTask;
        FileLogger.Log($"Start loading scene: {_combatSceneName}", gameObject);
        _sceneDependencies = null;
        _battleSceneDependencies = null;
        IsLoading = true;

        _uiManager.LoadingPanel.Show();
        DontDestroyOnLoad(manualAttackTask.enemySquad);

        if (_currentScene.isLoaded && _currentScene.name != _persistentSceneName)
            await UnloadSceneAsync(_currentScene);

        OnLoadingProgress?.Invoke(0.2f);

        var op = _sceneLoader.LoadSceneAsync(_combatSceneName, LoadSceneMode.Additive, null, LoadSceneRelationship.Child);
        await op.ToUniTask();

        OnLoadingProgress?.Invoke(0.3f);
        await UniTask.WaitWhile(() => _battleSceneDependencies == null);
        _battleSceneDependencies.OnLoadingProgress += progress =>
        {
            float totalProgress = 0.3f + (progress * 0.7f);
            OnLoadingProgress?.Invoke(totalProgress);
        };

        _battleSceneDependencies.SetBattle(manualAttackTask);
        await _battleSceneDependencies.Initialize();
        OnLoadingProgress?.Invoke(1f);

        _currentScene = SceneManager.GetSceneByName(_combatSceneName);
        OnLoadingComplete?.Invoke(_combatSceneName);
        IsLoading = false;
        FileLogger.Log($"Finish loading scene: {_combatSceneName}", gameObject);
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

        FileLogger.Log($"Start loading scene: {sceneName}", gameObject);
        _sceneDependencies = null;
        _battleSceneDependencies = null;
        IsLoading = true;

        if (ShowLoading)
            _uiManager.LoadingPanel.Show();

        if (_currentScene.isLoaded && _currentScene.name != _persistentSceneName)
            await UnloadSceneAsync(_currentScene);

        OnLoadingProgress?.Invoke(0.1f);
        if (sceneName != _combatSceneName)
            await _managerTerrainGrid.LoadRuntimeNodes(sceneName, false);
        OnLoadingProgress?.Invoke(0.2f);

        var op = _sceneLoader.LoadSceneAsync(sceneName, LoadSceneMode.Additive, null, LoadSceneRelationship.Child);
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
        OnLoadingComplete?.Invoke(sceneName);
        IsLoading = false;
        FileLogger.Log($"Finish loading scene: {sceneName}", gameObject);
    }

    public void SetSceneDependencies(SceneDependencies sceneDependencies)
    {
        _sceneDependencies = sceneDependencies;
    }

    public void SetSceneDependencies(BattleSceneDependencies battleSceneDependencies)
    {
        _battleSceneDependencies = battleSceneDependencies;
    }

    public SceneDependencies GetSceneDependencies()
    {
        if (_battleSceneDependencies)
            return _battleSceneDependencies;
        if (_sceneDependencies)
            return _sceneDependencies;
        return null;
    }

    private async UniTask UnloadSceneAsync(Scene scene)
    {
        if (scene == _uiManager.gameObject.scene || scene.name == _persistentSceneName)
            return;

        string sceneName = scene.name;
        FileLogger.Log($"Start unloading scene: {sceneName}", gameObject);
        _currentScene = _uiManager.gameObject.scene;
        StartedUnloadScene?.Invoke(sceneName);
        if (scene.isLoaded)
        {
            var op = SceneManager.UnloadSceneAsync(scene);
            await op;
        }
        FileLogger.Log($"Finish unloading scene: {sceneName}", gameObject);
    }
}
