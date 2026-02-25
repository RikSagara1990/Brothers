using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterPanelNew : MonoBehaviour
{
    [Serializable]
    public class CharacterButton : MonoBehaviour
    {
        public Image Icon;
        public Image Frame;
        public GameObject Bookmark;
        public Image BookmarkIcon;
        public Button Button;
        public LocalizeText Label;
        public RectTransform RectTransform;

        public void Initialize(UIManager uiManager, CharacterBaseController character, UnityEngine.Events.UnityAction clickAction)
        {
            Icon.sprite = character.CharacterModel.GetIcon;
            Frame.ChangeImageAlpha(0);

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
    }

    public event Action<CharacterBaseController> SelectedCharacterEvent;
    [SerializeField] private List<CharacterButton> _characterButtons;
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

        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, workersControllers.Count);
        for (int i = 0; i < workersControllers.Count; i++)
        {
            WorkerController workerController = workersControllers[i];
            CharacterButton characterButton = characterButtons[i];

            string taskStr = workerController.IsFree ? "" : $"<color=\"red\"> #{workerController.GetCurrentTaskUid()} </color>";
            characterButtons[i].Initialize(workersControllers, taskStr, () =>
            {
                if (_selectedButton == characterButton)
                    return;

                if (_selectedButton != null)
                    _selectedButton.SetActiveFrame(false);
                _selectedButton = characterButton;
                _selectedCharacter = workerController;
                ShowCharacter(workerController.CharacterModel);
                ShowCharacterStats(workerController, showProfession);
            });
        }

        ShowNoCharacter(workersControllers == null || workersControllers.Count == 0);
        if (characterButtons.Count > 0)
            characterButtons[0].OnClickInvoke();

        _exitButton.SetOnClick(() => Close());
    }
}
