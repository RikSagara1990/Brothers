using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class BattleUiManager : MonoBehaviour
{
    [SerializeField] Button _ActionButton;
    [SerializeField] YoyoAnimation _currentCharacterHint;
    [SerializeField] List<CharacterBattlePanel> _characterBattlePanels;
    [SerializeField] Camera _battleCamera;

    private CharacterBaseController _selectedCharacter;
    private Dictionary<CharacterBaseController, CharacterBattlePanel> _characterBattlePanelByCharacter = new Dictionary<CharacterBaseController, CharacterBattlePanel>();
    private LoadSceneManager _loadSceneManager;
    private BattleManager _battleManager;

    [Inject]
    public void Construct(LoadSceneManager loadSceneManager, BattleManager battleManager)
    {
        _loadSceneManager = loadSceneManager;
        _battleManager = battleManager;
        _ActionButton.SetOnClick(() => _battleManager.SetTargetCharacter(_selectedCharacter));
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

    public void SelectCharacter(CharacterBaseController characterBaseController)
    {
        _selectedCharacter = characterBaseController;
        _ActionButton.gameObject.SetActive(true);
        _currentCharacterHint.transform.position = _characterBattlePanelByCharacter[characterBaseController].GetUpPosition();
        _currentCharacterHint.gameObject.SetActive(true);
    }

    public void UnselectedCharacter()
    {
        _ActionButton.gameObject.SetActive(false);
        _currentCharacterHint.gameObject.SetActive(false);
    }
}
