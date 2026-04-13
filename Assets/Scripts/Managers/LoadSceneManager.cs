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
    private BattleSceneDependencies _battleSceneDependencies;

    public event Action<float> OnLoadingProgress;
    public event Action<string> OnLoadingComplete;
    public event Action StartedUnloadScene;
    public string CurrentSceneName => _currentScene.name;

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
        if (_isLoading) return;

        await UniTask.WaitUntil(() => _uiManager != null);


        if (!SceneManager.GetSceneByName(_worldSceneName).isLoaded)
            await LoadSceneAdditiveAsync(_worldSceneName);
    }

    public async UniTask StartCombatAsync(ManualAttackTask manualAttackTask)
    {
        if (_currentScene.name == _combatSceneName)
            return;

        FileLogger.Log($"Start loading scene: {_combatSceneName}");
        _sceneDependencies = null;
        _battleSceneDependencies = null;
        _isLoading = true;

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
        _isLoading = false;
        FileLogger.Log($"Finish loading scene: {_combatSceneName}");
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
        _battleSceneDependencies = null;
        _isLoading = true;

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
        _isLoading = false;
        FileLogger.Log($"Finish loading scene: {sceneName}");
    }

    public void SetSceneDependencies(SceneDependencies sceneDependencies)
    {
        _sceneDependencies = sceneDependencies;
    }

    public void SetSceneDependencies(BattleSceneDependencies battleSceneDependencies)
    {
        _battleSceneDependencies = battleSceneDependencies;
    }

    private async UniTask UnloadSceneAsync(Scene scene)
    {
        if (scene == _uiManager.gameObject.scene || scene.name == _persistentSceneName)
            return;

        string sceneName = scene.name;
        FileLogger.Log($"Start unloading scene: {sceneName}");
        _currentScene = _uiManager.gameObject.scene;
        StartedUnloadScene?.Invoke();
        if (scene.isLoaded)
        {
            var op = SceneManager.UnloadSceneAsync(scene);
            await op;
        }
        FileLogger.Log($"Finish unloading scene: {sceneName}");
    }
}
