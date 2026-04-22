using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public abstract class MonoSerializeObject : MonoBehaviour, ISerializeObject
{
    protected DataManager _dataManager;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
        Subscribe();
    }

    private void Subscribe()
    {
        _dataManager.SubscribeSerializeObject(this);
    }

    public void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        _dataManager.UnsubscribeSerializeObject(this);
    }

    protected abstract JObject ToJson();

    #region ISerializeObject
    public abstract string UID { get; }
    public abstract void LoadData(JObject data);

    public virtual void SaveData()
    {
        _dataManager.SaveData(this, ToJson());
    }
    #endregion ISerializeObject
}
