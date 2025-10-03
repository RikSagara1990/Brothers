using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using Zenject;
public class PlayerData
{
    public event Action<ResourcesEnum, int> AddResourcesEvent, RemoveResourcesEvent;
    private Dictionary<ResourcesEnum, int> _currentResources = new();
    private List<WorkerController> _workers = new();
    private List<BuildingController> _buildings = new();
    private LocalPlayerViewCharacterPool _characterPool;
    private FileLogger _logger;

    [Inject]
    public void Construct(FileLogger fileLogger, LocalPlayerViewCharacterPool characterPool)
    {
        _logger = fileLogger;
        _characterPool = characterPool;
        GetDefaultCharacter();
    }

    public void GetDefaultCharacter()
    {
        WorkerModel defaultWorker = GameModelManager.GetModel<WorkerModel>("WorkerCommon1");
        AddWorker(defaultWorker, true);
    }

    public void AddResources(ResourcesEnum resource, int count, bool silent = false)
    {

        if (_currentResources.ContainsKey(resource))
            _currentResources[resource] += count;
        else
            _currentResources.Add(resource, count);

        if (silent)
            return;

        AddResourcesEvent?.Invoke(resource, count);
    }

    public void RemoveResource(ResourcesEnum resource, int count)
    {
        if (_currentResources.ContainsKey(resource))
        {
            if (_currentResources[resource] >= count)
            {
                _currentResources[resource] -= count;
                RemoveResourcesEvent?.Invoke(resource, count);
            }
            else
            {
                int rest = _currentResources[resource];
                _currentResources[resource] = 0;
                RemoveResourcesEvent?.Invoke(resource, rest);
            }
        }
    }

    public bool IsHaveResource(ResourcesEnum resource, int count)
    {
        if (!_currentResources.ContainsKey(resource) || _currentResources[resource] < count)
            return false;

        return true;
    }

    public int GetCurrentResource(ResourcesEnum resource)
    {
        if (_currentResources.ContainsKey(resource))
            return _currentResources[resource];
        return 0;
    }

    public void AddWorker(WorkerModel workerModel, bool silent = false)
    {
        WorkerController workerController = new(_characterPool, workerModel);
        _workers.Add(workerController);
    }

    public WorkerController GetFreeWorker()
    {
        foreach (WorkerController worker in _workers)
        {
            if (worker.IsFree)
                return worker;
        }
        return null;
    }

    public UnityEngine.Vector3 GetMainBuildPosition()
    {
        if (_buildings.Count > 0)
            return _buildings[0].transform.position;
        return _characterPool.GetStartPosition();
    }

    public List<BuildingController> GetUnbuiltBuildings(BuildingType type)
    {
        List<BuildingController> _buildings = new();

        foreach (BuildingController buildingController in _buildings)
        {
            if (buildingController.GetCurrentLevel == 0 && buildingController.BuildingType == type)
                _buildings.Add(buildingController);
        }
        return _buildings;
    }
}
