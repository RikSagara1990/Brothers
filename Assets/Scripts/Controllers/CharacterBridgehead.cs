using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CharacterBridgehead : MonoBehaviour, IAnimControllerRunner
{
    [SerializeField] private List<CharacterAnimController> _warriorAnimControllers = new();
    [SerializeField] private List<Transform> _warriorPositions = new();
    [SerializeField] private List<Transform> _heroPositions = new();
    private bool _isInitialized;
    private Dictionary<TypeBySquadTurn, Dictionary<WarriorModel, int>> _currentWarriorCountByType = new();
    private List<HeroController> _currentHeroController = new();
    private SettlementController _settlementController;
    private ManagerTerrainGrid _managerTerrainGrid;
    private MainAnimControllerPool _mainAnimControllerPool;
    private int _maxWarriorCount, _currentWarriorsCount;

    [Inject]
    public void Construct(SettlementController settlementController, ManagerTerrainGrid managerTerrainGrid, MainAnimControllerPool mainAnimControllerPool)
    {
        _settlementController = settlementController;
        _managerTerrainGrid = managerTerrainGrid;
        _mainAnimControllerPool = mainAnimControllerPool;
    }

    private void OnDisable()
    {
        if (!_isInitialized)
            Initialize();
    }

    private void Initialize()
    {
        foreach (CharacterAnimController characterViewController in _warriorAnimControllers)
        {
            characterViewController.gameObject.SetActive(false);
        }

        _isInitialized = true;
        _settlementController.towmComponent.UpdateMaxWarriorsCount += UpdateCharacterCount;
    }

    private void OnDestroy()
    {
        _settlementController.towmComponent.UpdateMaxWarriorsCount -= UpdateCharacterCount;
    }

    public bool CanSetHero()
    {
        return _currentHeroController.Count < 3;
    }

    public void SetCharacter(CharacterBaseController character)
    {
        // character.DisableCharacterViewController();
        if (character is HeroController heroController)
            SetHeroes(heroController);
        else if (character is WarriorController warriorController)
            SetWarriors(warriorController);
    }

    public void RemoveCharacter(KeyValuePair<WarriorModel, int> warriors)
    {
        if (!_currentWarriorCountByType.ContainsKey(warriors.Key.GetTypeBySquadTurn()))
            return;

        Dictionary<WarriorModel, int> currentWarriorsByType = _currentWarriorCountByType[warriors.Key.GetTypeBySquadTurn()];
        if (!currentWarriorsByType.ContainsKey(warriors.Key))
            return;

        currentWarriorsByType[warriors.Key] -= warriors.Value;
        _currentWarriorsCount -= warriors.Value;
        if (currentWarriorsByType[warriors.Key] < 1)
            currentWarriorsByType.Remove(warriors.Key);

        UpdateCharacterCount();
    }

    public void SetHeroes(HeroController heroController)
    {
        if (heroController == null)
            return;

        if (_currentHeroController.Contains(heroController) || _currentHeroController.Count >= 3)
        {
            heroController.ClearAnimController();
            return;
        }

        _currentHeroController.Add(heroController);
        heroController.ToMove(_heroPositions[_currentHeroController.Count - 1].position);
    }

    public void RemoveHeroes(HeroController heroController)
    {
        if (!_currentHeroController.Contains(heroController))
        {
            _settlementController.RemoveCharacterAsSettlement(heroController);
            heroController.ClearAnimController();
            return;
        }

        _currentHeroController.Remove(heroController);
    }

    private void SetWarriors(WarriorController warriorController)
    {
        warriorController.ClearAnimController();

        Debug.Log($"Set warriors in Bridgehead with uid {warriorController.UID} with count {warriorController.Count}");
        if (!_currentWarriorCountByType.ContainsKey(warriorController.TypeBySquadTurn))
        {
            _currentWarriorCountByType.Add(warriorController.TypeBySquadTurn, new());
            _currentWarriorCountByType[warriorController.TypeBySquadTurn].Add(warriorController.Model, warriorController.Count);
        }

        else
        {
            Dictionary<WarriorModel, int> currentWarriorsByType = _currentWarriorCountByType[warriorController.TypeBySquadTurn];
            if (currentWarriorsByType.ContainsKey(warriorController.Model))
                currentWarriorsByType[warriorController.Model] += warriorController.Count;
            else
                currentWarriorsByType.Add(warriorController.Model, warriorController.Count);
        }

        _currentWarriorsCount += warriorController.Count;

        UpdateCharacterCount();
    }

    public void SetWarriors(KeyValuePair<WarriorModel, int> warriorCountPair)
    {
        Debug.Log($"Set warriors in Bridgehead with uid {warriorCountPair.Key.UID} with count {warriorCountPair.Value}");
        if (!_currentWarriorCountByType.ContainsKey(warriorCountPair.Key.GetTypeBySquadTurn()))
        {
            _currentWarriorCountByType.Add(warriorCountPair.Key.GetTypeBySquadTurn(), new());
            _currentWarriorCountByType[warriorCountPair.Key.GetTypeBySquadTurn()].Add(warriorCountPair.Key, warriorCountPair.Value);
        }

        else
        {
            Dictionary<WarriorModel, int> currentWarriorsByType = _currentWarriorCountByType[warriorCountPair.Key.GetTypeBySquadTurn()];
            if (currentWarriorsByType.ContainsKey(warriorCountPair.Key))
                currentWarriorsByType[warriorCountPair.Key] += warriorCountPair.Value;
            else
                currentWarriorsByType.Add(warriorCountPair.Key, warriorCountPair.Value);
        }

        _currentWarriorsCount += warriorCountPair.Value;

        UpdateCharacterCount();
    }

    private void UpdateCharacterCount()
    {
        int viewIndex = 0;

        int warriorsMaxCount = GetMaxWarriorsCount();
        foreach (TypeBySquadTurn typeBySquadTurn in Enum.GetValues(typeof(TypeBySquadTurn)))
        {
            if (!_currentWarriorCountByType.ContainsKey(typeBySquadTurn))
                continue;

            foreach (KeyValuePair<WarriorModel, int> warriorCountPair in _currentWarriorCountByType[typeBySquadTurn])
            {
                int countViews = (int)Math.Ceiling((double)warriorCountPair.Value / warriorsMaxCount * _warriorPositions.Count);

                for (int i = 0; i < countViews; i++)
                {
                    if (viewIndex < _warriorAnimControllers.Count)
                    {
                        _warriorAnimControllers[viewIndex].Initialize(warriorCountPair.Key, this);
                    }
                    else
                    {
                        CharacterAnimController animController = _mainAnimControllerPool.GetCharacterAnimController(warriorCountPair.Key);
                        animController.TeleportToPosition(_warriorPositions[viewIndex].position, false);
                        animController.LookTo(transform.forward);
                        _warriorAnimControllers.Add(animController);
                    }
                    viewIndex++;
                }
            }
        }

        if (_warriorAnimControllers.Count > viewIndex)
        {
            for (int i = _warriorAnimControllers.Count - 1; i > viewIndex; i--)
            {
                _warriorAnimControllers[i].gameObject.SetActive(false);
                _warriorAnimControllers.RemoveAt(i);
            }
        }
    }

    private int GetMaxWarriorsCount()
    {
        return _settlementController.towmComponent.GetMaxWarriorCount;
    }

    #region IAnimControllerRunner
    public void ClearAnimController()
    {
        foreach (CharacterAnimController characterAnimController in _warriorAnimControllers)
            characterAnimController.gameObject.SetActive(false);

        _warriorAnimControllers.Clear();
    }
    #endregion IAnimControllerRunner
}
