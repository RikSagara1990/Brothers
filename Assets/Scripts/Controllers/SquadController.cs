using System.Collections.Generic;
using GoldenBoy.FileLogger;
using Unity.Mathematics;
using UnityEngine;

public class SquadController : CharacterTaskRunner
{
    class WarriorValues
    {
        public WarriorModel Model;
        public int Count;
        public List<CharacterAnimController> CharacterAnimControllers;
    }
    public int MaxSquadWarriorCount => _maxSquadWarriorCount;
    public int CurrentSquadWarriorCount => _currentSquadWarriorCount;
    public bool IsPlayerSquad => _playerData != null;

    [SerializeField] private CharacterAnimControllerPool characterAnimControllerPool;
    [SerializeField] private PlayerData _playerData;

    public List<HeroController> heroes = new();
    public List<List<KeyValuePair<WarriorModel, int>>> warriors = new();
    public bool IsActive => _active;
    public bool IsEmpty => heroes.Count == 0 && warriors.Count == 0;

    private int _health;
    private int _attack;
    private int _maxSquadWarriorCount = 0, _currentSquadWarriorCount = 0;
    private List<Dictionary<WarriorModel, WarriorValues>> _currentWarriorsCount = new(3);
    private Dictionary<WarriorModel, int> _currentWoundedWarriors = new();
    private Dictionary<CharacterAnimController, Vector3> _controllerSquadPosPairs;
    private int _warriorCountForOneCharacterAC;
    private bool _active;

    #region TaskRunner
    public override void SetAction(ActionType actionType)
    {
        foreach (CharacterAnimController characterAnimController in _controllerSquadPosPairs.Keys)
            characterAnimController.SetAction(actionType);
    }

    public override void LookTo(Vector3 direction)
    {
        if (direction == Vector3.zero) return;

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.LookRotation(direction);

        float angle = Quaternion.Angle(startRotation, targetRotation);
        if (angle > 90) //set mirror position;
        {
            Dictionary<CharacterAnimController, Vector3> newPositions = new Dictionary<CharacterAnimController, Vector3>();
            foreach (CharacterAnimController key in _controllerSquadPosPairs.Keys)
            {
                Vector3 oldPos = _controllerSquadPosPairs[key];
                Vector3 newPos = new Vector3(-oldPos.x, oldPos.y, oldPos.z);
                newPositions[key] = newPos;
            }
            _controllerSquadPosPairs = newPositions;
        }
    }
    protected override void HideView()
    {
        foreach (CharacterAnimController characterAnimController in _controllerSquadPosPairs.Keys)
        {
            characterAnimController.gameObject.SetActive(false);
        }

        _active = false;
    }

    public override string GetUID()
    {
        string uids = "";
        foreach (HeroController hero in heroes)
            uids += $"{hero.UID},";
        for (int i = 0; i < warriors.Count; i++)
        {
            uids += $"slot{i}:";
            foreach (KeyValuePair<WarriorModel, int> keyValuePair in warriors[i])
                uids += $"{keyValuePair.Key.UID} : {keyValuePair.Value},";
        }

        return uids;
    }
    #endregion TaskRunner

    public void OnEnable()
    {
        if (heroes == null || heroes.Count == 0)
        {
            gameObject.SetActive(false);
            FileLogger.LogError($"Can't Initialize SquadController on {this} because missing Heroes");
            return;
        }

        Create(heroes, null);
        if (!IsPlayerSquad)
            Show();
    }

    public void Create(List<HeroController> heroes, List<List<KeyValuePair<WarriorModel, int>>> warriors = null)
    {
        foreach (HeroController hero in heroes)
        {
            if (hero == null)
                continue;
            hero.squadController = this;
        }
        if (_playerData)
        {
            if (this.heroes.Count != 0)
            {
                foreach (HeroController hero in this.heroes)
                {
                    if (hero != null)
                        hero.squadController = null;
                }
            }

            if (this.warriors.Count != 0)
            {
                foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in this.warriors)
                {
                    foreach (KeyValuePair<WarriorModel, int> warriorCountPair in slotWarriors)
                        _playerData.AddWarriors(warriorCountPair.Key, warriorCountPair.Value);
                }
            }

            foreach (List<KeyValuePair<WarriorModel, int>> slotWarriors in warriors)
            {
                foreach (KeyValuePair<WarriorModel, int> warriorCountPair in slotWarriors)
                    _playerData.RemoveWarrior(warriorCountPair.Key, warriorCountPair.Value);
            }
        }

        this.heroes = heroes;
        this.warriors = warriors;

        UpdateSquadHeroesCount();
        UpdateSquadWarriorCount();
    }

    private void Show(Transform positionTr = null)
    {
        if (positionTr)
            transform.position = positionTr.position;

        SetHeroViews();
        SetWarriorViews(warriors);
        gameObject.SetActive(true);
        _active = true;
    }

    private void UpdateSquadHeroesCount()
    {
        _maxSquadWarriorCount = 0;
        foreach (HeroController hero in heroes)
        {
            if (hero != null)
                _maxSquadWarriorCount += hero.SquadCount;
        }
    }

    private void UpdateSquadWarriorCount()
    {
        _currentSquadWarriorCount = 0;
        foreach (List<KeyValuePair<WarriorModel, int>> warriorsList in warriors)
        {
            foreach (KeyValuePair<WarriorModel, int> warriorCount in warriorsList)
            {
                _currentSquadWarriorCount += warriorCount.Value;
            }
        }
    }

    private void CalculateWarriorCountForOneController()
    {
        _warriorCountForOneCharacterAC = _maxSquadWarriorCount / warriors.Count / GameSettings.SquadWarriorViewCountForSlot;
    }

    private void SetWarriorViews(List<List<KeyValuePair<WarriorModel, int>>> warriors)
    {
        CalculateWarriorCountForOneController();

        _currentWarriorsCount.Clear();
        for (int i = 0; i < warriors.Count; i++)
        {
            List<KeyValuePair<WarriorModel, int>> warriorViewCounts = GameSettings.CalculateWarriorViewCount(warriors[i], _warriorCountForOneCharacterAC);
            Dictionary<WarriorModel, int> warriorViewCountDict = new();
            int warriorsCount = 0;
            foreach (KeyValuePair<WarriorModel, int> warriorViewCount in warriorViewCounts)
            {
                warriorViewCountDict.Add(warriorViewCount.Key, warriorViewCount.Value);
                warriorsCount += warriorViewCount.Value;
            }
            bool even = warriorsCount % 2 == 0;
            float xPos = even ? GameSettings.SquadLineXDistance / 2 : 0 - (math.floor(warriorsCount / 2) * GameSettings.SquadLineXDistance);
            Vector3 startRowPos = new Vector3(xPos, 0, 0 - ((i + 1) * GameSettings.SquadLineZDistance)); //+ 1 - because heroes is first 

            _currentWarriorsCount[i] = new();
            int activeViewCount = 0;
            foreach (KeyValuePair<WarriorModel, int> keyValuePair in warriors[i])
            {
                WarriorValues warriorValues = new() { Model = keyValuePair.Key, Count = keyValuePair.Value };

                if (warriorViewCountDict.ContainsKey(keyValuePair.Key))
                {
                    for (int x = 0; x < warriorViewCountDict[keyValuePair.Key]; x++)
                    {
                        CharacterAnimController characterAnimController = characterAnimControllerPool.GetCharacterAnimController(keyValuePair.Key);
                        warriorValues.CharacterAnimControllers.Add(characterAnimController);
                        Vector3 squadPosition = new Vector3(startRowPos.x + ((i + activeViewCount) * GameSettings.SquadLineXDistance), startRowPos.y, startRowPos.z);
                        _controllerSquadPosPairs.Add(characterAnimController, squadPosition);
                        characterAnimController.transform.position = transform.position + transform.rotation * squadPosition;

                    }
                }
                _currentWarriorsCount[i].Add(keyValuePair.Key, warriorValues);
            }
        }
    }

    private void SetHeroViews()
    {
        bool heroesEvenCount = heroes.Count % 2 == 0;
        float heroesXStartPos = heroesEvenCount ? GameSettings.SquadLineXDistance / 2 : 0 - (math.floor(heroes.Count / 2) * GameSettings.SquadLineXDistance);

        for (int i = 0; i < GameSettings.SquadHeroCount && i < heroes.Count; i++)
        {
            bool active = i < GameSettings.SquadHeroCount;
            if (active)
            {
                heroes[i].GetCharacterViewController().Hide();
                CharacterAnimController characterAnimController = characterAnimControllerPool.GetCharacterAnimController(heroes[i].CharacterModel);
                Vector3 pos = new Vector3(heroesXStartPos + i * GameSettings.SquadLineXDistance, 0, 0);
                _controllerSquadPosPairs.Add(characterAnimController, pos);
                characterAnimController.transform.position = transform.position + transform.rotation * pos;
            }
        }
    }

    // private void UpdateWarriorView(int slotIndex)
    // {
    //     Dictionary<WarriorModel, WarriorValues> currentWarriorViewsInSlot = _currentWarriorsCount[slotIndex];
    //     int allWarriorIconsCount = 0;
    //     foreach (KeyValuePair<WarriorModel, int> warriorsClot in warriors[0])
    //     {
    //         int characterACCount = warriorsClot.Value / warriorCountForOneCharacterAC;
    //         if (characterACCount == 0)
    //             characterACCount = 1;
    //         pairsModelCharacterACCount.Add(new(warriorsClot.Key, characterACCount));
    //         allWarriorIconsCount += characterACCount;
    //     }
    // }


    private Vector3 GetCharacterPosition(CharacterAnimController characterAnimController)
    {
        if (!_controllerSquadPosPairs.ContainsKey(characterAnimController))
            return Vector3.zero;

        return transform.position + transform.rotation * _controllerSquadPosPairs[characterAnimController];
    }

    private void FixedUpdate()
    {
        foreach (CharacterAnimController characterLocalPos in _controllerSquadPosPairs.Keys)
        {
            UpdateCharacterPosition(characterLocalPos);
        }
    }

    private void UpdateCharacterPosition(CharacterAnimController characterAnimController)
    {
        Vector3 startPosition = transform.position;
        Vector3 targetPosition = GetCharacterPosition(characterAnimController);

        float distance = Vector3.Distance(transform.position, targetPosition);
        if (distance <= 0.1f)
            return;

        Vector3 direction = (targetPosition - startPosition).normalized;
        characterAnimController.LookTo(direction);
        if (distance > 0.5 && distance < 2)
        {
            float acceleration = Mathf.Clamp(distance * GameSettings.SquadSpeedMultiplier, 1f, 10f);
            float effectiveSpeed = GameSettings.CharacterSpeed * acceleration;

            float t = effectiveSpeed * Time.fixedDeltaTime / Mathf.Max(distance, 0.1f);
            characterAnimController.transform.position = Vector3.Lerp(transform.position, targetPosition, t);
        }
        else
        {
            characterAnimController.transform.position = Vector3.MoveTowards(transform.position, targetPosition, GameSettings.CharacterSpeed * Time.fixedDeltaTime);
        }
    }
}
