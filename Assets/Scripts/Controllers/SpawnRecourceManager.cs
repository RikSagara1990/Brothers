using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class SpawnRecourceManager : MonoLoadingDataObject
{
    [SerializeField] private List<ResourceObject> _resourceObjectPool = new();
    //[SerializeField] private float _spawnTime = 60f;
    //private float _currentTimeToSpawn;
    private Dictionary<string, JObject> _resourceDatas;
    private ManagerTerrainGrid _managerTerrainGrid;
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(
        ManagerTerrainGrid managerTerrainGrid,
        LoadSceneManager loadSceneManager)
    {
        _managerTerrainGrid = managerTerrainGrid;
        _loadSceneManager = loadSceneManager;
        _loadSceneManager.OnLoadingComplete += (sceneName) => SetResources();
    }

    private void DisableAllPool()
    {
        foreach (ResourceObject resourceObject in _resourceObjectPool)
        {
            resourceObject.gameObject.SetActive(false);
        }
    }

    // private void SetResourcesForTest()
    // {
    //     Dictionary<ResourceSpawnModel, int> resourceSpawnModelsCount = new();
    //     foreach (ResourceSpawnModel resourceSpawnModel in GameModelManager.GetAllModels<ResourceSpawnModel>())
    //     {
    //         resourceSpawnModelsCount.Add(resourceSpawnModel, 1);
    //     }
    //     SpawnRecources(resourceSpawnModelsCount).Forget();
    // }

    // private async UniTask SpawnRecources(Dictionary<ResourceSpawnModel, int> resourceModelsCount)
    // {
    //     await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
    //     foreach (KeyValuePair<ResourceSpawnModel, int> resourceModelCount in resourceModelsCount)
    //     {
    //         for (int i = 0; i < resourceModelCount.Value; i++)
    //         {
    //             ResourceObject resourceObject = GetRandomDisableResourceObject(resourceModelCount.Key.Type);
    //             if (resourceObject != null)
    //                 await resourceObject.Initialize(resourceModelCount.Key);
    //         }
    //     }
    // }

    // private ResourceObject GetRandomDisableResourceObject(ResourcesEnum type)
    // {
    //     if (_resourceObjectPool == null || _resourceObjectPool.Count == 0)
    //     {
    //         Debug.LogWarning("Resource object pool is empty or null");
    //         return null;
    //     }

    //     var disabledObjectsOfType = _resourceObjectPool
    //         .Where(obj => !obj.gameObject.activeInHierarchy && obj.Type == type)
    //         .ToList();

    //     if (disabledObjectsOfType.Count == 0)
    //     {
    //         Debug.LogWarning($"Not found resource objects of type {type} in pool");
    //         return null;
    //     }

    //     ResourceObject resourceObject = disabledObjectsOfType[Random.Range(0, disabledObjectsOfType.Count)];
    //     return resourceObject;
    // }

    // private void Update()
    // {
    //     if (_currentTimeToSpawn <= 0)
    //     {
    //         SetResourcesForTest();
    //         _currentTimeToSpawn = _spawnTime;
    //     }
    //     else
    //     {
    //         _currentTimeToSpawn -= Time.deltaTime;
    //     }
    // }

    #region ILoadingDataObject
    public override string UID => "spawnResources";
    public override void LoadData(JObject data)
    {
        Dictionary<string, JObject> resourceDatas = new Dictionary<string, JObject>();
        foreach (var taskToken in data)
        {
            JObject resourceData = taskToken.Value as JObject;
            if (resourceData == null) continue;
            resourceDatas.Add(taskToken.Key, resourceData);
        }

        _resourceDatas = resourceDatas;
        SetResources();
    }

    private void SetResources()
    {
        foreach (ResourceObject resourceObject in _resourceObjectPool)
        {
            if (resourceObject.IsInitialized)
                return;
            _resourceDatas.TryGetValue(resourceObject.UID, out JObject data);
            resourceObject.LoadData(data);
        }
    }

    #endregion ILoadingDataObject
}
