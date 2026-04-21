using System;
using Cysharp.Threading.Tasks;
using Zenject;

public class PlayerResources : ISerializeObject
{
    public event Action<ResourcesEnum, int> AddResourcesEvent, RemoveResourcesEvent;
    public ResourcesEnum Type;
    private int Value;
    private DataManager _dataManager;

    [Inject]
    public void Construct(
    DataManager dataManager)
    {
        _dataManager = dataManager;
    }

    public void Add(int amount, bool silent = false)
    {
        Value += amount;

        if (!silent)
            SaveData();
    }

    public void Remove(int value, bool silent = false)
    {
        Value -= value;
        if (Value < 0)
            Value = 0;
        RemoveResourcesEvent?.Invoke(Type, value);
        SaveData();
    }

    public string UID => Type.ToString();

    public async UniTask LoadData()
    {
        await UniTask.WaitUntil(() => _dataManager != null);

        string data = _dataManager.GetData(this);
        if (string.IsNullOrEmpty(data))
            return;

        FromJson(data);
    }

    public void SaveData()
    {
        _dataManager.SaveData(this);
    }

    public void FromJson(string dataStr)
    {
        Value = dataStr.ToInt();
    }

    public string ToJson()
    {
        if (Value < 1)
            return null;

        return Value.ToString();
    }
}
