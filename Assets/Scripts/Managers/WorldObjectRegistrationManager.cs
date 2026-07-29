using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using Zenject;

public class WorldObjectRegistrationManager : ILoadingDataObject, IInitializeObject
{
    public string UID => "WorldObjects";
    public Action<string, QuestAction> ObjectUidWithActionEvent;
    private Dictionary<string, ResourceObject> _resourceByUid = new();
    private Dictionary<string, PlayerCharacterController> _playerCharactersByUid = new();
    private Dictionary<string, BuildingController> _buildingsByUid = new();
    private Dictionary<string, BuildingComponent> _buildingComponentsByUid = new();
    private Dictionary<string, SquadController> _squadByUid = new();
    private Dictionary<string, JObject> _objectDataByUid = new();

    public bool IsInitialized => _initialized;
    private DataManager _dataManager;
    private bool _initialized;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
        Initialize().Forget();
    }

    public async UniTask Initialize()
    {
        FileLogger.Log("Initializing WorldObjectRegistrationManager");
        await UniTask.WaitWhile(() => !_dataManager.IsInitialized);
        _dataManager.SubscribeSerializeObject(this);
    }

    private void OnDestroy()
    {
        _dataManager.UnsubscribeSerializeObject(this);
    }

    public T GetObject<T>(string uidObject) where T : class, IUidObject
    {
        switch (typeof(T).Name)
        {
            case nameof(PlayerCharacterController):
                if (_playerCharactersByUid.TryGetValue(uidObject, out PlayerCharacterController character))
                    return character as T;
                break;
            case nameof(SquadController):
                if (_squadByUid.TryGetValue(uidObject, out SquadController squadControllerer))
                    return squadControllerer as T;
                break;
            case nameof(PlayerSquadController):
                if (_squadByUid.TryGetValue(uidObject, out SquadController playerSquadControllerer))
                    return playerSquadControllerer as T;
                break;
            case nameof(ResourceObject):
                if (_resourceByUid.TryGetValue(uidObject, out ResourceObject resource))
                    return resource as T;
                break;

            case nameof(BuildingController):
                if (_buildingsByUid.TryGetValue(uidObject, out BuildingController building))
                    return building as T;
                break;
            case nameof(BuildingComponent):
                if (_buildingComponentsByUid.TryGetValue(uidObject, out BuildingComponent buildingComponent))
                    return buildingComponent as T;
                break;
            default:
                return null;
        }
        return null;
    }

    public void RegistrationObject<T>(T uidObject) where T : class, IUidObject
    {
        switch (uidObject)
        {
            case PlayerCharacterController character:
                if (!_playerCharactersByUid.ContainsKey(character.UID))
                    _playerCharactersByUid.Add(character.UID, character);
                break;
            case EnemySquadControllerer enemy:
                if (!_squadByUid.ContainsKey(enemy.UID))
                    _squadByUid.Add(enemy.UID, enemy);
                break;
            case PlayerSquadController playerSquad:
                if (!_squadByUid.ContainsKey(playerSquad.UID))
                    _squadByUid.Add(playerSquad.UID, playerSquad);
                break;
            case ResourceObject resourceObject:
                if (!_resourceByUid.ContainsKey(resourceObject.UID))
                    _resourceByUid.Add(resourceObject.UID, resourceObject);
                if (!resourceObject.IsInitialized)
                {
                    _objectDataByUid.TryGetValue(uidObject.UID, out JObject resourceData);
                    resourceObject.LoadData(resourceData);
                }
                break;
            case BuildingController buildingController:
                if (!_buildingsByUid.ContainsKey(buildingController.UID))
                    _buildingsByUid.Add(buildingController.UID, buildingController);
                break;
            case BuildingComponent buildingComponent:
                if (!_buildingComponentsByUid.ContainsKey(buildingComponent.UID))
                    _buildingComponentsByUid.Add(buildingComponent.UID, buildingComponent);
                break;
            case SquadController squadController:
                if (!_squadByUid.ContainsKey(squadController.UID))
                    _squadByUid.Add(squadController.UID, squadController);
                if (!squadController.IsInitialize)
                {
                    _objectDataByUid.TryGetValue(uidObject.UID, out JObject squadData);
                    squadController.LoadData(squadData);
                }
                break;
        }
    }

    public void UnregistrationObject<T>(T uidObject) where T : class, IUidObject
    {
        switch (uidObject)
        {
            case PlayerCharacterController character:
                if (_playerCharactersByUid.ContainsKey(character.UID))
                    _playerCharactersByUid.Remove(character.UID);
                break;
            case ResourceObject resourceObject:
                if (_resourceByUid.ContainsKey(resourceObject.UID))
                    _resourceByUid.Remove(resourceObject.UID);
                break;
            case BuildingController buildingController:
                if (_buildingsByUid.ContainsKey(buildingController.UID))
                    _buildingsByUid.Remove(buildingController.UID);
                break;
            case BuildingComponent buildingComponent:
                if (_buildingsByUid.ContainsKey(buildingComponent.UID))
                    _buildingsByUid.Remove(buildingComponent.UID);
                break;
            case PlayerSquadController playerSquadController:
                if (_squadByUid.ContainsKey(playerSquadController.UID))
                    _squadByUid.Remove(playerSquadController.UID);
                break;
            case SquadController squadController:
                if (_squadByUid.ContainsKey(squadController.UID))
                    _squadByUid.Remove(squadController.UID);
                break;
        }
    }

    public JObject GetData(IUidObject uidObject)
    {
        _objectDataByUid.TryGetValue(uidObject.UID, out JObject data);
        return data;
    }

    public JObject GetData(string uid)
    {
        _objectDataByUid.TryGetValue(uid, out JObject data);
        return data;
    }

    public void SetEventInRegistredObject(IUidObject uidObject, QuestAction questAction)
    {
        ObjectUidWithActionEvent?.Invoke(uidObject.UID, questAction);
    }

    public void LoadData(JObject data)
    {
        FileLogger.Log("Start loading world object data");
        if (data == null)
        {
            _objectDataByUid.Clear();
            return;
        }

        if (data.TryGetValue("enemies", out var enemiesToken))
        {
            if (enemiesToken is JObject enemiesObj)
                foreach (var prop in enemiesObj.Properties())
                {
                    JObject enemyData = prop.Value as JObject;
                    _objectDataByUid.Add(prop.Name, enemyData);
                    _squadByUid.TryGetValue(prop.Name, out SquadController squadController);
                    if (squadController != null)
                        squadController.LoadData(enemyData);
                }
        }
        if (data.TryGetValue("spawnResources", out var resourcesToken))
        {
            if (resourcesToken is JObject resourcesObj)
                foreach (var prop in resourcesObj.Properties())
                {
                    JObject resourceData = prop.Value as JObject;
                    _objectDataByUid.Add(prop.Name, resourceData);
                    _resourceByUid.TryGetValue(prop.Name, out ResourceObject resourceObject);
                    if (resourceObject != null)
                        resourceObject.LoadData(resourceData);
                }
        }

        _initialized = true;
        FileLogger.Log("Finished Loading world object data");
    }
}
