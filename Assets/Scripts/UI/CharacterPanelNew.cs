using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterPanelNew : MonoBehaviour
{
    [Serializable]
    public class CharacterButton : MonoBehaviour
    {
        public Image Icon;
        public Image SelectedImage;
        public GameObject Bookmark;
        public Image BookmarkIcon;
        public Button Button;
        public LocalizeText Label;
        public RectTransform RectTransform;

        public void Initialize(UIManager uiManager, CharacterBaseController character, UnityEngine.Events.UnityAction clickAction)
        {
            if (character == null)
            {
                Hide();
                return;
            }
            else
            {
                Show();
            }

            Icon.sprite = character.CharacterModel.GetIcon;
            SelectedImage.ChangeImageAlpha(0);

            if (character.TypeBySquadTurn == TypeBySquadTurn.Hero && character is HeroController heroController)
            {
                Label.SetUid($"#{character.CharacterModel.GetUidName} {heroController.Level} #ShortLevel");
                if (heroController.squadController == null)
                {
                    Bookmark.SetActive(false);
                }
                else
                {
                    Bookmark.SetActive(true);
                    BookmarkIcon.sprite = uiManager.GetActionSprite(ActionType.Attack);
                }
            }
            else
            {
                Label.SetUid(character.CharacterModel.GetUidName);
                if (character.TypeBySquadTurn == TypeBySquadTurn.Worker && character is WorkerController workerController)
                {
                    if (workerController.CurrentBuilding != null)
                    {
                        Bookmark.SetActive(true);
                    }
                    else
                    {
                        Bookmark.SetActive(false);
                        BookmarkIcon.sprite = uiManager.GetProfessionSprite(workerController.CurrentBuilding.model.GetWorkerProfession);
                    }
                }
                else
                {
                    Bookmark.SetActive(false);
                }
            }


            this.Button.SetOnClick(() =>
            {
                clickAction();
            });
        }

        public void Hide()
        {
            foreach (GameObject child in transform)
                child.SetActive(false);
            Button.interactable = false;
        }

        public void Show()
        {
            foreach (GameObject child in transform)
                child.SetActive(true);
            Button.interactable = true;
        }
    }

    public event Action<CharacterBaseController> SelectedCharacterEvent;
    [SerializeField] private List<CharacterButton> _characterButtons;
    [SerializeField] private CharacterButton _firstFackeCharacterButtons;
    [SerializeField] private CharacterButton _lostFackeCharacterButtons;
    [SerializeField] private ScrollRect _characterScrollRect;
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

    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private TaskManager _taskManager;
    private SettlementController _settlementController;
    private CharacterButton _selectedButton;


    [Inject]
    public void Construct(UIManager uiManager, PlayerData playerData, GameSettings gameSettings, TaskManager taskManager, SettlementController settlementController)
    {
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

        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, workersControllers.Count + 4);
        for (int i = 0; i < workersControllers.Count; i++)
        {
            CharacterButton characterButton = characterButtons[i];
            //for invisible 4 buttons - need scroll every botton for middle
            WorkerController workerController = i < 1 || i > workersControllers.Count + 2 ? null : workersControllers[i];
            characterButtons[i].Initialize(_uiManager, workerController, () =>
            {

            });
        }

        _characterScrollRect.onValueChanged.AddListener(GetMiddleCharacterButton);
    }

    private void GetMiddleCharacterButton(Vector2 scrollPosition)
    {
        Vector2 viewportCenterLocal = transform.InverseTransformPoint(_characterScrollRect.viewport.position);
        viewportCenterLocal = _characterScrollRect.content.InverseTransformPoint(_characterScrollRect.viewport.position);
        CharacterButton middleButton = null;
        float closestDistance = float.MaxValue;

        foreach (CharacterButton button in _characterButtons)
        {
            if ( button.transform.position.x < _firstFackeCharacterButtons.transform.position.x ||
            button.transform.position.x > _lostFackeCharacterButtons.transform.position.x )
            {
                button.Hide();
                continue;
            }
            Vector2 itemLocalPosition = _characterScrollRect.content.InverseTransformPoint(button.transform.position);

            float distance = Mathf.Abs(viewportCenterLocal.x - itemLocalPosition.x);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                this._selectedButton = button;
            }
            button.SelectedImage.ChangeImageAlpha(0);
            button.RectTransform.localScale = Vector3.one - _characterButtonScale;
        }

        if (middleButton != _selectedButton)
        {
            _selectedButton.SelectedImage.ChangeImageAlpha(0);
            _selectedButton = middleButton;
        }

        float width = middleButton.RectTransform.sizeDelta.x;
        middleButton.SelectedImage.ChangeImageAlpha(closestDistance / width * -1);
        int indexClosesButton = _characterButtons.IndexOf(_selectedButton);
        middleButton.RectTransform.localScale = Vector3.Lerp(Vector3.one - _characterButtonScale, Vector3.one + _characterButtonScale, )

    }
}
