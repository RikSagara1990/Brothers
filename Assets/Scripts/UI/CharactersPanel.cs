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
    public event Action CloseEvent;
    [SerializeField] private List<CharacterPanelNew> _characterButtons;
    [SerializeField] private CharacterPanelNew _leftFackeCharacterButtons;
    [SerializeField] private CharacterPanelNew _rightFackeCharacterButtons;
    [SerializeField] private ScrollRect _characterScrollRect;
    [SerializeField] private HorizontalLayoutGroup _characterButtonsLayoutGroup;
    [SerializeField] private ContentSizeFitter _сontentSizeFitter;
    [SerializeField] private RectTransform _viewPort;
    [SerializeField] private Vector3 _characterButtonScale = new Vector3(0.2f, 0.2f, 0.2f);
    [Header("Description")]
    [SerializeField] private LocalizeText _currentAction;
    [SerializeField] private List<IconCountSlider> _professions;
    [SerializeField] private List<ImageWithText> _battleStats;
    [SerializeField] private Button _chooseButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _arrowLeftButton;
    [SerializeField] private Button _arrowRightButton;

    private DiContainer _container;
    private UIManager _uiManager;
    private CharacterPanelNew _selectedButton;
    private BuildingController _building;


    [Inject]
    public void Construct(DiContainer container, UIManager uiManager)
    {
        _container = container;
        _uiManager = uiManager;
    }

    public void Show(List<PlayerCharacterController> characters, PlayerCharacterController selectedCharacter = null, BuildingController building = null)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _building = building;

        List<CharacterPanelNew> characterButtons = Extensions.AdjustObjectCount(_characterButtons, characters.Count + 4, _container);
        for (int i = 0; i < characterButtons.Count; i++)
        {
            CharacterPanelNew characterButton = characterButtons[i];
            if (i == 0 || i == characterButtons.Count - 1)
            {
                characterButton.RectTransform.localScale = Vector3.one;
                characterButton.Initialize(null, null);
                continue;
            }
            if (i == 1 || i == characterButtons.Count - 2)
            {
                characterButton.RectTransform.localScale = Vector3.one;
                characterButton.Initialize(null, null);
                continue;
            }

            PlayerCharacterController workerController = characters[i - 2];
            characterButton.Initialize(workerController, null);
        }
        _characterButtonsLayoutGroup.CalculateLayoutInputHorizontal();
        _characterButtonsLayoutGroup.SetLayoutHorizontal();
        _сontentSizeFitter.SetLayoutHorizontal();
        _characterButtonsLayoutGroup.CalculateLayoutInputHorizontal();
        _characterButtonsLayoutGroup.SetLayoutHorizontal();


        _characterScrollRect.onValueChanged.AddListener(GetMiddleCharacterButton);
        GetMiddleCharacterButton();

        if (characters.Count < 2)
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

        if (selectedCharacter != null)
        {
            CharacterPanelNew selectedButton = characterButtons.Find(button => button.CharacterController == selectedCharacter);
            if (selectedButton != null)
                _selectedButton = selectedButton;
        }
        ChooseCharacterButton(_selectedButton);
        UpdateDiscription();

        _closeButton.SetOnClick(() => Close(true));
        _chooseButton.SetOnClick(() =>
        {
            if (_selectedButton == null || _selectedButton.CharacterController == null)
                return;

            SelectedCharacterEvent?.Invoke(_selectedButton.CharacterController);
            Close(false);
        });
    }

    private void GetMiddleCharacterButton(Vector2 scrollPosition = default)
    {
        float fullDistance = _characterScrollRect.viewport.position.x - _leftFackeCharacterButtons.transform.position.x;
        CharacterPanelNew middleButton = null;
        float closestDistance = float.MaxValue;

        foreach (CharacterPanelNew button in _characterButtons)
        {
            if (button.CharacterController == null)
                continue;

            if (button.transform.position.x < _leftFackeCharacterButtons.transform.position.x ||
            button.transform.position.x > _rightFackeCharacterButtons.transform.position.x)
            {
                if (button.IsActive)
                    button.Hide();

                continue;
            }
            else
            {
                if (!button.IsActive)
                    button.Show();
            }

            float distance = Mathf.Abs(_characterScrollRect.viewport.position.x - button.transform.position.x);
            button.RectTransform.localScale = Vector3.Lerp(Vector3.one + _characterButtonScale, Vector3.one - _characterButtonScale, distance / fullDistance);

            button.Icon.ChangeImageBlack(distance / fullDistance * 0.5f);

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
        }
        UpdateFakeCharacterButtons();

        float width = middleButton.RectTransform.sizeDelta.x / 2;
        middleButton.SelectedImage.ChangeImageAlpha(Mathf.Lerp(1, 0.1f, closestDistance / width));
    }

    private void UpdateFakeCharacterButtons()
    {
        int indexMiddleButton = _characterButtons.IndexOf(_selectedButton);

        if (_selectedButton.transform.position.x > _characterScrollRect.viewport.position.x)
        {
            //left fake button
            SetFakeCharacterButton(true, indexMiddleButton - 3);

            //right fake button
            SetFakeCharacterButton(false, indexMiddleButton + 2);
        }
        else
        {
            //left fake button
            SetFakeCharacterButton(true, indexMiddleButton - 2);

            //right fake button
            SetFakeCharacterButton(false, indexMiddleButton + 3);
        }
    }

    private void SetFakeCharacterButton(bool leftFake, int indexTargetCharacter)
    {
        CharacterPanelNew targetFakeButton = leftFake ? _leftFackeCharacterButtons : _rightFackeCharacterButtons;
        if (indexTargetCharacter < 0 || indexTargetCharacter >= _characterButtons.Count || _characterButtons[indexTargetCharacter].CharacterController == null)
        {
            if (targetFakeButton.IsActive)
                targetFakeButton.Initialize(null, null);
            return;
        }

        PlayerCharacterController targetCharacter = _characterButtons[indexTargetCharacter].CharacterController;
        if (targetFakeButton.CharacterController != targetCharacter)
            targetFakeButton.Initialize(targetCharacter, null);
        if (!targetFakeButton.IsActive)
            targetFakeButton.Show();
    }

    private void ChooseOtherButton(bool prev)
    {
        int index = _characterButtons.IndexOf(_selectedButton);
        int nextIndex = prev ? index - 1 : index + 1;
        if (nextIndex < 0 || nextIndex >= _characterButtons.Count)
            return;

        CharacterPanelNew nextButton = _characterButtons[nextIndex];
        if (nextButton.CharacterController == null)
            return;

        ChooseCharacterButton(nextButton);
    }

    private void ChooseCharacterButton(CharacterPanelNew characterButton)
    {
        Vector3 targetPos = _characterScrollRect.content.transform.position + (_characterScrollRect.viewport.position - characterButton.RectTransform.position);
        _characterScrollRect.content.transform.DOMove(targetPos, 1f).SetEase(Ease.OutCubic);
    }

    private void UpdateDiscription()
    {
        PlayerCharacterController character = _selectedButton.CharacterController;
        if (character == null)
            return;

        _currentAction.SetUid(character.IsFree ? "" : character.GetCurrentTaskUid());
        SetProfessions(character);
        ShowBattleStats(character);
    }

    private void SetProfessions(PlayerCharacterController workerController = null)
    {
        int indexSetedSlidder = 0;
        _professions[0].transform.parent.gameObject.SetActive(true);
        foreach (Profession profession in Enum.GetValues(typeof(Profession)))
        {
            if (profession == Profession.None)
                continue;

            int level = workerController.GetProfessionLevel(profession);
            string professionLevelStr;
            if (_building != null && profession == _building.model.GetWorkerProfession)
            {
                if (_building.GetCurrentWorker == null || _building.GetCurrentWorker.GetProfessionLevel(profession) < level)
                    professionLevelStr = $"<color=\"green\">{level}</color>";
                else
                    professionLevelStr = $"<color=\"red\">{level}</color>";
            }
            else
            {
                professionLevelStr = workerController.GetProfessionLevel(profession).ToString();
            }

            float progress = workerController.GetProfessionProgress(profession);
            Sprite icon = _uiManager.GetProfessionSprite(profession);
            _professions[indexSetedSlidder].Initialize(icon, professionLevelStr, progress);
            indexSetedSlidder++;
        }
    }

    private void ShowBattleStats(PlayerCharacterController character)
    {
        _battleStats[0].Text.transform.parent.parent.gameObject.SetActive(true);
        foreach (ImageWithText item in _battleStats)
        {
            switch (item.Text.transform.parent.name)
            {
                case "Atk":
                    item.Text.text = character.GetAttack.ToString();
                    break;
                case "Def":
                    item.Text.text = character.GetDef.ToString();
                    break;
                case "Hp":
                    item.Text.text = character.GetHp.ToString();
                    break;
                case "Weight":
                    item.Text.text = "0";
                    break;
                case "SquadCount":
                    item.Text.text = "0";
                    break;
            }
        }
    }

    private void Close(bool InvokeCloseEvent)
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
        if (InvokeCloseEvent)
        {
            CloseEvent?.Invoke();
        }
        CloseEvent = null;
        SelectedCharacterEvent = null;
        _building = null;
    }
}
