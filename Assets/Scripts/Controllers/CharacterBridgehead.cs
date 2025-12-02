using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CharacterBridgehead : MonoBehaviour
{
    [SerializeField] private List<CharacterAnimController> _characterAnimControllersPool = new();
    [SerializeField] private List<CharacterAnimController> _heroAnimControllersPool = new();
    private bool _isInitialized;
    private Dictionary<TypeBySquadTurn, Dictionary<string, WarriorController>> _currentWarriorsByTypeUid = new();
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

    public void RemoveCharacter(ICharacter character, int count)
    {
        if (!_currentWarriorsByTypeUid.ContainsKey(character.TypeBySquadTurn))
            return;

        Dictionary<string, WarriorController> currentWarriorsByType = _currentWarriorsByTypeUid[character.TypeBySquadTurn];
        if (!currentWarriorsByType.ContainsKey(character.UID))
            return;

        currentWarriorsByType[character.UID].Count -= count;
        if (currentWarriorsByType[character.UID].Count < 1)
            currentWarriorsByType.Remove(character.UID);

        UpdateCharacterCount();
    }

    private void SetHeroes(HeroController heroController)
    {
        if (_currentHeroController.Contains(heroController) || _currentHeroController.Count >= 3)
            return;

        _currentHeroController.Add(heroController);
        UpdateHeros();
    }

    public void RemoveHeroes(HeroController heroController)
    {
        if (!_currentHeroController.Contains(heroController))
            return;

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
        if (!_currentWarriorsByTypeUid.ContainsKey(warriorController.TypeBySquadTurn))
        {
            _currentWarriorsByTypeUid.Add(warriorController.TypeBySquadTurn, new());
            _currentWarriorsByTypeUid[warriorController.TypeBySquadTurn].Add(warriorController.UID, warriorController);
        }

        else
        {
            Dictionary<string, WarriorController> currentWarriorsByType = _currentWarriorsByTypeUid[warriorController.TypeBySquadTurn];
            if (currentWarriorsByType.ContainsKey(warriorController.UID))
                currentWarriorsByType[warriorController.UID].Count += warriorController.Count;
            else
                currentWarriorsByType.Add(warriorController.UID, warriorController);
        }

        _currentWarriorsCount += warriorController.Count;

        UpdateCharacterCount();
    }

    private void UpdateCharacterCount()
    {
        int viewIndex = 0;

        int warriorsMaxCount = _currentWarriorsCount > _settlementController.towmComponent.GetMaxWarriorCount ? _currentWarriorsCount : _settlementController.towmComponent.GetMaxWarriorCount;
        foreach (TypeBySquadTurn typeBySquadTurn in Enum.GetValues(typeof(TypeBySquadTurn)))
        {
            if (!_currentWarriorsByTypeUid.ContainsKey(typeBySquadTurn))
                continue;

            foreach (WarriorController warriorController in _currentWarriorsByTypeUid[typeBySquadTurn].Values)
            {
                int countViews = (int)Math.Ceiling((double)warriorController.Count / warriorsMaxCount * _characterAnimControllersPool.Count);

                for (int i = 0; i < countViews; i++)
                {
                    if (viewIndex < _characterAnimControllersPool.Count)
                    {
                        _characterAnimControllersPool[viewIndex].Initialize(warriorController.CharacterModel);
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
