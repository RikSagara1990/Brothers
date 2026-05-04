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
    [SerializeField] private float _spawnTime = 60f;
    private float _currentTimeToSpawn;
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid)
    {
        _managerTerrainGrid = managerTerrainGrid;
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

        SetResources(resourceDatas);
    }

    private void SetResources(Dictionary<string, JObject> resourceDatas)
    {
        foreach (ResourceObject resourceObject in _resourceObjectPool)
        {
            if (resourceDatas.ContainsKey(resourceObject.UID))
            {
                JObject data = resourceDatas[resourceObject.UID];
                int miningTime = data["miningTime"].Value<int>();
                int resourceCount = data["resourceCount"].Value<int>();
                string typeString = data["type"].Value<string>();
                if (Enum.TryParse<ResourcesEnum>(typeString, out ResourcesEnum resourceType))
                {
                    resourceObject.Initialize(miningTime, resourceCount, resourceType).Forget();
                }         
                else
                {
                    FileLogger.LogError($"Failed to parse resource type from string: {typeString} in resource data for {resourceObject.UID}");
                    resourceObject.gameObject.SetActive(false);
                }
            }
            else
            {
                resourceObject.gameObject.SetActive(false);
            }
        }
    }

    #endregion ILoadingDataObject
}
