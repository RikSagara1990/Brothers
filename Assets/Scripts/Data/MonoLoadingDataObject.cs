using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public abstract class MonoLoadingDataObject : MonoBehaviour, ILoadingDataObject, IInitializeObject
{
    protected DataManager _dataManager;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
    }

    public async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_dataManager.IsInitialized);
        Subscribe();
    }

    private void Subscribe()
    {
        _dataManager.SubscribeSerializeObject(this);
    }

    protected virtual void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        _dataManager.UnsubscribeSerializeObject(this);
    }

    #region ILoadingDataObject
    public abstract string UID { get; }
    public abstract void LoadData(JObject data);

    #endregion ILoadingDataObject
}
