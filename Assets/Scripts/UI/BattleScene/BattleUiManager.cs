using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class BattleUiManager : MonoBehaviour
{
    public LinePanel LinePanel;

    [SerializeField] private GameObject _playerButtons;
    [SerializeField] private GameObject _currentChatacterHint;
    [SerializeField] private Button _actionButton, _skipButton, _leaveButton;
    [SerializeField] private YoyoAnimation _targetCharacterHint;
    [SerializeField] private List<CharacterBattlePanel> _characterBattlePanels;


    private CharacterBaseController _selectedCharacter;
    private Dictionary<CharacterBaseController, CharacterBattlePanel> _characterBattlePanelByCharacter = new Dictionary<CharacterBaseController, CharacterBattlePanel>();
    private LoadSceneManager _loadSceneManager;
    private BattleManager _battleManager;

    [Inject]
    public void Construct(LoadSceneManager loadSceneManager, BattleManager battleManager)
    {
        _loadSceneManager = loadSceneManager;
        _battleManager = battleManager;
        foreach (CharacterBattlePanel characterBattlePanel in _characterBattlePanels)
            characterBattlePanel.gameObject.SetActive(false);

        _actionButton.SetOnClick(() => _battleManager.SetTargetCharacter(_selectedCharacter));
        _skipButton.SetOnClick(() => _battleManager.SkipTurn());
        _leaveButton.SetOnClick(() => _battleManager.Leave());
        DisableTargetCharacterButton();
    }

    public void InitializeCharacterBattlePanels(CharacterBaseController characterBaseController)
    {
        CharacterBattlePanel characterBattlePanel = _characterBattlePanels[_characterBattlePanelByCharacter.Values.Count];
        characterBattlePanel.Initialize(characterBaseController);
        _characterBattlePanelByCharacter.Add(characterBaseController, characterBattlePanel);
    }
    public void SetActiveHightLightCharacters(List<CharacterBaseController> characterBaseControllers, bool active)
    {
        foreach (CharacterBaseController characterBaseController in characterBaseControllers)
        {
            if (_characterBattlePanelByCharacter.ContainsKey(characterBaseController))
                _characterBattlePanelByCharacter[characterBaseController].SetActiveHightLight(active);
        }
    }

    public void SetActiveButtonCharacters(List<CharacterBaseController> characterBaseControllers, bool active)
    {
        foreach (CharacterBaseController characterBaseController in characterBaseControllers)
        {
            if (_characterBattlePanelByCharacter.ContainsKey(characterBaseController))
                _characterBattlePanelByCharacter[characterBaseController].SetButtonActive(active);
        }
    }

    public void ShowEndBattlePanel(ManualAttackTask manualAttackTask)
    {
        _loadSceneManager.LoadWorldScene().Forget();
    }

    public void SelectTargetCharacter(CharacterBaseController characterBaseController)
    {
        _selectedCharacter = characterBaseController;
        EnableCharacterButton();
        _targetCharacterHint.transform.position = _characterBattlePanelByCharacter[characterBaseController].GetUpPosition();
        _targetCharacterHint.gameObject.SetActive(true);
    }

    private void EnableCharacterButton()
    {
        _playerButtons.SetActive(true);
    }

    public void DisableTargetCharacterButton()
    {
        _selectedCharacter = null;
        _playerButtons.SetActive(false);
        _targetCharacterHint.gameObject.SetActive(false);
    }

    public void SetCurrentCharacterHint(CharacterBaseController characterBaseController)
    {
        _currentChatacterHint.transform.position = _characterBattlePanelByCharacter[characterBaseController].transform.position;
        _currentChatacterHint.gameObject.SetActive(true);
    }

    public void DisableCurrentCharacterHint()
    {
        _currentChatacterHint.gameObject.SetActive(false);
    }


}
