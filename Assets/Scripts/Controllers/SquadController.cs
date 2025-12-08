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

    [SerializeField] private CharacterAnimControllerPool characterAnimControllerPool;
    [SerializeField] protected Transform _panelPosition;

    public List<HeroController> heroes = new();
    public List<List<KeyValuePair<WarriorModel, int>>> warriors = new();
    public bool IsActive => _active;
    public bool IsEmpty => heroes.Count == 0 && warriors.Count == 0;
    public int MaxHealth => _maxHealth;
    public int Health => _currentHealth;

    private int _maxHealth;
    private int _currentHealth;
    private int _attack;
    private int _maxSquadWarriorCount = 0, _currentSquadWarriorCount = 0;
    private List<Dictionary<WarriorModel, WarriorValues>> _currentWarriorsCount = new(3);
    private Dictionary<WarriorModel, int> _currentWoundedWarriors = new();
    private Dictionary<CharacterAnimController, Vector3> _controllerSquadPosPairs = new();
    private int _warriorCountForOneCharacterAC;
    private Vector3 _previousPosition;
    protected bool _active;
    protected bool _isInitialized;
    protected bool _isMoving;

    #region CharacterTaskRunner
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

    protected virtual void ShowView(Transform positionTr = null)
    {
        if (positionTr)
            transform.position = positionTr.position;

        SetHeroViews();
        SetWarriorViews(warriors);
        gameObject.SetActive(true);
        _active = true;
    }

    public override string GetUID()
    {
        string uids = "";
        foreach (HeroController hero in heroes)
        {
            if (hero == null)
                continue;

            uids += $"{heroes.IndexOf(hero)}:{hero.UID},";
        }
        for (int i = 0; i < warriors.Count; i++)
        {
            if (warriors[i] == null)
                continue;
            uids += $"slot{i}:";
            foreach (KeyValuePair<WarriorModel, int> keyValuePair in warriors[i])
                uids += $"{keyValuePair.Key.UID} : {keyValuePair.Value},";
        }
        return uids;
    }

    public override void SetTask(ITask task)
    {
        base.SetTask(task);

        if (!IsActive)
            ShowView();
    }

    public override void RemoveTask(ITask task)
    {
        base.RemoveTask(task);
    }

    #endregion CharacterTaskRunner

    public virtual void OnEnable()
    {
        if (heroes == null || heroes.Count == 0)
        {
            gameObject.SetActive(false);
            FileLogger.LogError($"Can't Initialize SquadController on {this} because missing Heroes");
            return;
        }

        if (!_isInitialized)
            Create(heroes, warriors);

        ShowView();
    }

    public virtual void Create(List<HeroController> heroes, List<List<KeyValuePair<WarriorModel, int>>> warriors = null)
    {
        foreach (HeroController hero in heroes)
        {
            if (hero == null)
                continue;
            hero.squadController = this;
        }

        this.heroes = heroes;
        this.warriors = warriors;

        UpdateStats();
        _isInitialized = true;
    }

    private void UpdateStats()
    {
        _maxHealth = 0;
        _maxSquadWarriorCount = 0;
        _currentSquadWarriorCount = 0;
        foreach (HeroController hero in heroes)
        {
            if (hero != null)
            {
                _maxHealth += hero.GetHp;
                _maxSquadWarriorCount += hero.SquadCount;
            }
        }
        foreach (List<KeyValuePair<WarriorModel, int>> warriorsList in warriors)
        {
            foreach (KeyValuePair<WarriorModel, int> warriorCount in warriorsList)
            {
                _maxHealth += warriorCount.Key.GetBaseHp * warriorCount.Value;
                _currentSquadWarriorCount += warriorCount.Value;
            }
        }
        _currentHealth = _maxHealth;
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

            bool isEven =  warriorsCount % 2 == 0;
            float xStartPos = isEven ? GameSettings.SquadLineXDistance / 2 : 0;
            xStartPos = xStartPos - (math.floor(warriorsCount / 2) * GameSettings.SquadLineXDistance);
            float zStartPos = 0 - (i + 1) * GameSettings.SquadLineZDistance; //+ 1 - because heroes is first 

            _currentWarriorsCount.Add(new());
            int activeViewCount = 0;
            foreach (KeyValuePair<WarriorModel, int> keyValuePair in warriors[i])
            {
                WarriorValues warriorValues = new() { Model = keyValuePair.Key, Count = keyValuePair.Value, CharacterAnimControllers = new() };

                if (warriorViewCountDict.ContainsKey(keyValuePair.Key))
                {
                    for (int x = 0; x < warriorViewCountDict[keyValuePair.Key]; x++)
                    {
                        CharacterAnimController characterAnimController = characterAnimControllerPool.GetCharacterAnimController(keyValuePair.Key);
                        warriorValues.CharacterAnimControllers.Add(characterAnimController);
                        Vector3 squadPosition = new Vector3(xStartPos + (activeViewCount * GameSettings.SquadLineXDistance), 0, zStartPos);
                        Debug.Log(squadPosition);
                        _controllerSquadPosPairs.Add(characterAnimController, squadPosition);
                        characterAnimController.transform.position = transform.TransformPoint(squadPosition);
                        activeViewCount++;
                    }
                }
                _currentWarriorsCount[i].Add(keyValuePair.Key, warriorValues);
            }
        }
    }

    private void SetHeroViews()
    {
        int heroCount = 0;
        foreach (HeroController hero in heroes)
        {
            if (hero != null)
                heroCount++;
        }

        float heroesXStartPos = 0 - (math.floor(heroCount / 2) * GameSettings.SquadLineXDistance);

        for (int i = 0; i < GameSettings.SquadHeroCount && i < heroes.Count; i++)
        {
            if (heroes[i] == null)
                return;

            heroes[i].GetCharacterViewController().Hide();
            bool active = i < GameSettings.SquadHeroCount;
            if (active)
            {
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

        return transform.TransformPoint(_controllerSquadPosPairs[characterAnimController]);
    }

    private void FixedUpdate()
    {
        UpdateMoving();
        foreach (CharacterAnimController characterLocalPos in _controllerSquadPosPairs.Keys)
        {
            UpdateCharacterPosition(characterLocalPos);
        }
    }

    private void UpdateMoving()
    {
        Vector3 currentPosition = transform.position;
        _isMoving = currentPosition != _previousPosition;
        _previousPosition = currentPosition;
    }

    private void UpdateCharacterPosition(CharacterAnimController characterAnimController)
    {
        Vector3 currentPosition = characterAnimController.transform.position;
        Vector3 targetPosition = GetCharacterPosition(characterAnimController);

        float distance = Vector3.Distance(currentPosition, targetPosition);

        float teleportThreshold = GameSettings.SquadLineXDistance * GameSettings.SquadLineZDistance * 3;
        float accelerationThreshold = 1f;
        float minDistanceThreshold = 0.1f;

        if (distance <= minDistanceThreshold)
            return;

        Vector3 direction = (targetPosition - currentPosition).normalized;
        characterAnimController.LookTo(direction);

        if (distance > teleportThreshold)
        {
            characterAnimController.transform.position = targetPosition;
        }
        else if (distance > accelerationThreshold)
        {
            float accelerationFactor = Mathf.Clamp(distance * GameSettings.SquadSpeedMultiplier, 2f, 10f);
            float effectiveSpeed = GameSettings.CharacterSpeed * accelerationFactor;

            float t = effectiveSpeed * Time.fixedDeltaTime / distance;
            characterAnimController.transform.position = Vector3.Lerp(currentPosition, targetPosition, Mathf.Clamp01(t));
        }
        else
        {
            characterAnimController.transform.position = Vector3.MoveTowards(currentPosition, targetPosition, GameSettings.CharacterSpeed * Time.fixedDeltaTime);
        }
    }
}
