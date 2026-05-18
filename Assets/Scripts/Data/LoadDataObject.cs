using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Zenject;

public abstract class LoadDataObject : MonoInitialize, ILoadingDataObject
{
    public bool IsInitialized => _initialized;
    protected DataManager _dataManager;
    private bool _initialized;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
    }

    public override async UniTask Initialize()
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

    public void OnDestroy()
    {
        Unsubscribe();
    }

    #region ILoadingDataObject
    public abstract string UID { get; }
    public abstract void LoadData(JObject data);

    #endregion ILoadingDataObject
}
