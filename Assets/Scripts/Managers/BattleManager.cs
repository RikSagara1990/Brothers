using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad1;
    [SerializeField] private List<BattleCharacterAnimation> _characterAnimControllersSquad2;
    [SerializeField] BattleManager _battleManager;
    [SerializeField] Camera _battleCamera;
    private ManualAttackTask _manualAttackTask;
    private LinePanel _linePanel;
    private BattleUiManager _battleUiManager;
    private List<CharacterBaseController> charactersLine = new List<CharacterBaseController>();
    private int _currentTurnIndex = 0;
    private CharacterBaseController _targetCharacter;
    private CameraManager _cameraManager;
    private LoadSceneManager _loadSceneManager;
    private InputManager _inputManager;

    [Inject]
    public void Construct(
        LinePanel linePanel,
        BattleUiManager battleUiManager,
         CameraManager cameraManager,
         LoadSceneManager loadSceneManager, 
         InputManager inputManager)
    {
        _battleUiManager = battleUiManager;
        _linePanel = linePanel;
        _cameraManager = cameraManager;
        _loadSceneManager = loadSceneManager;
        _inputManager = inputManager;
    }

    public void InitializeBattle(ManualAttackTask manualAttackTask)
    {
        _manualAttackTask = manualAttackTask;
        SquadController squad1 = Random.Range(0, 1) == 0 ? manualAttackTask.playerSquad : manualAttackTask.enemySquad;
        SetCharacterAnimControllers(squad1, _characterAnimControllersSquad1);
        SetCharacterAnimControllers(squad1 == manualAttackTask.playerSquad ? manualAttackTask.enemySquad : manualAttackTask.playerSquad, _characterAnimControllersSquad2);
        SetLine();
        _loadSceneManager.OnLoadingComplete += (sceneName) => StartBattle();
    }

    private void SetCharacterAnimControllers(SquadController squad, List<BattleCharacterAnimation> animControllers)
    {
        for (int i = 0; i < animControllers.Count; i++)
        {
            if (squad.SlotsCharacters.ContainsKey(i))
            {
                animControllers[i].Initialize(squad.SlotsCharacters[i].CharacterModel, squad.SlotsCharacters[i]);
                squad.SlotsCharacters[i].CharacterAnimController = animControllers[i];
                _battleUiManager.InitializeCharacterBattlePanels(squad.SlotsCharacters[i]);
            }
            else
            {
                animControllers[i].Disable();
            }
        }
    }

    private void StartBattle()
    {
        _manualAttackTask.battleData = new();
        _cameraManager.Camera.enabled = false;
        _battleCamera.enabled = true;
        StartNextTurn().Forget();
        _inputManager.SetState(GameState.Battle);
    }

    private void SetLine()
    {
        charactersLine.Clear();

        List<int> indexCharacter = new List<int>() { 1, 2, 3, 4, 5, 6 };
        while (indexCharacter.Count > 0)
        {
            int randomIndex = UnityEngine.Random.Range(0, indexCharacter.Count);
            int characterIndex = indexCharacter[randomIndex];
            indexCharacter.RemoveAt(randomIndex);

            if (_manualAttackTask._attack)
            {
                if (_manualAttackTask.playerSquad.SlotsCharacters.ContainsKey(characterIndex))
                    charactersLine.Add(_manualAttackTask.playerSquad.SlotsCharacters[characterIndex]);
                if (_manualAttackTask.enemySquad.SlotsCharacters.ContainsKey(characterIndex))
                    charactersLine.Add(_manualAttackTask.enemySquad.SlotsCharacters[characterIndex]);
            }
            else
            {
                if (_manualAttackTask.enemySquad.SlotsCharacters.ContainsKey(characterIndex))
                    charactersLine.Add(_manualAttackTask.enemySquad.SlotsCharacters[characterIndex]);
                if (_manualAttackTask.playerSquad.SlotsCharacters.ContainsKey(characterIndex))
                    charactersLine.Add(_manualAttackTask.playerSquad.SlotsCharacters[characterIndex]);
            }
        }

        _linePanel.SetLine(charactersLine);
    }

    private async UniTask StartNextTurn()
    {
        _linePanel.SetSelected(charactersLine[_currentTurnIndex], false);
        _currentTurnIndex++;

        if (_currentTurnIndex > charactersLine.Count - 1)
            _currentTurnIndex = 0;

        CharacterBaseController currentCharacter = charactersLine[_currentTurnIndex];
        List<CharacterBaseController> targetCharacters = GetPossibleTargetSlotsByClass(currentCharacter);
        _linePanel.SetHighlight(targetCharacters);

        _linePanel.SetSelected(currentCharacter, true);
        _targetCharacter = null;

        if (!currentCharacter.IsPlayerCharacter)
            _targetCharacter = targetCharacters[Random.Range(0, targetCharacters.Count)];
        else
        {
            List<CharacterBaseController> hightLightCharacters = new() { currentCharacter };
            hightLightCharacters.AddRange(targetCharacters);
            _battleUiManager.SetActiveHightLightCharacters(targetCharacters, true);
            _battleUiManager.SetActiveButtonCharacters(targetCharacters, true);
        }

        await UniTask.WaitUntil(() => _targetCharacter != null);

        if (currentCharacter.IsPlayerCharacter)
        {
            _battleUiManager.SetActiveHightLightCharacters(targetCharacters, false);
            _battleUiManager.SetActiveButtonCharacters(targetCharacters, false);
            _battleUiManager.UnselectedCharacter();
        }

        int valueDamage = GetAttackValue(currentCharacter);
        BattleStep battleStep = new()
        {
            SquadTurn = currentCharacter.SquadController,
            SquadTarget = _targetCharacter.SquadController,
            TurnSlotIndex = currentCharacter.SquadSlot,
            TargetSlotIndex = _targetCharacter.SquadSlot,
            Value = valueDamage
        };
        _manualAttackTask.battleData.battleSteps.Add(battleStep);

        string animationName = currentCharacter.CharacterModel.GetAttackType().ToString();
        animationName += ActionType.Attack.ToString();
        float _animationDuration = currentCharacter.CharacterAnimController.GetCachedAnimationDuration(animationName);
        currentCharacter.CharacterAnimController.SetAction(ActionType.Attack);
        await UniTask.WaitForSeconds(_animationDuration);

        _targetCharacter.ChangeHealth(valueDamage);
        if (currentCharacter.CharacterModel.GetClass != CharacterClass.Support)
        {
            animationName = ActionType.Hit.ToString();
            _animationDuration = _targetCharacter.CharacterAnimController.GetCachedAnimationDuration(animationName);
            _targetCharacter.CharacterAnimController.SetAction(ActionType.Hit);
            await UniTask.WaitForSeconds(_animationDuration);
        }

        if (_targetCharacter.GetHp <= 0)
        {
            _linePanel.Remove(_targetCharacter);
            if (_targetCharacter.SquadController.Health <= 0)
            {
                _battleUiManager.ShowEndBattlePanel(_manualAttackTask);
                return;
            }
        }
        StartNextTurn().Forget();
    }

    public List<CharacterBaseController> GetPossibleTargetSlotsByClass(CharacterBaseController currentCharacter)
    {
        List<CharacterBaseController> targetCharacters = new();
        CharacterClass characterClass = currentCharacter.CharacterModel.GetClass;
        SquadController targetSquad = currentCharacter.IsPlayerCharacter && characterClass != CharacterClass.Support ? _manualAttackTask.enemySquad : _manualAttackTask.playerSquad;
        if (characterClass == CharacterClass.None || characterClass == CharacterClass.Tank)
        {
            for (int i = 0; i < 3; i++)
            {
                if (targetSquad.SlotsCharacters.ContainsKey(i))
                {
                    targetCharacters.Add(targetSquad.SlotsCharacters[i]);
                }
                else
                {
                    if (targetSquad.SlotsCharacters.ContainsKey(i + 3))
                        targetCharacters.Add(targetSquad.SlotsCharacters[i + 3]);
                }
            }
        }
        else if (characterClass == CharacterClass.Ranged)
        {
            for (int i = 0; i < 6; i++)
            {
                if (targetSquad.SlotsCharacters.ContainsKey(i))
                    targetCharacters.Add(targetSquad.SlotsCharacters[i]);
            }
        }
        else if (characterClass == CharacterClass.Support)
        {
            for (int i = 0; i < 6; i++)
            {
                if (targetSquad.SlotsCharacters.ContainsKey(i))
                {
                    CharacterBaseController targetCharacter = targetSquad.SlotsCharacters[i];
                    if (targetCharacter.GetHp != targetCharacter.GetMaxHp)
                        targetCharacters.Add(targetCharacter);
                }
            }
        }
        return targetCharacters;
    }

    private int GetAttackValue(CharacterBaseController currentCharacter)
    {
        if (currentCharacter.CharacterModel.GetClass != CharacterClass.Support)
        {
            int tookDamage = _targetCharacter.GetMaxHp - _targetCharacter.GetHp;
            return currentCharacter.GetAttack > tookDamage ? tookDamage : currentCharacter.GetAttack;
        }

        return (currentCharacter.GetAttack - _targetCharacter.GetDef) * -1;
    }

    public void SetTargetCharacter(CharacterBaseController targetCharacter)
    {
        _targetCharacter = targetCharacter;
    }
}
