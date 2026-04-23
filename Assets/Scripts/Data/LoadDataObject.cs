using Newtonsoft.Json.Linq;
using Zenject;

public abstract class LoadDataObject : ILoadingDataObject
{
    protected DataManager _dataManager;
    private bool _isDisposed = false;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
        Subscribe();
        JObject data = _dataManager.LoadData(this);
        LoadData(data);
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

    #region ILoadingDataObject
    public abstract string UID { get; }
    public abstract void LoadData(JObject data);

    #endregion ILoadingDataObject
}
