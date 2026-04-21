using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
public class PlayerData : MonoBehaviour, IInitializeObject, ISerializeObject
{
    public event Action<SquadController> UpdateSquadEvent;
    public List<PlayerCharacterController> GetCharacters => _uidCharacterPairs.Values.ToList();
    public List<PlayerSquadController> Squads = new();
    public Dictionary<string, BuildingData> UidBuildingDataPairs = new();
    public HashSet<string> enemyDestroyedDataPairs = new();
    public bool IsInitialized() => _isInizialized;
    public string UID => "PlayerData";

    public Dictionary<ResourcesEnum, PlayerResources> _currentResources = new();
    private Dictionary<string, PlayerCharacterController> _uidCharacterPairs = new();
    private bool _isInizialized;
    private MainAnimControllerPool _mainCharacterPool;
    private DiContainer _container;
    private ServiceRegistry _serviceRegistry;
    private DataManager _dataManager;

    [Inject]
    public void Construct(
        DiContainer container,
        MainAnimControllerPool mainAnimControllerPool,
        ServiceRegistry serviceRegistry,
        DataManager dataManager)
    {
        _container = container;
        _mainCharacterPool = mainAnimControllerPool;
        _serviceRegistry = serviceRegistry;
        _dataManager = dataManager;
    }

    public async UniTask Initialize()
    {
        await LoadData();
    }

    public void GetDefaultCharacter()
    {
        CharacterModel defaultHero = GameModelManager.GetModel<CharacterModel>("CommonHero1");
        AddCharacter(defaultHero);
        CharacterModel workerModel = GameModelManager.GetModel<CharacterModel>("WorkerCommon1");
        AddCharacter(workerModel);
        workerModel = GameModelManager.GetModel<CharacterModel>("WorkerCommon2");
        AddCharacter(workerModel);
        workerModel = GameModelManager.GetModel<CharacterModel>("WorkerCommon3");
        AddCharacter(workerModel);
        workerModel = GameModelManager.GetModel<CharacterModel>("WorkerCommon4");
        AddCharacter(workerModel);
        workerModel = GameModelManager.GetModel<CharacterModel>("WorkerCommon5");
        AddCharacter(workerModel);
        AddResources(ResourcesEnum.copper, 5000);
        AddResources(ResourcesEnum.food, 5000);
        AddResources(ResourcesEnum.gold, 5000);
        AddResources(ResourcesEnum.iron, 5000);
        AddResources(ResourcesEnum.wood, 5000);
        _isInizialized = true;
    }

    public void AddResources(ResourcesEnum type, int count, bool silent = false)
    {
        if (!_currentResources.ContainsKey(type))

            _currentResources.AddResource(type, count);
        if (!silent)
            AddResourcesEvent?.Invoke(type, count);
    }

    public void RemoveResource(Dictionary<ResourcesEnum, int> resources)
    {
        foreach (KeyValuePair<ResourcesEnum, int> resource in resources)
            RemoveResource(resource.Key, resource.Value);
    }

    public void RemoveResource(ResourcesEnum resource, int count)
    {
        if (_currentResources._resources.ContainsKey(resource))
        {
            if (_currentResources._resources[resource] >= count)
            {
                _currentResources._resources[resource] -= count;
                RemoveResourcesEvent?.Invoke(resource, count);
            }
            else
            {
                int rest = _currentResources._resources[resource];
                _currentResources._resources[resource] = 0;
                RemoveResourcesEvent?.Invoke(resource, rest);
            }
        }
    }

    public bool IsHaveResource(ResourcesEnum resource, int count)
    {
        if (!_currentResources._resources.ContainsKey(resource) || _currentResources._resources[resource] < count)
            return false;

        return true;
    }

    public bool IsHaveResource(Dictionary<ResourcesEnum, int> resourceCout)
    {
        foreach (KeyValuePair<ResourcesEnum, int> resource in resourceCout)
        {
            if (resource.Key == ResourcesEnum.seconds)
                continue;
            if (!_currentResources._resources.ContainsKey(resource.Key) || _currentResources._resources[resource.Key] < resource.Value)
                return false;
        }
        return true;
    }

    public int GetCurrentResource(ResourcesEnum resource)
    {
        if (_currentResources._resources.ContainsKey(resource))
            return _currentResources._resources[resource];
        return 0;
    }

    private void AddCharacter(CharacterModel characterModel)
    {
        if (_uidCharacterPairs.ContainsKey(characterModel.UID))
        {
            FileLogger.LogError($"PlayerData already have character with uid {characterModel.UID}");
            return;
        }

        PlayerCharacterController characterController = _mainCharacterPool.CreatePlayerCharacterController(characterModel);
        _uidCharacterPairs.Add(characterController.CharacterModel.UID, characterController);
        // CharacterAnimController characterAnimController = characterController.EnableView();
        // characterAnimController.TeleportToPosition(_settlementController.GetRandomPositionInBounds());

        // _settlementController.SetCharacterAsSettlement(characterController);
    }

    public void AddCharacter(PlayerCharacterController playerCharacterController)
    {
        if (_uidCharacterPairs.ContainsKey(playerCharacterController.CharacterModel.UID))
        {
            FileLogger.LogError($"PlayerData already have character with uid {playerCharacterController.CharacterModel.UID}");
            playerCharacterController.DisableView();
            return;
        }

        _uidCharacterPairs.Add(playerCharacterController.CharacterModel.UID, playerCharacterController);
        if (_serviceRegistry.Has<SettlementController>())
            _serviceRegistry.Get<SettlementController>().SetCharacterAsSettlement(playerCharacterController);
    }

    public bool IsHaveCharacterModel(CharacterModel characterModel)
    {
        return _uidCharacterPairs.ContainsKey(characterModel.UID);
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

    #region ISerializeObject

    public async UniTask LoadData()
    {
        await UniTask.WaitUntil(() => _dataManager != null);

        string data = _dataManager.GetData(this);
        if (string.IsNullOrEmpty(data))
        {
            GetDefaultCharacter();
            return;
        }
    }

    public void SaveData()
    {
        string data = "";

        data += _currentResources.ToJson();

        string charactersStr = "";
        foreach (PlayerCharacterController character in GetCharacters)
            charactersStr += character.ToJson();
        data += charactersStr.WrapJson("characters");

        _dataManager.SaveData(this);
    }

    public void FromJson(string dataStr)
    {
        _currentResources.FromJson(dataStr);
    }

    public string ToJson()
    {
        string data = _currentResources.ToJson();
        return data.WrapJson(UID);
    }

    #endregion ISerializeObject
}
