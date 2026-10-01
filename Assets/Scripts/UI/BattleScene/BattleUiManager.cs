using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using TMPro;

public class BattleUiManager : MonoBehaviour
{
    public LinePanel LinePanel;

    [SerializeField] private GameObject _playerButtons;
    [SerializeField] private GameObject _currentChatacterHint;
    [SerializeField] private Button _actionButton, _skipButton, _leaveButton;
    [SerializeField] private YoyoAnimation _targetCharacterHint;
    [SerializeField] private List<CharacterBattlePanel> _characterBattlePanels;
    [Header("Left character panel")]
    [SerializeField] private GameObject _leftCharPanelGm;
    [SerializeField] private Image _leftCharPanelImage;
    [SerializeField] private TextMeshProUGUI _leftCharPanelLv;
    [SerializeField] private Image _leftCharPanelHp;
    [SerializeField][Range(0f, 1f)] public float _leftCharPanelHpStartValue = 0f;
    [SerializeField][Range(0f, 1f)] public float _leftCharPanelHpEndValue = 1f;
    [SerializeField] private Image _leftCharPanelMana;
    [SerializeField][Range(0f, 1f)] public float _leftCharPanelManaStartValue = 0f;
    [SerializeField][Range(0f, 1f)] public float _leftCharPanelManaEndValue = 1f;
    CharacterBaseController _leftCharPanelCharacter;
    [Header("Right character panel")]
    [SerializeField] private GameObject _rightCharPanelGm;
    [SerializeField] private Image _rightCharPanelImage;
    [SerializeField] private TextMeshProUGUI _rightCharPanelLv;
    [SerializeField] private Image _rightCharPanelHp;
    [SerializeField][Range(0f, 1f)] public float _rightCharPanelHpStartValue = 0f;
    [SerializeField][Range(0f, 1f)] public float _rightCharPanelHpEndValue = 1f;
    [SerializeField] private Image _rightCharPanelMana;
    [SerializeField][Range(0f, 1f)] public float _rightCharPanelManaStartValue = 0f;
    [SerializeField][Range(0f, 1f)] public float _rightCharPanelManaEndValue = 1f;
    CharacterBaseController _rightCharPanelCharacter;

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

        _actionButton.SetOnClick(() => _battleManager.SelectedCharacter());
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
    public void SetActiveHightLightCharactersInPanel(HashSet<CharacterBaseController> characterBaseControllers, bool active)
    {
        foreach (CharacterBaseController characterBaseController in characterBaseControllers)
        {
            if (_characterBattlePanelByCharacter.ContainsKey(characterBaseController))
                _characterBattlePanelByCharacter[characterBaseController].SetActiveHightLight(active);
        }
    }

    public void SetActiveButtonCharacters(HashSet<CharacterBaseController> characterBaseControllers, bool active)
    {
        foreach (CharacterBaseController characterBaseController in characterBaseControllers)
        {
            if (_characterBattlePanelByCharacter.ContainsKey(characterBaseController))
                _characterBattlePanelByCharacter[characterBaseController].SetButtonActive(active);
        }
    }

    public void ShowEndBattlePanel(ManualAttackTask manualAttackTask)
    {
        LinePanel.UnsubscribePanels();
        HideCharacterPanels();
        _battleManager.FinishBattle();
    }

    public void SelectTargetCharacter(CharacterBaseController characterBaseController)
    {
        ShowCharacterPanel(characterBaseController);
        LinePanel.SetTarget(characterBaseController); 
        _selectedCharacter = characterBaseController;
        _battleManager.SelectTarget(characterBaseController);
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

    public void ShowCharacterPanel(CharacterBaseController characterBaseController)
    {
        bool rightPanel = _battleManager.LeftSideSquad != characterBaseController.SquadController;
        if (rightPanel)
        {
            _rightCharPanelGm.SetActive(true);
            _rightCharPanelImage.sprite = characterBaseController.CharacterModel.GetIcon;
            _rightCharPanelLv.text = characterBaseController.Level.ToString();
            _rightCharPanelMana.fillAmount = 0;
            if (_rightCharPanelCharacter != null)
                _rightCharPanelCharacter.ChangeHealthEvent -= (health) => UpdateHealth(_rightCharPanelHp, _rightCharPanelHpStartValue, _rightCharPanelHpEndValue, _rightCharPanelCharacter);
            _rightCharPanelCharacter = characterBaseController;
            _rightCharPanelCharacter.ChangeHealthEvent += (health) => UpdateHealth(_rightCharPanelHp, _rightCharPanelHpStartValue, _rightCharPanelHpEndValue, characterBaseController);
            UpdateHealth(_rightCharPanelHp, _rightCharPanelHpStartValue, _rightCharPanelHpEndValue, characterBaseController);
        }
        else
        {
            _leftCharPanelGm.SetActive(true);
            _leftCharPanelImage.sprite = characterBaseController.CharacterModel.GetIcon;
            _leftCharPanelLv.text = characterBaseController.Level.ToString();
            _leftCharPanelMana.fillAmount = 0;
            if (_leftCharPanelCharacter != null)
                _leftCharPanelCharacter.ChangeHealthEvent -= (health) => UpdateHealth(_leftCharPanelHp, _leftCharPanelHpStartValue, _leftCharPanelHpEndValue, _leftCharPanelCharacter);
            _leftCharPanelCharacter = characterBaseController;
            _leftCharPanelCharacter.ChangeHealthEvent += (health) => UpdateHealth(_leftCharPanelHp, _leftCharPanelHpStartValue, _leftCharPanelHpEndValue, characterBaseController);
            UpdateHealth(_leftCharPanelHp, _leftCharPanelHpStartValue, _leftCharPanelHpEndValue, characterBaseController);
        }
    }

    private void HideCharacterPanels()
    {
        if (_rightCharPanelCharacter != null)
        {
            _rightCharPanelCharacter.ChangeHealthEvent -= (health) => UpdateHealth(_rightCharPanelHp, _rightCharPanelHpStartValue, _rightCharPanelHpEndValue, _rightCharPanelCharacter);
            _rightCharPanelCharacter = null;
        }

        if (_leftCharPanelCharacter != null)
        {
            _leftCharPanelCharacter.ChangeHealthEvent -= (health) => UpdateHealth(_leftCharPanelHp, _leftCharPanelHpStartValue, _leftCharPanelHpEndValue, _leftCharPanelCharacter);
            _leftCharPanelCharacter = null;
        }
    }

    private void UpdateHealth(Image hpImage, float minValue, float maxValue, CharacterBaseController characterBaseController)
    {
        float rangeValue = maxValue - minValue;
        float percentValue = (float)characterBaseController.GetHp / characterBaseController.GetMaxHp;
        hpImage.fillAmount = minValue + (rangeValue * percentValue);
    }
}
