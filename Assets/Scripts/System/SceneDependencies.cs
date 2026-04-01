using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

public class SceneDependencies : MonoBehaviour
{
    public event Action<float> OnLoadingProgress;
    [SerializeField] private List<GameObject> _initializeObjects = new List<GameObject>();
    private LoadSceneManager _loadSceneManager;
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(LoadSceneManager loadSceneManager, ManagerTerrainGrid managerTerrainGrid)
    {
        _loadSceneManager = loadSceneManager;
        _loadSceneManager.SetSceneDependencies(this);
        _managerTerrainGrid = managerTerrainGrid;
    }

    public async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        
        for (int i = 0; i < _initializeObjects.Count; i++)
        {
            IInitializeObject initializeComponent = _initializeObjects[i].GetComponent<IInitializeObject>();
            OnLoadingProgress?.Invoke(i / _initializeObjects.Count);
            await initializeComponent.Initialize();
        }
    }
}
