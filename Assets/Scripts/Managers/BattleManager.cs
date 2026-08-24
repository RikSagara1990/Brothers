using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad1;
    [SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad2;
    [SerializeField] Camera _battleCamera;
    [SerializeField] Material _backgroundMaterial;

    public SquadController LeftSideSquad;
    private ManualAttackTask _manualAttackTask;
    private BattleUiManager _battleUiManager;
    private List<CharacterBaseController> _charactersLine = new List<CharacterBaseController>();
    private Dictionary<Vector2Int, CharacterBattleSlot> _leftSlotsDictionary = new();
    private Dictionary<Vector2Int, CharacterBattleSlot> _rightSlotsDictionary = new();
    private int _currentTurnIndex = 0;
    private CharacterBaseController _targetCharacter;
    private CameraManager _cameraManager;
    private LoadSceneManager _loadSceneManager;
    private InputManager _inputManager;
    private bool _skipTurn;
    private Action<string> _startBattleHandler;

    public class CharacterBattleSlot
    {
        public BattleSlot BattleSlot;
        public CharacterBaseController CharacterController;
        public BattleCharacterAnimation CharacterAnimation;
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
        SetCharacterAnimControllers(LeftSideSquad, _leftSlotsDictionary);
        SetCharacterAnimControllers(LeftSideSquad == manualAttackTask.playerSquad ? manualAttackTask.enemySquad : manualAttackTask.playerSquad, _rightSlotsDictionary);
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
        for (int i = 0; i < _characterAnimControllersSquad1.Count; i++)
        {
            BattleCharacterAnimation characterAnimation = _characterAnimControllersSquad1[i];
            BattleSlot battleSlot = battleGridModel.SlotLeft[i];
            SetBattleSlot(battleSlot, characterAnimation, _leftSlotsDictionary);
        }
        for (int i = 0; i < _characterAnimControllersSquad2.Count; i++)
        {
            BattleCharacterAnimation characterAnimation = _characterAnimControllersSquad2[i];
            BattleSlot battleSlot = battleGridModel.SlotRight[i];
            SetBattleSlot(battleSlot, characterAnimation, _rightSlotsDictionary);
        }
    }

    private void SetBattleSlot(BattleSlot battleSlot, BattleCharacterAnimation characterAnimation, Dictionary<Vector2Int, CharacterBattleSlot> slotDictionaty)
    {
        CharacterBattleSlot characterBattleSlot = new()
        {
            BattleSlot = battleSlot,
            CharacterAnimation = characterAnimation
        };
        slotDictionaty.Add(battleSlot.GridPosition, characterBattleSlot);
        characterAnimation.transform.position = battleSlot.Position;
    }

    private void SetCharacterAnimControllers(SquadController squad, Dictionary<Vector2Int, CharacterBattleSlot> slotDictionaty)
    {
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
            BattleCharacterAnimation battleCharacterAnimation = slots[i].CharacterAnimation ;
            if (squad.SlotsCharacters.ContainsKey(i))
            {
                CharacterBaseController characterBaseController = squad.SlotsCharacters[i];
                battleCharacterAnimation.Initialize(characterBaseController.CharacterModel, characterBaseController);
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
        CharacterBaseController characterBaseController = _charactersLine[_currentTurnIndex];
        _charactersLine.Remove(characterBaseController);
        _charactersLine.Add(characterBaseController);
        _battleUiManager.LinePanel.UpdatePositions(_charactersLine);
        _skipTurn = true;
    }

    private async UniTask StartNextTurn()
    {
        if (_manualAttackTask.battleData.battleSteps.Count == 0)
            await UniTask.WaitForSeconds(1);

        if (_currentTurnIndex > _charactersLine.Count - 1)
            _currentTurnIndex = 0;

        CharacterBaseController currentCharacter = _charactersLine[_currentTurnIndex];
        List<CharacterBaseController> targetCharacters = GetPossibleTargetSlotsByClass(currentCharacter);
        _battleUiManager.LinePanel.SetHighlight(targetCharacters);
        _battleUiManager.ShowCharacterPanel(currentCharacter);
        _battleUiManager.LinePanel.SetSelected(currentCharacter, true);

        _targetCharacter = null;

        if (currentCharacter.IsPlayerCharacter)
        {
            _battleUiManager.SetCurrentCharacterHint(currentCharacter);
            _battleUiManager.SetActiveHightLightCharacters(targetCharacters, true);
            _battleUiManager.SetActiveButtonCharacters(targetCharacters, true);
            _battleUiManager.SelectTargetCharacter(targetCharacters[UnityEngine.Random.Range(0, targetCharacters.Count)]);

            await UniTask.WaitUntil(() => _targetCharacter != null || _skipTurn);

            _battleUiManager.DisableCurrentCharacterHint();
            _battleUiManager.SetActiveHightLightCharacters(targetCharacters, false);
            _battleUiManager.SetActiveButtonCharacters(targetCharacters, false);
            _battleUiManager.DisableTargetCharacterButton();

            if (_skipTurn)
            {
                _skipTurn = false;
                await UniTask.WaitForSeconds(1);
                StartNextTurn().Forget();
                return;
            }
        }
        else
        {
            _targetCharacter = targetCharacters[UnityEngine.Random.Range(0, targetCharacters.Count)];
        }
        _battleUiManager.ShowCharacterPanel(_targetCharacter);

        int valueDamage = GetAttackValue(currentCharacter);
        BattleStep battleStep = new()
        {
            SquadTurnIndex = currentCharacter.SquadController.IsPlayerSquad && _manualAttackTask.IsAttack ? 0 : 1,
            CharacterTurnUid = currentCharacter.UID,
        };
        BattleAction battleAction = new()
        {
            SquadTargetIndex = _targetCharacter.SquadController.IsPlayerSquad && _manualAttackTask.IsAttack ? 0 : 1,
            CharacterTargetUid = _targetCharacter.UID,
            Value = valueDamage
        };
        battleStep.Actions.Add(battleAction);
        _manualAttackTask.battleData.battleSteps.Add(battleStep);
        FileLogger.Log($"Step {_manualAttackTask.battleData.battleSteps.Count}:");
        FileLogger.Log($"{currentCharacter.SquadController.transform.name} attacked {_targetCharacter.SquadController.transform.name}");
        FileLogger.Log($"{currentCharacter.UID} attacked {_targetCharacter.UID} with damage {valueDamage}");

        string animationName = currentCharacter.CharacterModel.GetAttackType().ToString();
        animationName += ActionType.Attack.ToString();
        float _animationDuration = currentCharacter.CharacterAnimController.GetCachedAnimationDuration(animationName);
        currentCharacter.CharacterAnimController.SetAction(ActionType.Attack);
        await UniTask.WaitForSeconds(_animationDuration);

        _targetCharacter.ChangeHealth(valueDamage);
        if (currentCharacter.CharacterModel.GetClass != CharacterClass.Support)
        {
            if (_targetCharacter.GetHp > 0)
            {
                _animationDuration = _targetCharacter.CharacterAnimController.GetCachedAnimationDuration(ActionType.Hit.ToString());
            }
            else
            {
                _animationDuration = _targetCharacter.CharacterAnimController.GetCachedAnimationDuration(ActionType.Dead.ToString());
            }

            await UniTask.WaitForSeconds(_animationDuration);
        }

        if (_targetCharacter.GetHp <= 0)
        {
            _battleUiManager.LinePanel.Remove(_targetCharacter);
            if (_charactersLine.IndexOf(_targetCharacter) < _currentTurnIndex)
                _currentTurnIndex--;
            _charactersLine.Remove(_targetCharacter);

            if (_targetCharacter.SquadController.Health <= 0)
            {
                _battleUiManager.ShowEndBattlePanel(_manualAttackTask);
                return;
            }
        }

        await UniTask.WaitForSeconds(1);
        _currentTurnIndex++;

        StartNextTurn().Forget();
    }

    public void Leave()
    {
        CharacterBaseController currentCharacter = _charactersLine[_currentTurnIndex];
        BattleStep battleStep = new()
        {
            SquadTurnIndex = currentCharacter.SquadController.IsPlayerSquad && _manualAttackTask.IsAttack ? 0 : 1,
            CharacterTurnUid = "leave"
        };
        _manualAttackTask.battleData.battleSteps.Add(battleStep);
        _battleUiManager.ShowEndBattlePanel(_manualAttackTask);
    }

    public List<CharacterBaseController> GetPossibleTargetSlotsByClass(CharacterBaseController currentCharacter)
    {
        List<CharacterBaseController> targetCharacters = new();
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
                    if (CanTakeCharacterBySlot(targetSquad, i))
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

    private int GetAttackValue(CharacterBaseController currentCharacter)
    {
        if (currentCharacter.CharacterModel.GetClass == CharacterClass.Support)
        {
            int tookDamage = _targetCharacter.GetMaxHp - _targetCharacter.GetHp;
            return currentCharacter.GetAttack > tookDamage ? tookDamage : currentCharacter.GetAttack;
        }

        if (_targetCharacter.GetDef > currentCharacter.GetAttack)
            return 0;
        return (currentCharacter.GetAttack - _targetCharacter.GetDef) * -1;
    }

    public void SetTargetCharacter(CharacterBaseController targetCharacter)
    {
        _targetCharacter = targetCharacter;
    }
}
