using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class SceneDependencies : MonoBehaviour
{
    public event Action<float> OnLoadingProgress;
    [SerializeField] private List<GameObject> _initializeObjects = new List<GameObject>();
    [SerializeField] private List<MonoInitialize> _initializeMonoObjects = new List<MonoInitialize>();
    protected LoadSceneManager _loadSceneManager;
    private PlayerData _playerData;
    private WorldObjectRegistrationManager _worldRegistationManager;

    [Inject]
    public void Construct(
        LoadSceneManager loadSceneManager,
        PlayerData playerData,
        WorldObjectRegistrationManager worldRegistationManager)
    {
        _loadSceneManager = loadSceneManager;
        _loadSceneManager.SetSceneDependencies(this);
        _playerData = playerData;
        _worldRegistationManager = worldRegistationManager;
    }

    public virtual async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_playerData.IsLoadedData);
        await UniTask.WaitWhile(() => !_worldRegistationManager.IsInitialized);

        FileLogger.Log($"Start initializing scene dependencies on scene: {this.gameObject.scene.name}", gameObject);
        for (int i = 0; i < _initializeMonoObjects.Count; i++)
        {
            OnLoadingProgress?.Invoke(i / (_initializeObjects.Count + _initializeMonoObjects.Count));
            FileLogger.Log($"Start initializing: {_initializeMonoObjects[i].gameObject.name}", _initializeMonoObjects[i].gameObject);
            await _initializeMonoObjects[i].Initialize();
        }
        for (int i = 0; i < _initializeObjects.Count; i++)
        {
            IInitializeObject initializeComponent = _initializeObjects[i].GetComponent<IInitializeObject>();
            OnLoadingProgress?.Invoke((_initializeMonoObjects.Count + i) / (_initializeObjects.Count + _initializeMonoObjects.Count));
            FileLogger.Log($"Start initializing: {_initializeObjects[i].gameObject.name}", _initializeObjects[i].gameObject);
            await initializeComponent.Initialize();
        }
        FileLogger.Log($"Finished initializing scene dependencies on scene: {this.gameObject.scene.name}", gameObject);
    }
}
