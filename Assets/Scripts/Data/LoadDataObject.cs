using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Zenject;

public abstract class LoadDataObject : ILoadingDataObject, IInitializeObject
{
    public bool IsInitialized => _initialized;
    protected DataManager _dataManager;
    private bool _isDisposed = false;
    private bool _initialized;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
        Initialize().Forget();
    }

    public async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_dataManager.IsInitialized);
        Subscribe();
        _initialized = true;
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
