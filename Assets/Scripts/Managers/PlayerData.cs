using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
public class PlayerData : MonoBehaviour
{
    public event Action<ResourcesEnum, int> AddResourcesEvent, RemoveResourcesEvent;
    public event Action<SquadController> UpdateSquadEvent;
    public List<PlayerCharacterController> GetCharacters => _uidCharacterPairs.Values.ToList();
    public int GetWarriorFreeSlots => _settlementController.towmComponent.GetMaxWarriorCount - GetAllWarriorCount();
    public List<PlayerSquadController> Squads = new();
    public bool IsInitialized() => _isInizialized;

    private Dictionary<ResourcesEnum, int> _currentResources = new();
    // private List<WorkerController> _workers = new();
    // private Dictionary<string, HeroController> _uidHeroPairs = new();
    //private HashSet<CharacterModel> _characterModels = new();
    private Dictionary<string, PlayerCharacterController> _uidCharacterPairs = new();
    private bool _isInizialized;
    private MainAnimControllerPool _mainCharacterPool;
    private SettlementController _settlementController;
    private GameSettings _gameSettings;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(MainAnimControllerPool mainAnimControllerPool, SettlementController settlementController, GameSettings gameSettings, WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _mainCharacterPool = mainAnimControllerPool;
        _settlementController = settlementController;
        _gameSettings = gameSettings;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;

        StartCoroutine(GetDefaultCharacter());
    }

    public IEnumerator GetDefaultCharacter()
    {
        yield return new WaitWhile(() => !_settlementController.IsInitialized());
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
        // WarriorModel warriorModel = GameModelManager.GetModel<WarriorModel>("Archer1");
        // AddWarriors(warriorModel, 100);
        // warriorModel = GameModelManager.GetModel<WarriorModel>("Fighter1");
        // AddWarriors(warriorModel, 100);
        // warriorModel = GameModelManager.GetModel<WarriorModel>("Warrior1");
        // AddWarriors(warriorModel, 100);
        _isInizialized = true;
    }

    public void AddResources(ResourcesEnum resource, int count, bool silent = false)
    {

        if (_currentResources.ContainsKey(resource))
            _currentResources[resource] += count;
        else
            _currentResources.Add(resource, count);

        AddResourcesEvent?.Invoke(resource, count);
    }

    public void RemoveResource(Dictionary<ResourcesEnum, int> resources)
    {
        foreach (KeyValuePair<ResourcesEnum, int> resource in resources)
            RemoveResource(resource.Key, resource.Value);
    }

    public void RemoveResource(ResourcesEnum resource, int count)
    {
        if (_currentResources.ContainsKey(resource))
        {
            if (_currentResources[resource] >= count)
            {
                _currentResources[resource] -= count;
                RemoveResourcesEvent?.Invoke(resource, count);
            }
            else
            {
                int rest = _currentResources[resource];
                _currentResources[resource] = 0;
                RemoveResourcesEvent?.Invoke(resource, rest);
            }
        }
    }

    public bool IsHaveResource(ResourcesEnum resource, int count)
    {
        if (!_currentResources.ContainsKey(resource) || _currentResources[resource] < count)
            return false;

        return true;
    }

    public bool IsHaveResource(Dictionary<ResourcesEnum, int> resourceCout)
    {
        foreach (KeyValuePair<ResourcesEnum, int> resource in resourceCout)
        {
            if (resource.Key == ResourcesEnum.seconds)
                continue;
            if (!_currentResources.ContainsKey(resource.Key) || _currentResources[resource.Key] < resource.Value)
                return false;
        }
        return true;
    }

    public int GetCurrentResource(ResourcesEnum resource)
    {
        if (_currentResources.ContainsKey(resource))
            return _currentResources[resource];
        return 0;
    }

    private void AddCharacter(CharacterModel characterModel)
    {
        if (_uidCharacterPairs.ContainsKey(characterModel.UID))
        {
            FileLogger.LogError($"PlayerData already have character with uid {characterModel.UID}");
            return;
        }

        PlayerCharacterController characterController = _mainCharacterPool.CreateCharacterController(characterModel);
        _uidCharacterPairs.Add(characterController.CharacterModel.UID, characterController);
        CharacterAnimController characterAnimController = characterController.EnableView();
        characterAnimController.TeleportToPosition(_settlementController.GetRandomPositionInBounds());

        _settlementController.SetCharacterAsSettlement(characterController);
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
        _settlementController.SetCharacterAsSettlement(playerCharacterController);
    }

    public List<HeroController> GetHeroes(bool onlyFree)
    {
        return null;
    }

    public bool IsHaveCharacterModel(CharacterModel characterModel)
    {
        return _uidCharacterPairs.ContainsKey(characterModel.UID);
    }

    public PlayerCharacterController GetFreeWorker(Profession profession = Profession.None)
    {
        foreach (PlayerCharacterController characterController in _uidCharacterPairs.Values)
        {
            if (characterController.IsFree)
                return characterController;
        }
        return null;
    }

    public void AddWarriors(WarriorModel warriorModel, int count, MilitaryYardComponent militaryYard = null)
    {
    }

    public int GetCountFreeWarrior(CharacterModel characterModel)
    {
        return 0;
    }

    public int GetCountFreeWarriors()
    {
        return 0;
    }

    public int GetAllWarriorCount()
    {
        return 0;
    }

    public List<KeyValuePair<WarriorModel, int>> GetWarriors()
    {
        return null;
    }

    public void RemoveWarrior(WarriorModel model, int count)
    {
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
}
