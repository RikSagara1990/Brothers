using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using Zenject;
public class PlayerData : IInitializeObject, ISendChildDataObject, ILoadingDataObject
{
    public event Action<ResourcesEnum, int, bool> AddResourcesEvent, RemoveResourcesEvent;
    public event Action<SquadController> UpdateSquadEvent;
    public List<PlayerCharacterController> GetCharacters => _uidCharacterPairs.Values.ToList();
    public List<PlayerSquadController> Squads = new();
    public Dictionary<string, JObject> UidBuildingDataPairs = new();
    public bool IsLoadedData => _isLoadedData;
    public string UID => "PlayerData";

    public Dictionary<ResourcesEnum, PlayerResource> _currentResources = new();
    private Dictionary<string, PlayerCharacterController> _uidCharacterPairs = new();
    private HashSet<CharacterModel> _availableCharacterModels = new();
    private bool _isLoadedData;
    private MainControllerPool _mainCharacterPool;
    private DiContainer _container;
    private ServiceRegistry _serviceRegistry;
    private DataManager _dataManager;
    private QuestManager _questManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(
        DiContainer container,
        MainControllerPool mainAnimControllerPool,
        ServiceRegistry serviceRegistry,
        DataManager dataManager,
        QuestManager questManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _container = container;
        _mainCharacterPool = mainAnimControllerPool;
        _serviceRegistry = serviceRegistry;
        _dataManager = dataManager;
        _questManager = questManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        Initialize().Forget();
    }

    public async UniTask Initialize()
    {
        FileLogger.Log("Initializing PlayerData");
        while (Squads.Count < 3)
            Squads.Add(_mainCharacterPool.GetFreePlayerSquadController());

        await UniTask.WaitWhile(() => !_dataManager.IsInitialized);
        await UniTask.WaitWhile(() => !_worldObjectRegistrationManager.IsInitialized);
        Subscribe();
        await UniTask.WaitWhile(() => !_isLoadedData);
        FileLogger.Log("Initialized PlayerData");
    }

    private void Subscribe()
    {
        _dataManager.SubscribeSerializeObject(this);
    }


    public void AddResources(ResourcesEnum type, int count, bool silent = false)
    {
        if (!_currentResources.ContainsKey(type))
            CreateResource(type);

        _currentResources[type].Add(count);

        AddResourcesEvent?.Invoke(type, count, silent);
    }

    private void SetResource(ResourcesEnum type, int count)
    {
        if (!_currentResources.ContainsKey(type))
            CreateResource(type);

        _currentResources[type].SetValue(count);

        AddResourcesEvent?.Invoke(type, count, true);
    }

    private void CreateResource(ResourcesEnum type)
    {
        PlayerResource playerResource = _container.Instantiate<PlayerResource>();
        playerResource.Type = type;
        _currentResources.Add(type, new() { Type = type });
    }

    public void RemoveResource(Dictionary<ResourcesEnum, int> resources)
    {
        foreach (KeyValuePair<ResourcesEnum, int> resource in resources)
            RemoveResource(resource.Key, resource.Value);
    }

    public void RemoveResource(ResourcesEnum type, int count, bool silent = false)
    {
        if (_currentResources.ContainsKey(type))
            _currentResources[type].Remove(count);

        RemoveResourcesEvent?.Invoke(type, count, silent);
    }

    public bool IsHaveResource(ResourcesEnum type, int count)
    {
        if (type == ResourcesEnum.seconds)
            return true;

        if (!_currentResources.ContainsKey(type) || _currentResources[type].Amount < count)
            return false;

        return true;
    }

    public bool IsHaveResource(Dictionary<ResourcesEnum, int> resourceCout)
    {
        foreach (KeyValuePair<ResourcesEnum, int> resource in resourceCout)
        {
            if (!IsHaveResource(resource.Key, resource.Value))
                return false;
        }
        return true;
    }

    public int GetCurrentResource(ResourcesEnum resource)
    {
        if (_currentResources.ContainsKey(resource))
            return _currentResources[resource].Amount;
        return 0;
    }

    /// <returns>return character uid</returns>
    public string AddCharacter(CharacterModel characterModel, string uid = null, UnityEngine.Vector3 position = default)
    {
        if (string.IsNullOrEmpty(uid))
            uid = characterModel.UID + "_" + _uidCharacterPairs.Keys.Count;

        if (_uidCharacterPairs.ContainsKey(uid))
            return uid;

        PlayerCharacterController characterController = _mainCharacterPool.CreatePlayerCharacterController(characterModel, uid);
        if (!_availableCharacterModels.Contains(characterModel))
            _availableCharacterModels.Add(characterModel);
        _uidCharacterPairs.Add(characterController.UID, characterController);
        if (position == default && _serviceRegistry.Has<SettlementController>())
            position = _serviceRegistry.Get<SettlementController>().GetRandomPositionInBounds();

        if (position != default)
            characterController.SetPositionWithRotation(position);

        if (_serviceRegistry.Has<SettlementController>())
            _serviceRegistry.Get<SettlementController>().SetCharacterAsSettlement(characterController);

        return uid;
    }

    public void AddCharacter(PlayerCharacterController playerCharacterController)
    {
        if (_uidCharacterPairs.ContainsKey(playerCharacterController.UID))
        {
            FileLogger.LogError($"PlayerData already have character with uid {playerCharacterController.CharacterModel.UID}");
            playerCharacterController.DisableView();
            return;
        }

        if (!_availableCharacterModels.Contains(playerCharacterController.CharacterModel))
            _availableCharacterModels.Add(playerCharacterController.CharacterModel);

        _uidCharacterPairs.Add(playerCharacterController.UID, playerCharacterController);
        if (_serviceRegistry.Has<SettlementController>())
            _serviceRegistry.Get<SettlementController>().SetCharacterAsSettlement(playerCharacterController);
        else
            UnityEngine.Debug.LogError("character not have settlement!", playerCharacterController.CharacterAnimController.gameObject);
    }

    public bool IsOpenCharacterModel(CharacterModel characterModel)
    {
        return _availableCharacterModels.Contains(characterModel);
    }

    public PlayerCharacterController GetFreeCharacter(Profession profession = Profession.None)
    {
        foreach (PlayerCharacterController characterController in _uidCharacterPairs.Values)
        {
            if (characterController.IsFree)
                return characterController;
        }
        return null;
    }

    public PlayerCharacterController GetCharacter(string Uid)
    {
        if (_uidCharacterPairs.ContainsKey(Uid))
            return _uidCharacterPairs[Uid];

        return null;
    }

    public void AddWarriors(WarriorModel warriorModel, int count, MilitaryYardComponent militaryYard = null)
    {
    }

    public int GetAllWarriorCount()
    {
        return 0;
    }

    public List<KeyValuePair<WarriorModel, int>> GetWarriors()
    {
        return null;
    }

    public PlayerSquadController GetFreeSquad()
    {
        foreach (PlayerSquadController squad in Squads)
        {
            if (!squad.IsHaveTask())
                return squad;
        }
        return null;
    }

    public void SendData(ISendDataObject sendDataObject, JObject data)
    {
        JObject dataWrapUid = new JObject() { [sendDataObject.UID] = data };
        JObject dataWrap = new JObject();
        if (sendDataObject is PlayerSquadController)
            dataWrap["squads"] = dataWrapUid;
        else if (sendDataObject is BuildingComponent || sendDataObject is BuildingController)
            dataWrap["buildings"] = dataWrapUid;
        else if (sendDataObject is CharacterDialog)
            dataWrap["characters"] = dataWrapUid;
        else if (sendDataObject is ResourceObject)
            dataWrap["tookResources"] = dataWrapUid;
        else if (sendDataObject is QuestManager)
            dataWrap = dataWrapUid;

        _dataManager.SendData(this, dataWrap);
    }

    #region MonoLoadingDataObject

    public void LoadData(JObject data)
    {
        FileLogger.Log("Loading resources data");
        if (data.TryGetValue("resources", out var resourcesToken))
        {
            if (resourcesToken is JObject resourcesObj)
            {
                foreach (var prop in resourcesObj.Properties())
                {
                    if (Enum.TryParse<ResourcesEnum>(prop.Name, out ResourcesEnum type))
                        SetResource(type, prop.Value.Value<int>());
                }
            }
        }

        FileLogger.Log("Loading buildings data");
        if (data.TryGetValue("buildings", out var buildingsToken))
        {
            if (buildingsToken is JObject buildingsObj)
                foreach (var prop in buildingsObj.Properties())
                    UidBuildingDataPairs.Add(prop.Name, prop.Value as JObject);
        }

        FileLogger.Log("Loading characters data");
        if (data.TryGetValue("characters", out var charactersToken))
        {
            if (charactersToken is JObject charactersObj)
            {
                foreach (var prop in charactersObj.Properties())
                {
                    JObject characterData = prop.Value as JObject;
                    string characterUid = prop.Name;
                    PlayerCharacterController character = GetCharacter(characterUid);
                    if (character == null)
                    {
                        string modelUid = characterData["model"].Value<string>();
                        CharacterModel model = GameModelManager.GetModel<CharacterModel>(modelUid);
                        AddCharacter(model, characterUid);
                        character = GetCharacter(characterUid);
                    }
                    if (character != null)
                        character.LoadData(characterData);
                }
            }
        }

        FileLogger.Log("Loading squads data");
        if (data.TryGetValue("squads", out var squadsToken))
        {
            if (squadsToken is JObject squadsObj)
            {
                foreach (PlayerSquadController squad in Squads)
                {
                    if (squadsObj[squad.UID] != null)
                        squad.LoadData(squadsObj[squad.UID] as JObject);
                }
            }
        }

        FileLogger.Log("Loading quests data");
        if (data.TryGetValue(_questManager.UID, out var questsToken))
            _questManager.LoadData(questsToken as JObject);
        else
            _questManager.LoadData(null);

        _isLoadedData = true;
        FileLogger.Log("Finished loading PlayerData");
    }

    #endregion MonoLoadingDataObject
}
