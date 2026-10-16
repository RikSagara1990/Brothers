using System;
using System.Collections.Generic;
using static GoldenBoy.Extensions;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using Newtonsoft.Json.Linq;
using Cysharp.Threading.Tasks;

public abstract class SquadController : MonoInitialize, ITaskRunner, ISquadWorldPanel, ILoadingDataObject
{
    public class CharacterPosValue
    {
        public Vector3 LocalPosition;
        public bool IsNeedToUpdatePosition;
    }
    public event Action ChangeHealthEvent;
    public event Action StartBattleEvent;
    public event Action FinishBattleEvent;
    [SerializeField] protected Transform _panelPosition;
    [SerializeField] protected Transform _selectedPosition;
    public Dictionary<int, CharacterBaseController> SlotsCharacters = new();
    private Dictionary<CharacterBaseController, int> _characterToSlotIndex = new();
    private Dictionary<string, int> _characterUidToSlotIndex = new();
    public bool IsInitialize => _isInitialized;
    public bool IsActive => _active;
    public bool IsEmpty => SlotsCharacters.Count == 0;
    public int MaxHealth
    {
        get
        {
            int maxHealth = 0;
            foreach (CharacterBaseController character in SlotsCharacters.Values)
                maxHealth += character.GetMaxHp;
            return maxHealth;
        }
    }
    public int Health
    {
        get
        {
            int health = 0;
            foreach (CharacterBaseController character in SlotsCharacters.Values)
                health += character.GetHp;
            return health;
        }
    }
    public virtual bool IsPlayerSquad => false;
    public bool IsInBattle => _isInBattle;
    public string UID => GetUID();

    protected Dictionary<CharacterSpineAnimation, CharacterPosValue> _controllerSquadPosPairs = new();
    private bool _isNeedUpdateCharactersPosition;
    private int _maxHealth;
    protected int _currentHealth;
    protected bool _isInBattle = false;
    private Vector3 _previousPosition;
    protected bool _active;
    protected bool _isInitialized;
    protected bool _isMoving;
    protected ITask _task;
    protected UIManager _uiManager;
    protected MainControllerPool _mainAnimControllerPool;
    protected ManagerTerrainGrid _managerTerrainGrid;
    protected WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(
    UIManager uiManager,
    MainControllerPool mainAnimControllerPool,
    ManagerTerrainGrid managerTerrainGrid,
    WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _uiManager = uiManager;
        _mainAnimControllerPool = mainAnimControllerPool;
        _managerTerrainGrid = managerTerrainGrid;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
    }

    public override async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_worldObjectRegistrationManager.IsInitialized);
        _managerTerrainGrid.Initialized += UpdatePositionByGrid;
        _worldObjectRegistrationManager.RegistrationObject(this);
    }

    public virtual void ShowView(Transform positionTr = null)
    {
        if (positionTr)
            transform.position = positionTr.position;
        else
            transform.position = GetPosition();

        SetCharacterViews();
        gameObject.SetActive(true);
        _active = true;
        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    #region ITaskRunner
    public void SetAction(ActionType actionType)
    {
        foreach (CharacterSpineAnimation characterAnimController in _controllerSquadPosPairs.Keys)
        {
            if (actionType == ActionType.Dead)
            {
                float randomY = UnityEngine.Random.Range(0f, 360f);
                characterAnimController.transform.rotation = Quaternion.Euler(0, randomY, 0);
                float deadAnimTime = characterAnimController.GetCachedAnimationDuration("Dead");
                characterAnimController.SetAction(actionType);
                StartCoroutine(InvokeWithTime(() => HideView(), deadAnimTime));
            }
            else
            {
                StartCoroutine(InvokeWithTime(() => characterAnimController.SetAction(actionType), UnityEngine.Random.Range(0f, 0.6f)));
            }
        }
    }

    public void SetAction(ActionType actionType, int slotIndex)
    {
        if (!SlotsCharacters.ContainsKey(slotIndex))
            return;

        CharacterSpineAnimation animController = SlotsCharacters[slotIndex].CharacterAnimController;
        if (animController == null)
            return;
        StartCoroutine(InvokeWithTime(() => animController.SetAction(actionType), UnityEngine.Random.Range(0.2f, 0.6f)));
    }

    public void LookTo(Vector3 direction)
    {
        if (direction == Vector3.zero) return;

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.LookRotation(direction);

        // float angle = Quaternion.Angle(startRotation, targetRotation);
        // if (angle > 90) //set mirror position;
        // {
        //     Dictionary<CharacterAnimController, Vector3> newPositions = new Dictionary<CharacterAnimController, Vector3>();
        //     foreach (CharacterAnimController key in _controllerSquadPosPairs.Keys)
        //     {
        //         Vector3 oldPos = _controllerSquadPosPairs[key];
        //         Vector3 newPos = new Vector3(-oldPos.x, oldPos.y, oldPos.z);
        //         newPositions[key] = newPos;
        //     }
        //     _controllerSquadPosPairs = newPositions;
        // }

        float angle = Quaternion.Angle(startRotation, targetRotation);
        if (angle > 90) //set mirror position;
        {
            foreach (CharacterSpineAnimation key in _controllerSquadPosPairs.Keys)
            {
                Vector3 oldPos = _controllerSquadPosPairs[key].LocalPosition;
                Vector3 newPos = new Vector3(-oldPos.x, oldPos.y, oldPos.z);
                _controllerSquadPosPairs[key].LocalPosition = newPos;
                _controllerSquadPosPairs[key].IsNeedToUpdatePosition = true;
            }
        }
        UpdateCharactersPositions(false, direction);
    }
    public void HideView()
    {
        foreach (CharacterSpineAnimation characterAnimController in _controllerSquadPosPairs.Keys)
        {
            characterAnimController.Disable();
        }
        _controllerSquadPosPairs.Clear();

        _active = false;
        _uiManager.ObjectPanelPool.RemovePanelObject(this);
    }

    protected void OnDestroy()
    {
        _worldObjectRegistrationManager.UnregistrationObject(this);
        _managerTerrainGrid.Initialized -= UpdatePositionByGrid;
    }

    public abstract string GetUID();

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

    private void UpdatePositionByGrid()
    {
        if (!_worldObjectRegistrationManager.IsInitialized)
        {
            Debug.LogError($"!IsInitialized", this);
            return;
        }

        Vector3 onGridPos = _managerTerrainGrid.Vector3ToTerrainPos(GetPosition());
        transform.position = onGridPos;
        UpdateCharactersPositions();
    }

    public virtual void SetPositionWithRotation(Vector3 vector3)
    {
        if (!IsActive)
            ShowView();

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

    public Vector2 GetGridPosition()
    {
        return _managerTerrainGrid.Vector3ToGridPos(transform.position);
    }

    public void SetPath(List<Vector3> pathPoints)
    {
        //todo
        Debug.LogError("SquadController SetPath not implemented", this);
    }

    #endregion ITaskRunner

    #region ISquadWorldPanel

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

    public virtual void Interact()
    {
        _uiManager.ObjectSelectedPanel.Show(this);
    }

    public Vector2 GetButtonSize()
    {
        return _selectedPosition.localScale;
    }

    public virtual bool IsNeedShowPanel()
    {
        if (_task != null)
            return false;

        return gameObject.activeSelf;
    }

    public virtual Vector3 GetPanelPosition()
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
        foreach (KeyValuePair<int, CharacterBaseController> slotCharacter in SlotsCharacters)
        {
            icons.Add(slotCharacter.Value.CharacterModel.GetIcon);
            if (icons.Count > 2)
                return icons;
        }

        return icons;
    }

    public Vector3 GetHealthPanelPosition()
    {
        return _selectedPosition.position - transform.forward * (GameSettings.SquadLineXDistance + 2f);
    }

    public float GetHealthPercent()
    {
        return (float)Health / MaxHealth;
    }

    public bool IsShowHealthPanel()
    {
        return _isInBattle && _task != null && _task.GetTaskType != TaskType.ManualAttackTask;
    }

    public virtual WorldPanelType Type => WorldPanelType.Squad;

    #endregion ISquadWorldPanel
    public virtual void Create(Dictionary<int, CharacterBaseController> slotsCharactersPair)
    {
        foreach (KeyValuePair<int, CharacterBaseController> slotCharacter in slotsCharactersPair)
            SetCharacter(slotCharacter.Key, slotCharacter.Value);

        UpdateStats();
    }

    public virtual void UpdateSquad()
    {
        UpdateStats();
        if (_active)
            SetCharacterViews();
    }

    public virtual void RemoveCharacter(CharacterBaseController character)
    {
        if (!SlotsCharacters.ContainsValue(character))
            return;

        int currentslotIndex = character.SquadSlot;
        SlotsCharacters.Remove(currentslotIndex);
        _characterToSlotIndex.Remove(character);
        _characterUidToSlotIndex.Remove(character.UID);
        character.ChangeHealthEvent -= (value) => UpdateStats();
        UpdateSquad();
        UpdateStats();

        if (character.SquadController == this)
            character.RemoveSquad();
    }

    public virtual void SetCharacter(int slot, CharacterBaseController character = null)
    {
        if (SlotsCharacters.ContainsKey(slot))
        {
            if (SlotsCharacters[slot] == character)
                return;

            _characterToSlotIndex.Remove(SlotsCharacters[slot]);
            _characterUidToSlotIndex.Remove(character.UID);
            SlotsCharacters[slot].RemoveSquad();
            SlotsCharacters.Remove(slot);
        }

        if (character != null)
        {
            if (SlotsCharacters.ContainsValue(character))
                RemoveCharacter(character);

            SlotsCharacters.Add(slot, character);
            character.SetSquad(slot, this);
            character.ChangeHealthEvent += (value) => UpdateStats();
            _characterToSlotIndex.Add(character, slot);
            _characterUidToSlotIndex.Add(character.UID, slot);
        }

        UpdateSquad();
        UpdateStats();
    }

    protected virtual void UpdateStats()
    {
        _maxHealth = 0;
        _currentHealth = 0;
        foreach (CharacterBaseController character in SlotsCharacters.Values)
        {
            _maxHealth += character.GetMaxHp;
            _currentHealth += character.GetHp;
        }

        ChangeHealthEvent?.Invoke();
    }

    private void SetCharacterViews()
    {
        _controllerSquadPosPairs.Clear();

        float charXStartPos = -1 * GameSettings.SquadLineXDistance;
        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                int slotIndex = x + (y * 3);
                if (SlotsCharacters.ContainsKey(slotIndex))
                {
                    CharacterBaseController character = SlotsCharacters[slotIndex];
                    Vector3 pos = new Vector3(charXStartPos + x * GameSettings.SquadLineXDistance, 0, y * -1 * GameSettings.SquadLineZDistance);
                    CharacterSpineAnimation animController = character.EnableView();
                    animController.transform.localEulerAngles = new Vector3(GameSettings.WorldObjectRotationX, 0f, 0f);
                    Debug.LogError($"{animController} set rotation", animController);
                    if (_controllerSquadPosPairs.ContainsKey(animController))
                    {
                        FileLogger.LogError($"SquadController {this} already contains animController {animController}", gameObject);
                        FileLogger.LogError($"AnimController {animController}", animController.gameObject);
                        continue;
                    }
                    _controllerSquadPosPairs.Add(animController, new CharacterPosValue() { LocalPosition = pos, IsNeedToUpdatePosition = true });
                    animController.StopMoving();
                }
            }
        }
        _isNeedUpdateCharactersPosition = true;
    }

    private Vector3 GetCharacterPosition(CharacterSpineAnimation characterAnimController)
    {
        if (!_controllerSquadPosPairs.ContainsKey(characterAnimController))
            return Vector3.zero;

        return transform.TransformPoint(_controllerSquadPosPairs[characterAnimController].LocalPosition);
    }

    private void FixedUpdate()
    {
        if (_currentHealth <= 0)
            return;

        if (IsNeedUpdateMoving())
            UpdateMoving();

        if (_isNeedUpdateCharactersPosition)
        {
            _isNeedUpdateCharactersPosition = false;
            UpdateCharactersPositions();
        }
    }

    private void UpdateCharactersPositions(bool checkNeedToUpdate = true, Vector3 direction = default)
    {
        foreach (CharacterSpineAnimation characterLocalPos in _controllerSquadPosPairs.Keys)
        {
            if (!checkNeedToUpdate || _controllerSquadPosPairs[characterLocalPos].IsNeedToUpdatePosition)
            {
                UpdateCharacterPosition(characterLocalPos, direction);
                if (_controllerSquadPosPairs[characterLocalPos].IsNeedToUpdatePosition)
                    _isNeedUpdateCharactersPosition = true;
            }
        }
    }

    private bool IsNeedUpdateMoving() => transform.position != _previousPosition;

    private void UpdateMoving()
    {
        Vector3 currentPosition = transform.position;
        _isMoving = currentPosition != _previousPosition;
        _previousPosition = currentPosition;
        foreach (CharacterPosValue posValue in _controllerSquadPosPairs.Values)
            posValue.IsNeedToUpdatePosition = true;
        _isNeedUpdateCharactersPosition = true;

        UpdateSelectedPosition();
    }

    private void UpdateSelectedPosition()
    {
        if (_uiManager.ObjectSelectedPanel.IsOpen(this))
            _uiManager.ClickEffectSetPosition(_selectedPosition.position);
    }

    private void UpdateCharacterPosition(CharacterSpineAnimation characterAnimController, Vector3 direction = default)
    {
        Vector3 currentPosition = characterAnimController.transform.position;
        Vector3 targetPosition = GetCharacterPosition(characterAnimController);

        if (currentPosition == targetPosition)
        {
            // if (characterAnimController.transform.localRotation != transform.localRotation)
            //     characterAnimController.transform.localRotation = transform.localRotation;

            _controllerSquadPosPairs[characterAnimController].IsNeedToUpdatePosition = false;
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

        if (direction == default)
            direction = (targetPosition - currentPosition).normalized;
        characterAnimController.LookTo(direction);

        if (distance > teleportThreshold)
        {
            characterAnimController.transform.position = targetPosition;
            //characterAnimController.transform.localRotation = transform.localRotation;
            _controllerSquadPosPairs[characterAnimController].IsNeedToUpdatePosition = false;
        }
        else if (distance > accelerationThreshold)
        {
            float accelerationFactor = Mathf.Clamp(distance * GameSettings.SquadCharacterSpeedMultiplier, 2f, 10f);
            float effectiveSpeed = GameSettings.CharacterSpeed * accelerationFactor;

            float t = effectiveSpeed * Time.fixedDeltaTime / distance;
            characterAnimController.transform.position = Vector3.Lerp(currentPosition, targetPosition, Mathf.Clamp01(t));
        }
        else
        {
            characterAnimController.transform.position = Vector3.MoveTowards(currentPosition, targetPosition, GameSettings.CharacterSpeed * Time.fixedDeltaTime);
        }
    }

    public void ChangeHealth(int slot, int value)
    {
        SlotsCharacters[slot].ChangeHealth(value);
        ChangeHealthEvent?.Invoke();

        if (_currentHealth <= 0)
            SetAction(ActionType.Dead);
    }

    public virtual void StartBattle()
    {
        _isInBattle = true;
        SetAction(ActionType.Attack);
        StartBattleEvent?.Invoke();
    }
    public virtual void FinishBattle()
    {
        _isInBattle = false;
        SetAction(ActionType.None);
        FinishBattleEvent?.Invoke();
    }

    public int GetCharacterSlot(CharacterBaseController characterBaseController)
    {
        if (!SlotsCharacters.ContainsValue(characterBaseController))
            return -1;

        return characterBaseController.SquadSlot;
    }

    public CharacterBaseController GetCharacterBySlotInt(int index)
    {
        if (SlotsCharacters.ContainsKey(index))
        {
            return SlotsCharacters[index];
        }
        return null;
    }

    public CharacterBaseController GetCharacterByUid(string uid)
    {
        if (_characterUidToSlotIndex.ContainsKey(uid))
        {
            return SlotsCharacters[_characterUidToSlotIndex[uid]];
        }
        return null;
    }

    #region ILoadingDataObject
    public virtual void LoadData(JObject data)
    {
        _isInitialized = true;
    }
    #endregion ILoadingDataObject
}
