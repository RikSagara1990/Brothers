using System;
using System.Collections.Generic;
using DG.Tweening;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharactersPanel : MonoBehaviour
{
    public event Action<CharacterBaseController> SelectedCharacterEvent;
    [SerializeField] private List<CharacterPanelNew> _characterButtons;
    [SerializeField] private CharacterPanelNew _firstFackeCharacterButtons;
    [SerializeField] private CharacterPanelNew _lostFackeCharacterButtons;
    [SerializeField] private ScrollRect _characterScrollRect;
    [SerializeField] private LayoutGroup _characterButtonsLayoutGroup;
    [SerializeField] private ContentSizeFitter _сontentSizeFitter;
    [SerializeField] private RectTransform _viewPort;
    [SerializeField] private Vector3 _characterButtonScale = new Vector3(0.2f, 0.2f, 0.2f);
    [Header("Description")]
    [SerializeField] private LocalizeText _currentAction;
    [SerializeField] private List<IconCountSlider> _professions;
    [SerializeField] private List<ImageWithText> _battleStats;
    [SerializeField] private Button _chooseButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _changeCharacterTypeButton;
    [SerializeField] private Button _arrowLeftButton;
    [SerializeField] private Button _arrowRightButton;

    private DiContainer _container;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private TaskManager _taskManager;
    private SettlementController _settlementController;
    private CharacterPanelNew _selectedButton;


    [Inject]
    public void Construct(DiContainer container, UIManager uiManager, PlayerData playerData, GameSettings gameSettings, TaskManager taskManager, SettlementController settlementController)
    {
        _container = container;
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
        _taskManager = taskManager;
        _settlementController = settlementController;
    }

    public void Show(List<WorkerController> workersControllers, Profession showProfession = Profession.None)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);

        List<CharacterPanelNew> characterButtons = Extensions.AdjustObjectCount(_characterButtons, workersControllers.Count + 4, _container);
        for (int i = 0; i < characterButtons.Count; i++)
        {
            CharacterPanelNew characterButton = characterButtons[i];
            if (i == 0 || i == characterButtons.Count - 1)
            {
                characterButton.RectTransform.localScale = new Vector3(0.95f, 0.9f, 0.9f);
                characterButton.Initialize(null, null);
                continue;
            }
            if (i == 1 || i == characterButtons.Count - 2)
            {
                characterButton.RectTransform.localScale = new Vector3(0.95f, 0.9f, 0.9f);
                characterButton.Initialize(null, null);
                continue;
            }

            WorkerController workerController = workersControllers[i - 2];
            characterButton.Initialize(workerController, null);
        }
        _characterButtonsLayoutGroup.CalculateLayoutInputHorizontal();
        _characterButtonsLayoutGroup.SetLayoutHorizontal();
        _сontentSizeFitter.SetLayoutHorizontal();
        _characterButtonsLayoutGroup.CalculateLayoutInputHorizontal();
        _characterButtonsLayoutGroup.SetLayoutHorizontal();


        _characterScrollRect.onValueChanged.AddListener(GetMiddleCharacterButton);
        GetMiddleCharacterButton();

        if (workersControllers.Count < 2)
        {
            _arrowLeftButton.gameObject.SetActive(false);
            _arrowRightButton.gameObject.SetActive(false);
        }
        else
        {
            _arrowLeftButton.gameObject.SetActive(true);
            _arrowLeftButton.SetOnClick(() => ChooseOtherButton(true));
            _arrowRightButton.gameObject.SetActive(true);
            _arrowRightButton.SetOnClick(() => ChooseOtherButton(false));
        }

        _closeButton.SetOnClick(() => Close());
    }

    private void GetMiddleCharacterButton(Vector2 scrollPosition = default)
    {
        float fullDistance = _characterScrollRect.viewport.position.x - _firstFackeCharacterButtons.transform.position.x;
        CharacterPanelNew middleButton = null;
        float closestDistance = float.MaxValue;
        Debug.LogError($"fullDistance {fullDistance}");

        foreach (CharacterPanelNew button in _characterButtons)
        {
            if (button.CharacterBaseController == null)
                continue;

            if (button.transform.position.x < _firstFackeCharacterButtons.transform.position.x ||
            button.transform.position.x > _lostFackeCharacterButtons.transform.position.x)
            {
                if (button.IsActive)
                    button.Hide();

                Debug.LogError($"Position hide {button.transform.position}", button);
                continue;
            }
            else
            {
                if (!button.IsActive)
                    button.Show();
            }

            float distance = Mathf.Abs(_characterScrollRect.viewport.position.x - button.transform.position.x);
            Debug.LogError($"Distance {distance}", button);
            Debug.LogError($"Distance between middle {distance / fullDistance}", button);
            button.RectTransform.localScale = Vector3.Lerp(Vector3.one + _characterButtonScale, Vector3.one - _characterButtonScale, distance / fullDistance);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                middleButton = button;
            }
            button.SelectedImage.ChangeImageAlpha(0);
        }

        if (middleButton == null)
            return;

        if (middleButton != _selectedButton)
        {
            if (_selectedButton != null)
                _selectedButton.SelectedImage.ChangeImageAlpha(0);
            _selectedButton = middleButton;
            UpdateDiscription();

            UpdateFakeCharacterButtons();
        }
        float width = middleButton.RectTransform.sizeDelta.x / 2;
        middleButton.SelectedImage.ChangeImageAlpha(Mathf.Lerp(1, 0, closestDistance / width));
    }

    private void UpdateFakeCharacterButtons()
    {
        int indexMiddleButton = _characterButtons.IndexOf(_selectedButton);
        if (indexMiddleButton - 2 >= 0)
            _firstFackeCharacterButtons.Initialize(_characterButtons[indexMiddleButton - 2].CharacterBaseController, null);
        else
            _firstFackeCharacterButtons.Initialize(null, null);

        if (indexMiddleButton + 2 > _characterButtons.Count)
            _lostFackeCharacterButtons.Initialize(_characterButtons[indexMiddleButton + 2].CharacterBaseController, null);
        else
            _lostFackeCharacterButtons.Initialize(null, null);
    }

    private void ChooseOtherButton(bool prev)
    {
        int index = _characterButtons.IndexOf(_selectedButton);
        int nextIndex = prev ? index - 1 : index + 1;
        if (nextIndex < 0 || nextIndex >= _characterButtons.Count)
            return;

        CharacterPanelNew nextButton = _characterButtons[nextIndex];
        if (nextButton.CharacterBaseController == null)
            return;

        ChooseCharacterButton(nextButton);
    }

    private void ChooseCharacterButton(CharacterPanelNew characterButton)
    {
        Vector3 targetPos = _characterScrollRect.content.transform.position + (characterButton.RectTransform.position - _characterScrollRect.content.transform.position);
        _characterScrollRect.content.transform.DOMove(targetPos, 0.2f).SetEase(Ease.OutCubic);
    }

    private void UpdateDiscription()
    {
        CharacterBaseController character = _selectedButton.CharacterBaseController;
        if (character == null)
            return;

        if (character is WorkerController workerController && !workerController.IsFree)
        {
            _currentAction.SetUid(workerController.GetCurrentTaskUid());
            SetProfessions(workerController);
            _battleStats[0].Text.transform.parent.parent.gameObject.SetActive(false);
        }
        else
        {
            _currentAction.SetUid("");
            _professions[0].transform.parent.gameObject.SetActive(false);
            if (character is HeroController heroController)
                ShowBattleStats(heroController);
        }
    }

    private void SetProfessions(WorkerController workerController = null, Profession showProfession = Profession.None)
    {
        int indexSetedSlidder = 0;
        _professions[0].transform.parent.gameObject.SetActive(true);
        foreach (Profession profession in Enum.GetValues(typeof(Profession)))
        {
            if (profession == Profession.None)
                continue;

            string professionLevelStr;
            if (profession == showProfession)
                professionLevelStr = $"<color=\"green\">{workerController.GetProfessionLevel(profession)}</color>";
            else
                professionLevelStr = workerController.GetProfessionLevel(profession).ToString();

            float progress = workerController.GetProfessionProgress(profession);
            Sprite icon = _uiManager.GetProfessionSprite(profession);
            _professions[indexSetedSlidder].Initialize(icon, professionLevelStr, progress);
            indexSetedSlidder++;
        }
    }

    private void ShowBattleStats(HeroController heroController)
    {
        _battleStats[0].Text.transform.parent.parent.gameObject.SetActive(true);
        foreach (ImageWithText item in _battleStats)
        {
            switch (item.Text.transform.parent.name)
            {
                case "Atk":
                    item.Text.text = heroController.GetAttack.ToString();
                    break;
                case "Def":
                    item.Text.text = heroController.GetDef.ToString();
                    break;
                case "Hp":
                    item.Text.text = heroController.GetHp.ToString();
                    break;
                case "Weight":
                    item.Text.text = heroController.GetWeight.ToString();
                    break;
                case "SquadCount":
                    item.Text.text = heroController.SquadCount.ToString();
                    break;
            }
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
