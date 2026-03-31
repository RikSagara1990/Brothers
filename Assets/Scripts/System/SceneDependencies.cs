using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

public class SceneDependencies : MonoBehaviour
{
    public event Action<float> OnLoadingProgress;
    [SerializeField] private List<IInitializeObject> _initializeObjects = new List<IInitializeObject>();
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
            OnLoadingProgress?.Invoke(_initializeObjects.Count / i);
            await _initializeObjects[i].Initialize();
        }
    }
}
