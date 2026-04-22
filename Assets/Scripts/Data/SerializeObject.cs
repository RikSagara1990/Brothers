using Newtonsoft.Json.Linq;
using Zenject;

public abstract class SerializeObject : ISerializeObject
{
    protected DataManager _dataManager;
    private bool _isDisposed = false;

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

    private void Unsubscribe()
    {
        _dataManager.UnsubscribeSerializeObject(this);
    }

    public virtual void Dispose()
    {
        if (_isDisposed) return;
        
        Unsubscribe();
        _isDisposed = true;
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
