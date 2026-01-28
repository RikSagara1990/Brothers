using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CharacterBridgehead : MonoBehaviour
{
    [SerializeField] private List<CharacterAnimController> _characterAnimControllersPool = new();
    [SerializeField] private List<CharacterAnimController> _heroAnimControllersPool = new();
    private bool _isInitialized;
    private Dictionary<TypeBySquadTurn, Dictionary<WarriorModel, int>> _currentWarriorCountByType = new();
    private List<HeroController> _currentHeroController = new();
    private SettlementController _settlementController;
    private int _maxWarriorCount, _currentWarriorsCount;

    [Inject]
    public void Construct(SettlementController settlementController)
    {
        _settlementController = settlementController;
    }

    private void OnDisable()
    {
        if (!_isInitialized)
            Initialize();
    }

    private void Initialize()
    {
        foreach (CharacterAnimController characterViewController in _characterAnimControllersPool)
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

    public void SetCharacter(ICharacter character)
    {
        character.GetCharacterViewController().Hide();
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
        if(heroController == null)
            return; 
            
        if (_currentHeroController.Contains(heroController) || _currentHeroController.Count >= 3)
            return;

        _currentHeroController.Add(heroController);
        UpdateHeros();
    }

    public void RemoveHeroes(HeroController heroController)
    {
        if (!_currentHeroController.Contains(heroController))
        {
            _settlementController.RemoveCharacterAsSettlement(heroController);
            CharacterAnimController characterAnimController = heroController.GetCharacterViewController();
            characterAnimController.Hide();
            return;
        }

        _currentHeroController.Remove(heroController);
        UpdateHeros();
    }

    private void UpdateHeros()
    {
        for (int i = 0; i < _heroAnimControllersPool.Count; i++)
        {
            if (_currentHeroController.Count > i)
                _heroAnimControllersPool[i].Initialize(_currentHeroController[i].CharacterModel, null);
        }
        UpdateHeroes();
    }

    private void SetWarriors(WarriorController warriorController)
    {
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

        int warriorsMaxCount = _currentWarriorsCount > _settlementController.towmComponent.GetMaxWarriorCount ? _currentWarriorsCount : _settlementController.towmComponent.GetMaxWarriorCount;
        foreach (TypeBySquadTurn typeBySquadTurn in Enum.GetValues(typeof(TypeBySquadTurn)))
        {
            if (!_currentWarriorCountByType.ContainsKey(typeBySquadTurn))
                continue;

            foreach (KeyValuePair<WarriorModel, int> warriorCountPair in _currentWarriorCountByType[typeBySquadTurn])
            {
                int countViews = (int)Math.Ceiling((double)warriorCountPair.Value / warriorsMaxCount * _characterAnimControllersPool.Count);

                for (int i = 0; i < countViews; i++)
                {
                    if (viewIndex < _characterAnimControllersPool.Count)
                    {
                        _characterAnimControllersPool[viewIndex].Initialize(warriorCountPair.Key);
                        viewIndex++;
                    }
                }
            }
        }

        for (int i = viewIndex; i < _characterAnimControllersPool.Count; i++)
            _characterAnimControllersPool[i].Hide();
    }

    private void UpdateHeroes()
    {
        for (int i = 0; i < _heroAnimControllersPool.Count; i++)
        {
            if (_currentHeroController.Count > i)
                _heroAnimControllersPool[i].Initialize(_currentHeroController[i].CharacterModel);
            else
                _heroAnimControllersPool[i].Hide();
        }
    }
}
