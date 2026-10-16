using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class BattleManager : MonoBehaviour
{
    //[SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad1;
    [SerializeField] private List<BattleCharacterSpineAnimator> _characterAnimControllersSquadLeft;
    //[SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad2;
    [SerializeField] private List<BattleCharacterSpineAnimator> _characterAnimControllersSquadRight;
    [SerializeField] Camera _battleCamera;
    [SerializeField] Material _backgroundMaterial;

    public SquadController LeftSideSquad;
    private ManualAttackTask _manualAttackTask;
    private BattleUiManager _battleUiManager;
    private List<CharacterBaseController> _charactersLine = new List<CharacterBaseController>();
    private Dictionary<Vector2Int, CharacterBattleSlot> _leftSlotsDictionary = new();
    private Dictionary<Vector2Int, CharacterBattleSlot> _rightSlotsDictionary = new();
    private CharacterBaseController _targetCharacter, _currentCharacter;
    private bool _selectedCharacter;
    private CameraManager _cameraManager;
    private LoadSceneManager _loadSceneManager;
    private InputManager _inputManager;
    private bool _skipTurn;
    private Action<string> _startBattleHandler;

    public class CharacterBattleSlot
    {
        public BattleSlot BattleSlot;
        public CharacterBaseController CharacterController;
        public BattleCharacterSpineAnimator CharacterAnimation;
    }

    [Inject]
    public void Construct(
        BattleUiManager battleUiManager,
         CameraManager cameraManager,
         LoadSceneManager loadSceneManager,
         InputManager inputManager)
    {
        _battleUiManager = battleUiManager;
        _cameraManager = cameraManager;
        _loadSceneManager = loadSceneManager;
        _inputManager = inputManager;
    }

    public void InitializeBattle(ManualAttackTask manualAttackTask)
    {
        _manualAttackTask = manualAttackTask;
        LoadBattleGrid(manualAttackTask.battleSceneUid);
        //LeftSideSquad = UnityEngine.Random.Range(0, 1) == 0 ? manualAttackTask.playerSquad : manualAttackTask.enemySquad;
        LeftSideSquad = manualAttackTask.playerSquad;
        SetCharacterAnimControllers(LeftSideSquad, Side.Left);
        SetCharacterAnimControllers(LeftSideSquad == manualAttackTask.playerSquad ? manualAttackTask.enemySquad : manualAttackTask.playerSquad, Side.Right);
        SetLine();
        _startBattleHandler = (sceneName) => StartBattle();
        _loadSceneManager.OnLoadingComplete += _startBattleHandler;

    }

    private void LoadBattleGrid(string battleGrindUid)
    {
        BattleGridModel battleGridModel = Resources.Load<BattleGridModel>($"{BattleGridModel.PathToResources}/{battleGrindUid}");
        if (battleGridModel == null)
            return;

        _backgroundMaterial.SetTexture("_BaseMap", battleGridModel.Background);
        for (int i = 0; i < _characterAnimControllersSquadLeft.Count; i++)
        {
            BattleCharacterSpineAnimator characterAnimation = _characterAnimControllersSquadLeft[i];
            BattleSlot battleSlot = battleGridModel.SlotLeft[i];
            SetBattleSlot(battleSlot, characterAnimation, _leftSlotsDictionary);
        }
        for (int i = 0; i < _characterAnimControllersSquadRight.Count; i++)
        {
            BattleCharacterSpineAnimator characterAnimation = _characterAnimControllersSquadRight[i];
            BattleSlot battleSlot = battleGridModel.SlotRight[i];
            SetBattleSlot(battleSlot, characterAnimation, _rightSlotsDictionary);
        }
    }

    private void SetBattleSlot(BattleSlot battleSlot, BattleCharacterSpineAnimator characterAnimation, Dictionary<Vector2Int, CharacterBattleSlot> slotDictionaty)
    {
        CharacterBattleSlot characterBattleSlot = new()
        {
            BattleSlot = battleSlot,
            CharacterAnimation = characterAnimation
        };
        slotDictionaty.Add(battleSlot.GridPosition, characterBattleSlot);
        characterAnimation.transform.position = battleSlot.Position;
    }

    private void SetCharacterAnimControllers(SquadController squad, Side side)
    {
        Dictionary<Vector2Int, CharacterBattleSlot> slotDictionaty = side == Side.Left ? _leftSlotsDictionary : _rightSlotsDictionary;
        List<CharacterBattleSlot> slots = new();
        foreach (CharacterBattleSlot slot in slotDictionaty.Values)
        {
            int index = (slot.BattleSlot.GridPosition.x * 3) + slot.BattleSlot.GridPosition.y;
            if (slots.Count > index)
                slots.Insert(slot.BattleSlot.GridPosition.y, slot);
            else
                slots.Add(slot);
        }


        for (int i = 0; i < slots.Count; i++)
        {
            BattleCharacterSpineAnimator battleCharacterAnimation = slots[i].CharacterAnimation;
            if (squad.SlotsCharacters.ContainsKey(i))
            {
                CharacterBaseController characterBaseController = squad.SlotsCharacters[i];
                battleCharacterAnimation.Initialize(characterBaseController.CharacterModel, characterBaseController);
                battleCharacterAnimation.SetSide(side);
                characterBaseController.CharacterAnimController = battleCharacterAnimation;
                _battleUiManager.InitializeCharacterBattlePanels(characterBaseController);
                slots[i].CharacterController = characterBaseController;
            }
            else
            {
                battleCharacterAnimation.Disable();
            }
        }
    }

    private void StartBattle()
    {
        _loadSceneManager.OnLoadingComplete -= _startBattleHandler;
        if (_loadSceneManager.CurrentSceneName != "BattleScene")
            return;
        _manualAttackTask.battleData = new();
        if (_manualAttackTask.IsAttack)
        {
            _manualAttackTask.battleData.SquadControllersUIDs.Add(_manualAttackTask.playerSquad.GetUID());
            _manualAttackTask.battleData.SquadControllersUIDs.Add(_manualAttackTask.enemySquad.GetUID());
        }
        else
        {
            _manualAttackTask.battleData.SquadControllersUIDs.Add(_manualAttackTask.enemySquad.GetUID());
            _manualAttackTask.battleData.SquadControllersUIDs.Add(_manualAttackTask.playerSquad.GetUID());
        }
        _cameraManager.Camera.enabled = false;
        _battleCamera.gameObject.SetActive(true);
        _inputManager.SetState(GameState.Battle);
        if (_manualAttackTask.IsAttack)
            FileLogger.Log($"Start battle :  {_manualAttackTask.playerSquad.transform.name} attack to {_manualAttackTask.enemySquad.transform.name}");
        else
            FileLogger.Log($"Start battle :  {_manualAttackTask.playerSquad.transform.name} deffence from {_manualAttackTask.enemySquad.transform.name}");
        FileLogger.Log($"Player team hp {_manualAttackTask.playerSquad.Health}");
        FileLogger.Log($"Enemy team hp {_manualAttackTask.enemySquad.Health}");
        StartNextTurn().Forget();
    }

    public void FinishBattle()
    {
        _battleCamera.gameObject.SetActive(false);
        _cameraManager.Camera.enabled = true;
        _inputManager.SetState(GameState.Game);
        _manualAttackTask.enemySquad.HideView();
        Destroy(_manualAttackTask.enemySquad.gameObject);
        _loadSceneManager.LoadWorldScene().Forget();
    }

    private void SetLine()
    {
        _charactersLine.Clear();

        List<CharacterBaseController> attackCharacters = new();
        SquadController attackSquad = _manualAttackTask.IsAttack ? _manualAttackTask.playerSquad : _manualAttackTask.enemySquad;
        attackCharacters.AddRange(attackSquad.SlotsCharacters.Values);
        for (int i = 0; i < attackCharacters.Count; i++)
        {
            if (attackCharacters[i].GetHp < 1)
                attackCharacters.RemoveAt(i);
        }

        SquadController defenceSquad = _manualAttackTask.IsAttack ? _manualAttackTask.enemySquad : _manualAttackTask.playerSquad;
        List<CharacterBaseController> defenceCharacters = new();
        defenceCharacters.AddRange(defenceSquad.SlotsCharacters.Values);
        for (int i = 0; i < defenceCharacters.Count; i++)
        {
            if (defenceCharacters[i].GetHp < 1)
                defenceCharacters.RemoveAt(i);
        }

        while (attackCharacters.Count > 0 && defenceCharacters.Count > 0)
        {
            int characterInd = UnityEngine.Random.Range(0, attackCharacters.Count - 1);
            _charactersLine.Add(attackCharacters[characterInd]);
            attackCharacters.RemoveAt(characterInd);
            characterInd = UnityEngine.Random.Range(0, defenceCharacters.Count - 1);
            _charactersLine.Add(defenceCharacters[characterInd]);
            defenceCharacters.RemoveAt(characterInd);
        }

        if (attackCharacters.Count > 0 || defenceCharacters.Count > 0)
        {
            List<CharacterBaseController> lostCharacters = attackCharacters.Count > 0 ? attackCharacters : defenceCharacters;
            while (lostCharacters.Count > 0)
            {
                _charactersLine.Insert(UnityEngine.Random.Range(2, attackCharacters.Count + 1), lostCharacters[0]);
                lostCharacters.RemoveAt(0);
            }
        }

        _battleUiManager.LinePanel.SetLine(_charactersLine);
    }

    public void SkipTurn()
    {
        _skipTurn = true;
    }

    private async UniTask StartNextTurn()
    {
        if (_manualAttackTask.battleData.battleSteps.Count == 0)
            await UniTask.WaitForSeconds(1);

        _currentCharacter = _charactersLine[0];

        _battleUiManager.ShowCharacterPanel(_currentCharacter);
        SetHightlightCharacter(_currentCharacter, OutlineType.Current);

        //find possible targets
        HashSet<CharacterBaseController> possibleTargetCharacters = GetPossibleTargetSlotsByClass(_currentCharacter);
        if (possibleTargetCharacters.Count > 0)
        {
            _targetCharacter = possibleTargetCharacters.First();
            _battleUiManager.ShowCharacterPanel(_targetCharacter);
            _battleUiManager.LinePanel.SetTarget(_targetCharacter);
            SetHightlightCharacters(possibleTargetCharacters, OutlineType.Simple);
            SetHightlightCharacter(_targetCharacter, OutlineType.Select);
        }

        _selectedCharacter = false;

        if (_currentCharacter.IsPlayerCharacter)
        {
            if (_targetCharacter != null)
            {
                _battleUiManager.SetActiveButtonCharacters(possibleTargetCharacters, true);
                _battleUiManager.SelectTargetCharacter(_targetCharacter);
            }

            await UniTask.WaitUntil(() => _selectedCharacter || _skipTurn);

            if (possibleTargetCharacters.Count > 0)
            {
                _battleUiManager.SetActiveButtonCharacters(possibleTargetCharacters, false);
            }

            _battleUiManager.DisableTargetCharacterButton();

            if (_skipTurn)
            {
                _skipTurn = false;
                await SetCharacterIntheEndOfLine(_currentCharacter);
                ClearHightlightCharacters();
                StartNextTurn().Forget();
                return;
            }
        }
        else
        {
            await UniTask.WaitForSeconds(1f);
            if (possibleTargetCharacters.Count <= 0)
            {
                await SetCharacterIntheEndOfLine(_currentCharacter);
                ClearHightlightCharacters();
                StartNextTurn().Forget();
                return;
            }
        }

        _battleUiManager.LinePanel.SetTarget(null);
        ClearHightlightCharacters();
        _battleUiManager.ShowCharacterPanel(_targetCharacter);
        Dictionary<CharacterBaseController, int> characterDamageDictionaty = GetCharactersWithDamage();
        BattleStep battleStep = new()
        {
            SquadTurnIndex = _currentCharacter.SquadController.IsPlayerSquad && _manualAttackTask.IsAttack ? 0 : 1,
            CharacterTurnUid = _currentCharacter.UID,
        };
        foreach (KeyValuePair<CharacterBaseController, int> characterWithDamage in characterDamageDictionaty)
        {
            BattleAction battleAction = new()
            {
                SquadTargetIndex = _targetCharacter.SquadController.IsPlayerSquad && _manualAttackTask.IsAttack ? 0 : 1,
                CharacterTargetUid = characterWithDamage.Key.UID,
                Value = characterWithDamage.Value
            };
            battleStep.Actions.Add(battleAction);
        }

        _manualAttackTask.battleData.battleSteps.Add(battleStep);
        FileLogger.Log($"Step {_manualAttackTask.battleData.battleSteps.Count}:");
        FileLogger.Log($"{_currentCharacter.SquadController.transform.name} attacked {_targetCharacter.SquadController.transform.name}");
        foreach (var item in battleStep.Actions)
        {
            FileLogger.Log($"{_currentCharacter.UID} attacked {item.CharacterTargetUid} with damage {item.Value}");
        }

        string animationName = _currentCharacter.CharacterModel.GetAttackType().ToString();
        animationName += ActionType.Attack.ToString();
        float animationDuration = _currentCharacter.CharacterAnimController.GetCachedAnimationDuration(animationName);
        _currentCharacter.CharacterAnimController.SetAction(ActionType.Attack);
        await UniTask.WaitForSeconds(animationDuration);

        float maxAnimationDuration = 0f;
        foreach (KeyValuePair<CharacterBaseController, int> characterWithDamage in characterDamageDictionaty)
        {
            characterWithDamage.Key.ChangeHealth(characterWithDamage.Value);

            if (_currentCharacter.CharacterModel.GetClass != CharacterClass.Support)
            {
                if (_targetCharacter.GetHp > 0)
                    animationDuration = _targetCharacter.CharacterAnimController.GetCachedAnimationDuration(ActionType.Hit.ToString());
                else
                    animationDuration = _targetCharacter.CharacterAnimController.GetCachedAnimationDuration(ActionType.Dead.ToString());

                if (animationDuration > maxAnimationDuration)
                    maxAnimationDuration = animationDuration;
            }
        }
        await UniTask.WaitForSeconds(maxAnimationDuration);

        if (_targetCharacter.GetHp <= 0)
        {
            _charactersLine.Remove(_targetCharacter);
            await _battleUiManager.LinePanel.Remove(_targetCharacter);

            if (_targetCharacter.SquadController.Health <= 0)
            {
                _battleUiManager.ShowEndBattlePanel(_manualAttackTask);
                return;
            }
        }

        await SetCharacterIntheEndOfLine(_currentCharacter);

        StartNextTurn().Forget();
    }

    private async UniTask SetCharacterIntheEndOfLine(CharacterBaseController characterBaseController)
    {
        if (!_charactersLine.Contains(characterBaseController))
            return;

        _charactersLine.Remove(characterBaseController);
        _charactersLine.Add(characterBaseController);
        await _battleUiManager.LinePanel.UpdatePositions(_charactersLine);
    }

    private Dictionary<CharacterBaseController, int> GetCharactersWithDamage()
    {
        List<CharacterBaseController> takeDamageCharacter = GetCharacterWithDamage();
        Dictionary<CharacterBaseController, int> charactersWithDamage = new();
        foreach (CharacterBaseController characterBaseController in takeDamageCharacter)
        {
            int valueDamage = GetAttackValue(_currentCharacter, characterBaseController);
            charactersWithDamage.Add(characterBaseController, valueDamage);
        }
        return charactersWithDamage;
    }

    private List<CharacterBaseController> GetCharacterWithDamage()
    {
        List<CharacterBaseController> takeDamageCharacter = new() { _targetCharacter };
        if (_currentCharacter.CharacterModel.GetClass is CharacterClass.None or CharacterClass.Tank or CharacterClass.Sniper or CharacterClass.ControlMage or CharacterClass.Healer or CharacterClass.Support)
            return takeDamageCharacter;

        else if (_currentCharacter.CharacterModel.GetClass is CharacterClass.Berserk or CharacterClass.Shooter or CharacterClass.OffensiveMage)
        {
            bool leftPanel = LeftSideSquad == _targetCharacter.SquadController;
            Dictionary<Vector2Int, CharacterBattleSlot> characterBattleSlots = leftPanel ? _leftSlotsDictionary : _rightSlotsDictionary;
            Vector2Int targetPos = characterBattleSlots.FirstOrDefault(x => x.Value.CharacterController == _targetCharacter).Key;
            Vector2Int nextTargetPos;
            if (characterBattleSlots[targetPos].BattleSlot.SlotType == SlotType.Front)
                nextTargetPos = targetPos + Vector2Int.right;
            else
                nextTargetPos = targetPos + Vector2Int.left;

            if (characterBattleSlots.ContainsKey(nextTargetPos) && characterBattleSlots[nextTargetPos].CharacterController != null)
                takeDamageCharacter.Add(characterBattleSlots[nextTargetPos].CharacterController);

            return takeDamageCharacter;
        }
        else
            return takeDamageCharacter;
    }

    private void SetHightlightCharacter(CharacterBaseController characterBaseController, OutlineType type)
    {
        bool leftPanel = LeftSideSquad == characterBaseController.SquadController;
        Dictionary<Vector2Int, CharacterBattleSlot> characterBattleSlots = leftPanel ? _leftSlotsDictionary : _rightSlotsDictionary;
        foreach (CharacterBattleSlot battleSlot in characterBattleSlots.Values)
            if (battleSlot.CharacterController == characterBaseController)
                battleSlot.CharacterAnimation.SetOutline(type);
    }

    private void SetHightlightCharacters(HashSet<CharacterBaseController> characterBaseControllers, OutlineType type)
    {
        bool leftPanel = LeftSideSquad == characterBaseControllers.First().SquadController;
        Dictionary<Vector2Int, CharacterBattleSlot> characterBattleSlots = leftPanel ? _leftSlotsDictionary : _rightSlotsDictionary;
        foreach (CharacterBattleSlot battleSlot in characterBattleSlots.Values)
            if (characterBaseControllers.Contains(battleSlot.CharacterController))
                battleSlot.CharacterAnimation.SetOutline(type);
    }

    private void ClearHightlightCharacters()
    {
        foreach (CharacterBattleSlot battleSlot in _leftSlotsDictionary.Values)
            battleSlot.CharacterAnimation.SetOutline(OutlineType.None);

        foreach (CharacterBattleSlot battleSlot in _rightSlotsDictionary.Values)
            battleSlot.CharacterAnimation.SetOutline(OutlineType.None);
    }

    public void Leave()
    {
        CharacterBaseController currentCharacter = _charactersLine[0];
        BattleStep battleStep = new()
        {
            SquadTurnIndex = currentCharacter.SquadController.IsPlayerSquad && _manualAttackTask.IsAttack ? 0 : 1,
            CharacterTurnUid = "leave"
        };
        _manualAttackTask.battleData.battleSteps.Add(battleStep);
        _battleUiManager.ShowEndBattlePanel(_manualAttackTask);
    }

    public HashSet<CharacterBaseController> GetPossibleTargetSlotsByClass(CharacterBaseController currentCharacter)
    {
        HashSet<CharacterBaseController> targetCharacters = new();
        CharacterClass characterClass = currentCharacter.CharacterModel.GetClass;
        SquadController targetSquad;
        if (characterClass is CharacterClass.Support or CharacterClass.Healer)
            targetSquad = currentCharacter.IsPlayerCharacter ? _manualAttackTask.playerSquad : _manualAttackTask.enemySquad;
        else
            targetSquad = currentCharacter.IsPlayerCharacter ? _manualAttackTask.enemySquad : _manualAttackTask.playerSquad;

        if (characterClass is CharacterClass.None or CharacterClass.Tank)
        {
            for (int i = 0; i < 3; i++)
            {
                if (CanTakeCharacterBySlot(targetSquad, i))
                {
                    targetCharacters.Add(targetSquad.SlotsCharacters[i]);
                }
                else
                {
                    if (CanTakeCharacterBySlot(targetSquad, i + 3))
                        targetCharacters.Add(targetSquad.SlotsCharacters[i + 3]);
                }
            }
        }
        else if (characterClass is CharacterClass.Berserk or CharacterClass.Sniper or CharacterClass.Shooter or CharacterClass.OffensiveMage or CharacterClass.ControlMage)
        {
            for (int i = 0; i < 6; i++)
            {
                if (CanTakeCharacterBySlot(targetSquad, i))
                    targetCharacters.Add(targetSquad.SlotsCharacters[i]);
            }
        }
        else if (characterClass is CharacterClass.Support or CharacterClass.Healer)
        {
            for (int i = 0; i < 6; i++)
            {
                if (CanTakeCharacterBySlot(targetSquad, i))
                {
                    CharacterBaseController targetCharacter = targetSquad.SlotsCharacters[i];
                    if (targetCharacter.GetHp != targetCharacter.GetMaxHp)
                        targetCharacters.Add(targetCharacter);
                }
            }
        }
        return targetCharacters;
    }

    private bool CanTakeCharacterBySlot(SquadController squadController, int slot)
    {
        return squadController.SlotsCharacters.ContainsKey(slot) && !squadController.SlotsCharacters[slot].IsDead;
    }

    private int GetAttackValue(CharacterBaseController currentCharacter, CharacterBaseController targetCharacter)
    {
        if (currentCharacter.CharacterModel.GetClass == CharacterClass.Support)
        {
            int tookDamage = targetCharacter.GetMaxHp - targetCharacter.GetHp;
            return currentCharacter.GetAttack > tookDamage ? tookDamage : currentCharacter.GetAttack;
        }

        if (targetCharacter.GetDef > currentCharacter.GetAttack)
            return 0;
        return (currentCharacter.GetAttack - targetCharacter.GetDef) * -1;
    }

    public void SelectedCharacter()
    {
        _selectedCharacter = true;
    }

    public void SelectTarget(CharacterBaseController targetCharacter)
    {
        SetHightlightCharacter(_targetCharacter, OutlineType.Simple);
        _targetCharacter = targetCharacter;
        SetHightlightCharacter(targetCharacter, OutlineType.Select);
    }
}
