using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

public class SquadController : MonoBehaviour, ITaskRunner, ISquadPanel
{
    class WarriorValues
    {
        public WarriorModel Model;
        public int Count;
        public List<CharacterAnimController> CharacterAnimControllers;
    }
    public event Action ChangeHealthEvent;
    public event Action StartBattleEvent;
    public event Action FinishBattleEvent;
    public int MaxSquadWarriorCount => _maxSquadWarriorCount;
    public int CurrentSquadWarriorCount => _currentSquadWarriorCount;

    [SerializeField] private CharacterAnimControllerPool characterAnimControllerPool;
    [SerializeField] protected Transform _panelPosition;
    [SerializeField] protected Transform _selectedPosition;

    public List<HeroController> heroes = new();
    public List<List<KeyValuePair<WarriorModel, int>>> slotsWarriors = new();
    public bool IsActive => _active;
    public bool IsEmpty => heroes.Count == 0 && slotsWarriors.Count == 0;
    public int MaxHealth => _maxHealth;
    public int Health => _currentHealth;

    private int _maxHealth;
    private int _currentHealth;
    private int _attack;
    private int _maxSquadWarriorCount = 0, _currentSquadWarriorCount = 0;
    private bool _isInBattle = false;
    private List<Dictionary<WarriorModel, WarriorValues>> _currentWarriorsCount = new(3);
    private Dictionary<WarriorModel, int> _currentWoundedWarriors = new();
    private Dictionary<CharacterAnimController, Vector3> _controllerSquadPosPairs = new();
    private Dictionary<int, List<CharacterAnimController>> _slotIndexAnimControllersPairs = new();
    private int _warriorCountForOneCharacterAC;
    private Vector3 _previousPosition;
    private bool IsSelected;
    protected bool _active;
    protected bool _isInitialized;
    protected bool _isMoving;
    protected ITask _task;
    protected UIManager _uiManager;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }

    protected virtual void ShowView(Transform positionTr = null)
    {
        if (positionTr)
            transform.position = positionTr.position;

        _slotIndexAnimControllersPairs = new();
        SetHeroViews();
        SetWarriorViews(slotsWarriors);
        gameObject.SetActive(true);
        _active = true;
        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    #region ITaskRunner
    public void SetAction(ActionType actionType)
    {
        foreach (CharacterAnimController characterAnimController in _controllerSquadPosPairs.Keys)
        {
            if (actionType == ActionType.Dead)
            {
                float randomY = UnityEngine.Random.Range(0f, 360f);
                characterAnimController.transform.rotation = Quaternion.Euler(0, randomY, 0);
                float deadAnimTime = characterAnimController.GetCachedAnimationDuration("Dead");
                characterAnimController.SetAction(actionType);
                StartCoroutine(Extensions.InvokeWithTime(() => HideView(), deadAnimTime));
            }
            else
            {
                StartCoroutine(Extensions.InvokeWithTime(() => characterAnimController.SetAction(actionType), UnityEngine.Random.Range(0, 0.6f)));
            }
        }
    }

    public void LookTo(Vector3 direction)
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
    public virtual void HideView()
    {
        foreach (CharacterAnimController characterAnimController in _controllerSquadPosPairs.Keys)
        {
            characterAnimController.gameObject.SetActive(false);
        }
        _controllerSquadPosPairs.Clear();

        _active = false;
        _uiManager.ObjectPanelPool.RemovePanelObject(this);
    }

    public string GetUID()
    {
        string uids = "";
        foreach (HeroController hero in heroes)
        {
            if (hero == null)
                continue;

            uids += $"{heroes.IndexOf(hero)}:{hero.UID},";
        }
        for (int i = 0; i < slotsWarriors.Count; i++)
        {
            if (slotsWarriors[i] == null)
                continue;
            uids += $"slot{i}:";
            foreach (KeyValuePair<WarriorModel, int> keyValuePair in slotsWarriors[i])
                uids += $"{keyValuePair.Key.UID} : {keyValuePair.Value},";
        }
        return uids;
    }

    public virtual void SetTask(ITask task)
    {
        if (task == null)
            return;

        _task = task;

        if (!IsActive)
            ShowView();
    }

    public virtual void RemoveTask(ITask task)
    {
        if (_task != task)
            return;

        _task = null;
    }

    public bool IsHaveTask(ITask task = null)
    {
        if (task == null)
            return _task != null;

        return _task == task;
    }

    public bool IsLookToVector(Vector3 vector3)
    {
        Vector3 viewPosition = transform.position;
        Vector3 currentForward = transform.forward;
        Vector3 directionToNext = (vector3 - viewPosition).normalized;
        float angle = Vector3.Angle(currentForward, directionToNext);
        return angle == 0;
    }

    public void SetPositionWithRotation(Vector3 vector3)
    {
        if (!IsLookToVector(vector3))
        {
            Vector3 direction = (vector3 - transform.position).normalized;
            LookTo(direction);
        }
        transform.position = vector3;
    }

    public virtual Vector3 GetPosition()
    {
        return transform.position;
    }

    public void SetPath(List<Vector3> pathPoints)
    {
        //todo
        Debug.LogError("SquadController SetPath not implemented");
    }

    #endregion ITaskRunner

    #region ISquadPanel

    public bool IsNeedToUpdateSelectedPanelPosition()
    {
        return _isMoving;
    }

    public virtual List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        return null;
    }

    public Vector3 GetSelectablePanelPosition()
    {
        return _panelPosition.position;
    }

    public void ToSelectObject()
    {
        _uiManager.ClickEffectSetPosition(_selectedPosition.position);
        _uiManager.ClickEffectSetActive(true);
    }

    public void UnselectObject()
    {
        _uiManager.ClickEffectSetActive(false);
    }

    public void Interact()
    {
        _uiManager.ObjectSelectedPanel.Show(this);
    }

    public Vector2 GetButtonSize()
    {
        return _selectedPosition.localScale;
    }

    public bool IsNeedShowPanel()
    {
        return gameObject.activeSelf;
    }

    public Vector3 GetPanelPosition()
    {
        return _selectedPosition.position;
    }

    public bool IsNeedToUpdatePosition()
    {
        return _isMoving;
    }

    public List<Sprite> GetSquadIcon()
    {
        List<Sprite> icons = new(3);
        bool isHaveHero = false;
        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i] == null)
            {
                icons.Add(null);
            }

            else
            {
                isHaveHero = true;
                icons.Add(heroes[i].CharacterModel.GetIcon);
            }
        }

        if (isHaveHero)
            return icons;

        int iconIndex = 0;
        foreach (List<KeyValuePair<WarriorModel, int>> warriors in slotsWarriors)
        {
            if (warriors.Count > 1)
            {
                icons[iconIndex] = warriors[0].Key.GetIcon;
                iconIndex++;
            }
        }

        return icons;
    }

    public Vector3 GetHealthPanelPosition()
    {
        return _selectedPosition.position - transform.forward * (GameSettings.SquadLineXDistance + 3f) * _slotIndexAnimControllersPairs.Count;
    }

    public float GetHealthPercent()
    {
        return (float)Health / MaxHealth;
    }

    public bool IsShowHealthPanel()
    {
        return _isInBattle;
    }

    public WorldPanelType Type => WorldPanelType.Squad;

    #endregion ISquadPanel

    public virtual void OnEnable()
    {
        if (heroes == null || heroes.Count == 0 && slotsWarriors == null || slotsWarriors.Count == 0)
        {
            gameObject.SetActive(false);
            FileLogger.LogError($"Can't Initialize SquadController on {this} because missing Heroes and Warriors");
            return;
        }

        if (!_isInitialized)
            Create(heroes, slotsWarriors);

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
        this.slotsWarriors = warriors;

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
        foreach (List<KeyValuePair<WarriorModel, int>> warriorsList in slotsWarriors)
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
        _warriorCountForOneCharacterAC = _maxSquadWarriorCount / slotsWarriors.Count / GameSettings.SquadWarriorViewCountForSlot;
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

            bool isEven = warriorsCount % 2 == 0;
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
                        _controllerSquadPosPairs.Add(characterAnimController, squadPosition);
                        if (_slotIndexAnimControllersPairs.ContainsKey(i))
                            _slotIndexAnimControllersPairs[i].Add(characterAnimController);
                        else
                            _slotIndexAnimControllersPairs.Add(i, new() { characterAnimController });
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

            CharacterAnimController worldCharacterAnimController = heroes[i].GetCharacterViewController();
            if (worldCharacterAnimController)
                worldCharacterAnimController.Hide();

            CharacterAnimController characterAnimController = characterAnimControllerPool.GetCharacterAnimController(heroes[i].CharacterModel);
            Vector3 pos = new Vector3(heroesXStartPos + i * GameSettings.SquadLineXDistance, 0, 0);
            _controllerSquadPosPairs.Add(characterAnimController, pos);
            characterAnimController.transform.position = transform.position + transform.rotation * pos;

            if (_slotIndexAnimControllersPairs.ContainsKey(i))
                _slotIndexAnimControllersPairs[i].Add(characterAnimController);
            else
                _slotIndexAnimControllersPairs.Add(i, new() { characterAnimController });
        }
    }

    private Vector3 GetCharacterPosition(CharacterAnimController characterAnimController)
    {
        if (!_controllerSquadPosPairs.ContainsKey(characterAnimController))
            return Vector3.zero;

        return transform.TransformPoint(_controllerSquadPosPairs[characterAnimController]);
    }

    private void FixedUpdate()
    {
        if (_currentHealth <= 0)
            return;

        UpdateMoving();
        foreach (CharacterAnimController characterLocalPos in _controllerSquadPosPairs.Keys)
            UpdateCharacterPosition(characterLocalPos);
    }

    public void SetAction(ActionType actionType, int slotIndex)
    {
        if (!_slotIndexAnimControllersPairs.ContainsKey(slotIndex))
            return;

        foreach (CharacterAnimController characterAnimController in _slotIndexAnimControllersPairs[slotIndex])
            StartCoroutine(Extensions.InvokeWithTime(() => characterAnimController.SetAction(actionType), UnityEngine.Random.Range(0, 0.6f)));
    }

    private void UpdateMoving()
    {
        Vector3 currentPosition = transform.position;
        _isMoving = currentPosition != _previousPosition;
        _previousPosition = currentPosition;

        UpdateSelectedPosition();
    }

    private void UpdateSelectedPosition()
    {
        if (_uiManager.ObjectSelectedPanel.IsOpen(this))
            _uiManager.ClickEffectSetPosition(_selectedPosition.position);
    }

    private void UpdateCharacterPosition(CharacterAnimController characterAnimController)
    {
        Vector3 currentPosition = characterAnimController.transform.position;
        Vector3 targetPosition = GetCharacterPosition(characterAnimController);

        if (currentPosition == targetPosition)
        {
            if (characterAnimController.transform.localRotation != transform.localRotation)
                characterAnimController.transform.localRotation = transform.localRotation;

            return;
        }

        float distance = Vector3.Distance(currentPosition, targetPosition);

        float teleportThreshold = GameSettings.SquadLineXDistance * GameSettings.SquadLineZDistance * 3;
        float accelerationThreshold = 1f;
        float minDistanceThreshold = 0.1f;

        if (distance <= minDistanceThreshold)
        {
            characterAnimController.transform.position = targetPosition;
            return;
        }

        Vector3 direction = (targetPosition - currentPosition).normalized;
        characterAnimController.LookTo(direction);

        if (distance > teleportThreshold)
        {
            characterAnimController.transform.position = targetPosition;
            characterAnimController.transform.localRotation = transform.localRotation;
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

    public void ChangeHealth(int Health)
    {
        _currentHealth = Health;
        ChangeHealthEvent?.Invoke();

        if (_currentHealth <= 0)
            SetAction(ActionType.Dead);
    }

    public void StartBattle()
    {
        StartBattleEvent?.Invoke();
        _isInBattle = true;
        SetAction(ActionType.Attack);
    }
    public void FinishBattle()
    {
        FinishBattleEvent?.Invoke();
        _isInBattle = false;
        SetAction(ActionType.None);
    }
}
