using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Zenject;

public class PlayerResources : ISerializeObject
{
    public event Action<ResourcesEnum, int> AddResourcesEvent, RemoveResourcesEvent;
    private Dictionary<ResourcesEnum, int> _resources = new();

    private DataManager _dataManager;

    [Inject]
    public void Construct(
    DataManager dataManager)
    {
        _dataManager = dataManager;
    }

    public void AddResource(ResourcesEnum type, int amount)
    {

        if (_resources.ContainsKey(type))
            _resources[type] += amount;
        else
            _resources.Add(type, amount);

        SaveData();
    }

    public void SetResource(ResourcesEnum type, int value)
    {
        if (_resources.ContainsKey(type))
        {
            _resources[type] -= value;
            if (_resources[type] >= value)
            {
                _resources[type] -= value;
                RemoveResourcesEvent?.Invoke(type, value);
            }
            else
            {
                int rest = _resources[type];
                _resources[type] = 0;
                RemoveResourcesEvent?.Invoke(type, rest);
            }
        }


        _resources[type] = value;
        SaveData();
    }

    public string UID => "resources";

    public async UniTask LoadData()
    {
        await UniTask.WaitUntil(() => _dataManager != null);

        string data = _dataManager.GetData(this);
        if (string.IsNullOrEmpty(data))
            return;
    }

    public void SaveData()
    {
        _dataManager.SaveData(this, ToJson());
    }

    public void FromJson(string dataStr)
    {
        string resourcesStr = dataStr.UnwrapJson(UID);
        if (string.IsNullOrEmpty(resourcesStr))
            return;

        _resources = SerializationUtility.JsonToDictionary<ResourcesEnum, int>(resourcesStr);
    }

    public string ToJson()
    {
        string resourcesStr = SerializationUtility.DictionaryToJson(_resources);
        if (string.IsNullOrEmpty(resourcesStr))
            return null;

        return resourcesStr.WrapJson(UID);
    }
}
