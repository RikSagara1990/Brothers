using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zenject;
public class PlayerData : MonoBehaviour
{
    public event Action<ResourcesEnum, int> AddResourcesEvent, RemoveResourcesEvent;
    public event Action<SquadController> UpdateSquadEvent;
    public List<WorkerController> GetWorkers => _workers;
    public int GetWarriorFreeSlots => _settlementController.towmComponent.GetMaxWarriorCount - GetAllWarriorCount();
    public List<PlayerSquadController> Squads = new();
    public bool IsInitialized() => _isInizialized;

    private Dictionary<ResourcesEnum, int> _currentResources = new();
    private List<WorkerController> _workers = new();
    private Dictionary<string, HeroController> _uidHeroPairs = new();
    private Dictionary<CharacterModel, int> _warriorsCountPairs = new();
    private HashSet<CharacterModel> _characterModels = new();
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
        HeroModel defaultHero = GameModelManager.GetModel<HeroModel>("CommonHero1");
        AddHero(defaultHero, false);
        WorkerModel workerModel = GameModelManager.GetModel<WorkerModel>("WorkerCommon1");
        AddWorker(workerModel);
        workerModel = GameModelManager.GetModel<WorkerModel>("WorkerCommon2");
        AddWorker(workerModel);
        workerModel = GameModelManager.GetModel<WorkerModel>("WorkerCommon3");
        AddWorker(workerModel);
        workerModel = GameModelManager.GetModel<WorkerModel>("WorkerCommon4");
        AddWorker(workerModel);
        workerModel = GameModelManager.GetModel<WorkerModel>("WorkerCommon5");
        AddWorker(workerModel);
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

    private void AddWorker(WorkerModel workerModel)
    {
        WorkerController workerController = _mainCharacterPool.CreateWorkerController(workerModel);
        _workers.Add(workerController);
        _characterModels.Add(workerModel);
        CharacterAnimController characterAnimController = workerController.EnableView();
        characterAnimController.TeleportToPosition(_settlementController.GetRandomPositionInBounds());

        _settlementController.SetCharacterAsSettlement(workerController);
    }

    public void AddWorker(WorkerController workerController)
    {
        _workers.Add(workerController);
        _characterModels.Add(workerController.CharacterModel);
        _settlementController.SetCharacterAsSettlement(workerController);
        //todo add showing panel
    }

    private void AddHero(HeroModel heroModel, bool silent = false)
    {
        HeroController heroController;
        if (_uidHeroPairs.ContainsKey(heroModel.UID))
        {
            heroController = _uidHeroPairs[heroModel.UID];
        }
        else
        {
            heroController = _mainCharacterPool.CreateHeroController(heroModel);
            _characterModels.Add(heroModel);
            _uidHeroPairs.Add(heroModel.UID, heroController);
        }

        heroController.EnableView().TeleportToPosition(_settlementController.GetRandomPositionInBounds());
        _settlementController.SetCharacterAsSettlement(heroController, silent);
    }

    public List<HeroController> GetHeroes(bool onlyFree)
    {
        List<HeroController> heroes = _uidHeroPairs.Values.ToList().OrderBy(w => w.Level)
          .ToList();

        if (onlyFree)
        {
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i].squadController != null)
                {
                    heroes.RemoveAt(i);
                    i--;
                }
        }
        return heroes;
    }

    public bool IsHaveCharacterModel(CharacterModel characterModel)
    {
        return _characterModels.Contains(characterModel);
    }

    public WorkerController GetFreeWorker(Profession profession = Profession.None)
    {
        foreach (WorkerController worker in _workers)
        {
            if (worker.IsFree)
                return worker;
        }
        return null;
    }

    public void AddWarriors(WarriorModel warriorModel, int count, MilitaryYardComponent militaryYard = null)
    {
        WarriorController warriorController = _mainCharacterPool.CreateWarriorController(warriorModel, count);
        if (_warriorsCountPairs.ContainsKey(warriorModel))
            _warriorsCountPairs[warriorModel] += count;
        else
            _warriorsCountPairs.Add(warriorModel, warriorController.Count);

        if (militaryYard)
        {
            warriorController.EnableView().TeleportToPosition(militaryYard.GetBuildingController.GetExitPosition);
            _settlementController.SetCharacterAsSettlement(warriorController, false);
        }
        else
        {
            _settlementController.SetCharacterAsSettlement(warriorController, true);
        }
    }

    public int GetCountFreeWarrior(CharacterModel characterModel)
    {
        if (_warriorsCountPairs.ContainsKey(characterModel))
            return _warriorsCountPairs[characterModel];

        return 0;
    }

    public int GetCountFreeWarriors()
    {
        int count = 0;
        foreach (int warriorCount in _warriorsCountPairs.Values)
        {
            count += warriorCount;
        }

        return count;
    }

    public int GetAllWarriorCount()
    {
        int count = GetCountFreeWarriors();

        foreach (SquadController squadController in Squads)
        {
            foreach (List<KeyValuePair<WarriorModel, int>> listKeyValuePairs in squadController.slotsWarriors)
                foreach (KeyValuePair<WarriorModel, int> keyValuePairs in listKeyValuePairs)
                    count += keyValuePairs.Value;
        }

        return count;
    }

    public List<KeyValuePair<WarriorModel, int>> GetWarriors()
    {
        List<KeyValuePair<WarriorModel, int>> warriors = new();
        foreach (KeyValuePair<CharacterModel, int> warriorCountPair in _warriorsCountPairs)
        {
            if (warriorCountPair.Key is WarriorModel warriorModel)
                warriors.Add(new(warriorModel, warriorCountPair.Value));
        }

        warriors = warriors.OrderBy(w => w.Key.GetTypeBySquadTurn())
                  .ThenBy(w => w.Key.Rang)
                  .ToList();

        return warriors;
    }

    public void RemoveWarrior(WarriorModel model, int count)
    {
        if (!_warriorsCountPairs.ContainsKey(model))
            return;

        _warriorsCountPairs[model] -= count;
        if (_warriorsCountPairs[model] < 1)
            _warriorsCountPairs.Remove(model);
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
