using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterPanel : MonoBehaviour
{
    [Serializable]
    public class HeroButton
    {
        public Image Icon;
        public Image Frame;
        public Button Button;
        public TextMeshProUGUI CountText;

    }
    [Serializable]
    public class WarriorButton
    {
        public List<Image> Icons;
        public Image Frame;
        public Button Button;
        public TextMeshProUGUI CountText;
    }
    public event Action<CharacterBaseController> SelectedCharacterEvent;

    [SerializeField] private List<CharacterButton> _characterButtons;
    [SerializeField] private GameObject _characterPanel;
    [SerializeField] private Image _characterImage;
    [SerializeField] private LocalizeText _characterName;
    [SerializeField] private GameObject _noCharacterLabel;
    [SerializeField] private Button _acceptButton;
    [SerializeField] private LocalizeText _acceptButtonLocalizeText;
    [Header("Workers panel")]
    [SerializeField] private GameObject _workerStatsPanel;
    [SerializeField] private Image _buildingIcon;
    [SerializeField] private LocalizeText _buildingName;
    [SerializeField] private List<IconCountSlider> _statsSliders;
    [SerializeField] private Button _exitButton;
    [SerializeField] private GameObject _workerPanel;
    [Header("Warrior panel")]
    [SerializeField] private GameObject _warriorPanel;
    [SerializeField] private TextMeshProUGUI _warriorPanelStatAtk;
    [SerializeField] private TextMeshProUGUI _warriorPanelStatDef;
    [SerializeField] private TextMeshProUGUI _warriorPanelStatHp;
    [SerializeField] private TextMeshProUGUI _warriorPanelStatWeight;
    [SerializeField] private TextMeshProUGUI _warriorPanelStatSquadCount;
    [SerializeField] private GameObject _buyingPanel;
    [SerializeField] private List<ImageWithText> _buyingPanelResources;
    [SerializeField] private LocalizeText _buyingPanelTimeText;
    [SerializeField] private Slider _buyingPanelSlider;
    [SerializeField] private TextMeshProUGUI _buyingPanelSliderTextCount;
    [SerializeField] private LocalizeText _warriorPanelInfo;
    [Header("Squad panel")]
    [SerializeField] private GameObject _squadPanel;
    [SerializeField] private LocalizeText _squadPanelTextCount;
    [SerializeField] private Slider _squadPanelSlider;
    [SerializeField] private List<HeroButton> _squadPanelHeroButtons;
    [SerializeField] private List<WarriorButton> _squadPanelWarriorButtons;
    [SerializeField] private Color _selectedColor = Color.red;
    [SerializeField] private Color _unselectedColor = Color.yellow;
    [SerializeField] private Slider _squadPanelSliderOtherCount;
    [Header("Action panel")]
    [SerializeField] private Button _actionButton;
    [SerializeField] private LocalizeText _actionButtonLocalizeText;


    private CharacterButton _selectedButton;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private MilitaryYardComponent _militaryYard;
    private SettlementController _settlementController;
    private TaskManager _taskManager;
    private Dictionary<ResourcesEnum, int> _currentCost = new();
    private Dictionary<WarriorButton, Dictionary<WarriorModel, int>> _currentSquadWarriors = new(3);
    private List<KeyValuePair<WarriorModel, int>> _playerWarriors = new();
    private List<HeroController> _currentSquadHeroes = new(3);
    private List<HeroController> _playerHeroes = new();
    private Image _squadSelectedButtonFrame;
    private int _maxSquadWarriorCount, _currentSquadWarriorCount;
    private SquadController _currentSquadController;
    private CharacterBaseController _selectedCharacter;

    private int freeSlotsCount;

    [Inject]
    public void Construct(UIManager uiManager, PlayerData playerData, GameSettings gameSettings, TaskManager taskManager, SettlementController settlementController)
    {
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
        _taskManager = taskManager;
        _settlementController = settlementController;
    }

    public void ChooseSquad(SquadController squadController)
    {
        _currentSquadController = squadController;

        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _workerPanel.SetActive(false);
        _buyingPanel.SetActive(false);
        _squadPanel.SetActive(true);
        _playerHeroes = _playerData.GetHeroes(true);
        _playerWarriors = _playerData.GetWarriors();
        if (_currentSquadController.IsEmpty)
            SetDefaultSquad();
        else
            ShowSquad(squadController);
        InitializeSquadButton();
        UpdateSquadHeroesCount();
        _exitButton.SetOnClick(() => Close());
        ShowCreateSquadButton();

        _squadPanelHeroButtons[0].Button.onClick.Invoke();
    }

    private void InitializeSquadButton()
    {
        for (int i = 0; i < _squadPanelWarriorButtons.Count; i++)
        {
            WarriorButton warriorButton = _squadPanelWarriorButtons[i];
            warriorButton.Frame.color = _unselectedColor;
            warriorButton.Button.SetOnClick(() =>
              {
                  if (_squadSelectedButtonFrame == warriorButton.Frame)
                      return;

                  if (_squadSelectedButtonFrame != null)
                      _squadSelectedButtonFrame.color = _unselectedColor;
                  _squadSelectedButtonFrame = warriorButton.Frame;
                  _squadSelectedButtonFrame.color = _selectedColor;

                  ShowSquadWarriors(warriorButton);
              });
        }
        for (int i = 0; i < _squadPanelHeroButtons.Count; i++)
        {
            int index = i;
            HeroButton heroButton = _squadPanelHeroButtons[i];
            Image frame = heroButton.Frame;
            frame.color = _unselectedColor;
            UpdateSquadHeroButton(index);
            heroButton.Button.SetOnClick(() =>
              {
                  if (_squadSelectedButtonFrame == frame)
                      return;

                  if (_squadSelectedButtonFrame != null)
                      _squadSelectedButtonFrame.color = _unselectedColor;
                  _squadSelectedButtonFrame = frame;
                  _squadSelectedButtonFrame.color = _selectedColor;

                  ShowPlayerHeroes(index);
              });
        }
    }

    private void UpdateSquadWarriorButton(WarriorButton warriorButton)
    {
        Dictionary<WarriorModel, int> _currentWarriorsSlot = _currentSquadWarriors[warriorButton];

        int warriorCountForOneIcon = _maxSquadWarriorCount / _currentSquadWarriors.Count / warriorButton.Icons.Count;
        List<KeyValuePair<WarriorModel, int>> pairsModelIconsCount = GameSettings.CalculateWarriorViewCount(_currentWarriorsSlot.ToList(), warriorCountForOneIcon);

        int iconIndex = 0;
        foreach (KeyValuePair<WarriorModel, int> pairModelIconsCount in pairsModelIconsCount)
        {
            for (int i = 0; i < pairModelIconsCount.Value; i++)
            {
                warriorButton.Icons[iconIndex].gameObject.SetActive(true);
                warriorButton.Icons[iconIndex].sprite = pairModelIconsCount.Key.GetIcon;
                iconIndex++;
            }
        }
        for (int i = iconIndex; i < warriorButton.Icons.Count; i++)
            warriorButton.Icons[iconIndex].gameObject.SetActive(false);

        int warriorCount = 0;
        foreach (int count in _currentWarriorsSlot.Values)
            warriorCount += count;
        warriorButton.CountText.text = warriorCount > 0 ? warriorCount.ToString() : "";
    }


    private void UpdateSquadHeroButton(int buttonIndex)
    {
        HeroController heroController = _currentSquadHeroes.Count > buttonIndex ? _currentSquadHeroes[buttonIndex] : null;
        HeroButton heroButton = _squadPanelHeroButtons[buttonIndex];

        Color color = heroButton.Icon.color;
        if (heroController == null)
        {
            heroButton.Icon.gameObject.SetActive(false);
            color.a = 0;
            heroButton.CountText.text = "";
        }
        else
        {
            heroButton.Icon.gameObject.SetActive(true);
            heroButton.Icon.sprite = heroController.CharacterModel.GetIcon;
            color.a = 1;
            heroButton.CountText.text = "";
        }
    }

    private void SetDefaultSquad()
    {
        SetDefaultHeroes();
        SetDefaultWarriors();
    }

    private void SetDefaultHeroes()
    {
        _currentSquadHeroes = new();
        for (int i = 0; i < _squadPanelHeroButtons.Count; i++)
        {
            if (_playerHeroes.Count > i)
                _currentSquadHeroes.Add(_playerHeroes[i]);
            else
                _currentSquadHeroes.Add(null);
        }

        UpdateSquadHeroesCount();
    }

    private void SetDefaultWarriors()
    {
        int warriorsCountForButtons = _maxSquadWarriorCount / _squadPanelWarriorButtons.Count;

        _currentSquadWarriors.Clear();
        _currentSquadWarriorCount = 0;
        List<KeyValuePair<WarriorModel, int>> playerWarriorsCopy = new(_playerWarriors);
        for (int i = 0; i < _squadPanelWarriorButtons.Count && i < 3; i++)
        {
            _currentSquadWarriors.Add(_squadPanelWarriorButtons[i], new());
            Dictionary<WarriorModel, int> keyValuePair = _currentSquadWarriors[_squadPanelWarriorButtons[i]];
            TypeBySquadTurn type = TypeBySquadTurn.Tank;
            if (i == 1)
                type = TypeBySquadTurn.Assault;
            else if (i == 2)
                type = TypeBySquadTurn.Ranged;

            int warriorsCountForButton = warriorsCountForButtons;

            for (int x = 0; x < playerWarriorsCopy.Count && warriorsCountForButton > 0; x++)
            {
                if (playerWarriorsCopy[x].Key.GetTypeBySquadTurn() != type)
                    continue;

                KeyValuePair<WarriorModel, int> playerWarrior = playerWarriorsCopy[x];
                if (!keyValuePair.ContainsKey(playerWarrior.Key))
                    keyValuePair.Add(playerWarrior.Key, 0);

                if (playerWarrior.Value > warriorsCountForButton)
                {
                    keyValuePair[playerWarrior.Key] += warriorsCountForButton;
                    _currentSquadWarriorCount += warriorsCountForButton;
                    warriorsCountForButton = 0;
                    playerWarriorsCopy[x] = new(playerWarrior.Key, playerWarrior.Value - warriorsCountForButton);
                }
                else
                {
                    keyValuePair[playerWarrior.Key] += playerWarrior.Value;
                    _currentSquadWarriorCount += playerWarrior.Value;
                    warriorsCountForButton -= playerWarrior.Value;
                    playerWarriorsCopy.RemoveAt(x);
                    x--;
                }
            }
        }

        if (playerWarriorsCopy.Count == 0 || _currentSquadWarriorCount == _maxSquadWarriorCount)
        {
            UpdateSquadWarriorCount();
            foreach (WarriorButton warriorButton in _squadPanelWarriorButtons)
                UpdateSquadWarriorButton(warriorButton);
            return;
        }


        int countNeeds = _maxSquadWarriorCount - _currentSquadWarriorCount;

        while (_currentSquadWarriorCount != _maxSquadWarriorCount && playerWarriorsCopy.Count > 0 && countNeeds > 0)
        {
            for (int x = 0; x < playerWarriorsCopy.Count; x++)
            {
                KeyValuePair<WarriorModel, int> keyValuePair = playerWarriorsCopy[x];

                int buttonIndex = 0;
                if (playerWarriorsCopy[x].Key.GetTypeBySquadTurn() == TypeBySquadTurn.Assault)
                    buttonIndex = 1;
                else if (playerWarriorsCopy[x].Key.GetTypeBySquadTurn() == TypeBySquadTurn.Ranged)
                    buttonIndex = 2;

                WarriorButton warriorButton = _squadPanelWarriorButtons[buttonIndex];
                if (keyValuePair.Value > countNeeds)
                {
                    _currentSquadWarriors[warriorButton][keyValuePair.Key] += countNeeds;
                    _currentSquadWarriorCount += countNeeds;
                    return;
                }
                else
                {
                    _currentSquadWarriors[warriorButton][keyValuePair.Key] += keyValuePair.Value;
                    _currentSquadWarriorCount += keyValuePair.Value;
                    playerWarriorsCopy.RemoveAt(x);
                    x--;
                }
            }
        }

        UpdateSquadWarriorCount();
        foreach (WarriorButton warriorButton in _squadPanelWarriorButtons)
            UpdateSquadWarriorButton(warriorButton);
    }

    private void ShowSquad(SquadController squadController)
    {
        _currentSquadController = squadController;
        // SetHeroes(squadController.heroes);
        // SetWarriors(squadController._slotsCharacters);
    }

    private void SetHeroes(List<HeroController> heroes)
    {
        _currentSquadHeroes = new();
        for (int i = 0; i < _squadPanelHeroButtons.Count; i++)
            _currentSquadHeroes.Add(heroes[i]);
        foreach (HeroController hero in heroes)
        {
            if (hero != null)
                _playerHeroes.Add(hero);
        }
        _playerHeroes = _playerHeroes.OrderBy(w => w.Level).ToList();
        UpdateSquadHeroesCount();
    }

    private void SetWarriors(List<List<KeyValuePair<WarriorModel, int>>> warriors)
    {
        _currentSquadWarriors.Clear();
        _currentSquadWarriorCount = 0;
        for (int i = 0; i < _squadPanelWarriorButtons.Count && i < 3; i++)
        {
            _currentSquadWarriors.Add(_squadPanelWarriorButtons[i], new());
            Dictionary<WarriorModel, int> keyValuePair = _currentSquadWarriors[_squadPanelWarriorButtons[i]];
            foreach (KeyValuePair<WarriorModel, int> modelCountPair in warriors[i])
            {
                keyValuePair.Add(modelCountPair.Key, modelCountPair.Value);
                int existingIndex = _playerWarriors.FindIndex(x => x.Key == modelCountPair.Key);
                if (existingIndex >= 0)
                {
                    KeyValuePair<WarriorModel, int> currentPair = _playerWarriors[existingIndex];
                    _playerWarriors[existingIndex] = new KeyValuePair<WarriorModel, int>(currentPair.Key, currentPair.Value + modelCountPair.Value);
                }
                else
                {
                    _playerWarriors.Add(modelCountPair);
                }
            }
        }
        _playerWarriors = _playerWarriors.OrderBy(w => w.Key.GetTypeBySquadTurn())
          .ThenBy(w => w.Key.Rang)
          .ToList();

        foreach (WarriorButton warriorButton in _squadPanelWarriorButtons)
            UpdateSquadWarriorButton(warriorButton);

        UpdateSquadWarriorCount();
    }

    private void ShowPlayerHeroes(int buttonIndex)
    {
        _selectedButton = null;
        HeroController _currentSelectedHero = _currentSquadHeroes[buttonIndex];

        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, _playerHeroes.Count);
        for (int i = 0; i < _playerHeroes.Count; i++)
        {
            HeroController heroController = _playerHeroes[i];
            CharacterButton characterButton = characterButtons[i];
            if (_currentSelectedHero == heroController)
                _selectedButton = characterButton;

            string heroLvStr = $"#ShortLevel {heroController.Level}";
            if (_currentSelectedHero != null)
                _selectedButton.SetActiveFrame(_currentSelectedHero == heroController);
            string levelStr = $"#ShortLevel {heroController.Level}";
            characterButton.Initialize(heroController.CharacterModel, levelStr, () =>
            {
                if (_selectedButton != characterButton)
                {
                    if (_selectedButton != null)
                        _selectedButton.SetActiveFrame(false);

                    _selectedButton = characterButton;
                    ShowState(heroController);
                }

                if (_currentSquadHeroes[buttonIndex] == heroController)
                {
                    _currentSquadHeroes[buttonIndex] = null;
                }
                else
                {
                    RemoveHeroFromSquad(heroController);
                    _currentSquadHeroes[buttonIndex] = heroController;

                }
                UpdateSquadHeroButton(buttonIndex);
                UpdateSquadHeroesCount();
                SetDefaultWarriors();
            });
        }
        if (_selectedButton != null)
        {
            _selectedButton.SetActiveFrame(true);
            ShowState(_currentSelectedHero);
        }
        else
        {
            _warriorPanel.SetActive(false);
        }
    }

    private void RemoveHeroFromSquad(HeroController heroController)
    {
        if (_currentSquadHeroes.Contains(heroController))
        {
            int indexHeroe = _currentSquadHeroes.IndexOf(heroController);
            _currentSquadHeroes[indexHeroe] = null;
            UpdateSquadHeroButton(indexHeroe);
        }
    }

    private Dictionary<WarriorModel, int> GetSettedWarriors()
    {
        Dictionary<WarriorModel, int> settedWarriors = new();
        foreach (Dictionary<WarriorModel, int> currentSquadWarrior in _currentSquadWarriors.Values)
        {
            foreach (KeyValuePair<WarriorModel, int> keyValuePair in currentSquadWarrior)
            {
                if (settedWarriors.ContainsKey(keyValuePair.Key))
                    settedWarriors[keyValuePair.Key] += keyValuePair.Value;
                else
                    settedWarriors.Add(keyValuePair.Key, keyValuePair.Value);
            }
        }

        return settedWarriors;
    }

    private int GetSettedWarriorCount(WarriorModel warriorModel)
    {
        int settedWarriors = 0;
        foreach (Dictionary<WarriorModel, int> currentSquadWarrior in _currentSquadWarriors.Values)
        {
            if (currentSquadWarrior.ContainsKey(warriorModel))
                settedWarriors += currentSquadWarrior[warriorModel];
        }

        return settedWarriors;
    }

    private int GetAllWarriorCount(WarriorModel warriorModel)
    {
        foreach (KeyValuePair<WarriorModel, int> keyValuePair in _playerWarriors)
        {
            if (keyValuePair.Key == warriorModel)
                return keyValuePair.Value;
        }
        return 0;
    }

    private Dictionary<WarriorModel, int> GetFreeWarriors()
    {
        Dictionary<WarriorModel, int> settedWarriors = GetSettedWarriors();
        Dictionary<WarriorModel, int> freeWarriors = new();
        foreach (KeyValuePair<WarriorModel, int> keyValuePair in _playerWarriors)
        {
            if (!settedWarriors.ContainsKey(keyValuePair.Key))
                freeWarriors.Add(keyValuePair.Key, keyValuePair.Value);
            else
            {
                if (settedWarriors[keyValuePair.Key] == keyValuePair.Value)
                    continue;
                else
                    freeWarriors.Add(keyValuePair.Key, keyValuePair.Value - settedWarriors[keyValuePair.Key]);
            }
        }
        return freeWarriors;
    }

    private void ShowSquadWarriors(WarriorButton warriorButton)
    {
        _selectedButton = null;

        Dictionary<WarriorModel, int> _currentWarriorsSlot = _currentSquadWarriors[warriorButton];
        Dictionary<WarriorModel, int> freeWarriors = GetFreeWarriors();

        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, _playerWarriors.Count);
        for (int i = 0; i < _playerWarriors.Count; i++)
        {
            WarriorModel warriorModel = _playerWarriors[i].Key;
            CharacterButton characterButton = characterButtons[i];
            int freeCount = freeWarriors.ContainsKey(warriorModel) ? freeWarriors[warriorModel] : 0;
            int currentCount = _currentWarriorsSlot.ContainsKey(warriorModel) ? _currentWarriorsSlot[warriorModel] : 0;
            string warriorsCountStr = currentCount > 0 ? $"<color=green>{currentCount}</color>" : "";
            warriorsCountStr += freeCount > 0 ? $"({freeCount})" : "";
            characterButton.Initialize(warriorModel, warriorsCountStr, () =>
            {
                if (_selectedButton == characterButton)
                    return;

                if (_selectedButton != null)
                    _selectedButton.SetActiveFrame(false);
                _selectedButton = characterButton;
                ShowState(warriorModel);
                ShowChangeWarriorsCountPanel(warriorButton, warriorModel);
            });
        }
        if (characterButtons.Count > 0)
            characterButtons[0].OnClickInvoke();
        else
            _warriorPanel.SetActive(false);
    }

    public void Show(MilitaryYardComponent militaryYard)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _workerPanel.SetActive(false);
        _squadPanel.SetActive(false);
        _buyingPanel.SetActive(true);
        _characterPanel.SetActive(true);

        _militaryYard = militaryYard;
        List<WarriorModel> warriorModels = militaryYard.WarriorModels;
        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, warriorModels.Count);
        freeSlotsCount = _playerData.GetWarriorFreeSlots;
        for (int i = 0; i < warriorModels.Count; i++)
        {
            WarriorModel warriorModel = warriorModels[i];
            CharacterButton characterButton = characterButtons[i];
            bool isAvailable = militaryYard.Level >= warriorModel.GetRequirementLevel;
            characterButtons[i].Initialize(warriorModel, _playerData.GetCountFreeWarrior(warriorModel).ToString(), () =>
            {
                if (_selectedButton == characterButton)
                    return;

                if (_selectedButton != null)
                    _selectedButton.SetActiveFrame(false);
                _selectedButton = characterButton;
                ShowCharacter(warriorModel);
                ShowState(warriorModel);
                if (isAvailable && freeSlotsCount > 0)
                    ShowBuyingPanel(warriorModel);
                else
                    ShowInfoPanel(warriorModel);
            }, isAvailable);
        }

        if (characterButtons.Count > 0)
            characterButtons[0].OnClickInvoke();

        _exitButton.SetOnClick(() => Close());
    }

    public void Show(List<PlayerCharacterController> workersControllers, Profession showProfession = Profession.None)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _workerPanel.SetActive(true);
        _squadPanel.SetActive(false);
        _buyingPanel.SetActive(false);
        _characterPanel.SetActive(true);
        _warriorPanel.SetActive(false);
        UpdateSelectedCharacterButton();

        _militaryYard = null;

        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, workersControllers.Count);
        for (int i = 0; i < workersControllers.Count; i++)
        {
            PlayerCharacterController workerController = workersControllers[i];
            CharacterButton characterButton = characterButtons[i];

            string taskStr = workerController.IsFree ? "" : $"<color=\"red\"> #{workerController.GetCurrentTaskUid()} </color>";
            characterButtons[i].Initialize(workerController.CharacterModel, taskStr, () =>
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

    private void UpdateSelectedCharacterButton()
    {
        if (SelectedCharacterEvent != null)
        {
            _actionButton.gameObject.SetActive(true);

            _actionButton.SetOnClick(() =>
            {
                SelectedCharacterEvent?.Invoke(_selectedCharacter);
                Close();
            });
        }
    }

    private void ShowCharacter(CharacterModel characterModel)
    {
        _characterPanel.SetActive(true);
        _characterImage.SetSpriteAndExpand(characterModel.GetIcon, 0.8f);
        _characterName.SetUid(characterModel.GetUidName);
    }

    private void ShowNoCharacter(bool active)
    {
        _noCharacterLabel.SetActive(active);
        _characterImage.gameObject.SetActive(!active);
        _workerStatsPanel.SetActive(!active);
        if (!active)
            _characterName.SetUid("");
    }

    private void ShowCharacterStats(PlayerCharacterController workerController, Profession showProfession)
    {
        if (!_characterImage.gameObject.activeSelf)
            _characterImage.gameObject.SetActive(true);

        int indexSetedSlidder = 0;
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
            _statsSliders[indexSetedSlidder].Initialize(icon, professionLevelStr, progress);
            indexSetedSlidder++;
        }

        BuildingController buildingController = workerController.CurrentBuilding;
        if (buildingController)
        {
            _buildingIcon.gameObject.SetActive(true);
            _buildingIcon.SetSpriteAndExpand(buildingController.GetIcon(), 0.25f);
        }
        else
        {
            _buildingIcon.gameObject.SetActive(false);
        }
    }

    private void ShowState(WarriorModel warriorModel)
    {
        if (!_warriorPanel.activeInHierarchy)
            _warriorPanel.SetActive(true);
        _warriorPanelStatAtk.text = warriorModel.GetBaseAttack.ToString();
        _warriorPanelStatDef.text = warriorModel.GetBaseDef.ToString();
        _warriorPanelStatHp.text = warriorModel.GetBaseHp.ToString();
        _warriorPanelStatWeight.text = warriorModel.GetBaseWeight.ToString();
        _warriorPanelStatSquadCount.transform.parent.gameObject.SetActive(false);
    }

    private void ShowState(HeroController heroController)
    {
        // if (!_warriorPanel.activeInHierarchy)
        //     _warriorPanel.SetActive(true);
        // _warriorPanelStatAtk.text = heroController.GetAttack.ToString();
        // _warriorPanelStatDef.text = heroController.GetDef.ToString();
        // _warriorPanelStatHp.text = heroController.GetHp.ToString();
        // _warriorPanelStatWeight.text = heroController.GetWeight.ToString();
        // _warriorPanelStatSquadCount.transform.parent.gameObject.SetActive(true);
        // _warriorPanelStatSquadCount.text = heroController.SquadCount.ToString();
        // _buyingPanelSlider.gameObject.SetActive(false);
        // _squadPanelSliderOtherCount.gameObject.SetActive(false);
        // _buyingPanelSliderTextCount.text = "";
        // _warriorPanelInfo.gameObject.SetActive(false);
    }

    private void ShowBuyingPanel(WarriorModel warriorModel)
    {
        _buyingPanel.SetActive(true);
        _warriorPanelInfo.gameObject.SetActive(false);

        int maxTrainCount = _militaryYard.GetMaxTrainCount();
        _buyingPanelSlider.gameObject.SetActive(true);
        _buyingPanelSlider.minValue = 1;
        _buyingPanelSlider.maxValue = maxTrainCount < freeSlotsCount ? maxTrainCount : freeSlotsCount;
        _buyingPanelSlider.SetOnValueChanged((ev) => UpdatePrice(warriorModel));
        _buyingPanelSlider.value = _buyingPanelSlider.maxValue;
        _acceptButtonLocalizeText.SetUid("CharacterPanelTrainButton");
        _acceptButton.SetOnClick(() =>
        {
            _playerData.RemoveResource(_currentCost);
            _taskManager.CreateTrainTask(_militaryYard, warriorModel, (int)_buyingPanelSlider.value);
            Close();
        });
        UpdatePrice(warriorModel);
    }

    private void ShowCreateSquadButton()
    {
        foreach (ImageWithText resource in _buyingPanelResources)
            resource.SetActive(false);

        _buyingPanel.SetActive(true);

        _acceptButtonLocalizeText.SetUid("CharacterPanelChooseSquad");
        _acceptButton.SetOnClick(() =>
        {
            List<List<KeyValuePair<WarriorModel, int>>> warriors = new(_squadPanelWarriorButtons.Count);
            for (int i = 0; i < _squadPanelWarriorButtons.Count; i++)
            {
                List<KeyValuePair<WarriorModel, int>> warriorsSlotList = new();
                Dictionary<WarriorModel, int> warriorsSlot = _currentSquadWarriors[_squadPanelWarriorButtons[i]];
                foreach (KeyValuePair<WarriorModel, int> keyValuePair in warriorsSlot)
                    warriorsSlotList.Add(keyValuePair);

                warriors.Add(warriorsSlotList);
            }

            // _currentSquadController.Create(_currentSquadHeroes, warriors);
            if (_uiManager.IsOpenedPanel(_uiManager.ActionPanel.transform))
                _uiManager.ActionPanel.Show((PlayerSquadController)_currentSquadController);

            Close();
        });
    }

    private void ShowChangeWarriorsCountPanel(WarriorButton warriorButton, WarriorModel warriorModel)
    {
        Dictionary<WarriorModel, int> _currentWarriorsSlot = _currentSquadWarriors[warriorButton];
        int settedCount = GetSettedWarriorCount(warriorModel);
        int allCount = GetAllWarriorCount(warriorModel);
        int currentCount = _currentWarriorsSlot.ContainsKey(warriorModel) ? _currentWarriorsSlot[warriorModel] : 0;
        int countInOtherSlots = settedCount - currentCount;
        int freeCount = allCount - countInOtherSlots;
        int maxPossibleCount = _maxSquadWarriorCount - (_currentSquadWarriorCount - currentCount);
        int maxPossibleSliderCount = maxPossibleCount + countInOtherSlots;

        foreach (ImageWithText resource in _buyingPanelResources)
            resource.SetActive(false);

        _buyingPanel.SetActive(true);
        if (countInOtherSlots > 0)
        {
            _squadPanelSliderOtherCount.gameObject.SetActive(true);
            _squadPanelSliderOtherCount.maxValue = allCount;
            _squadPanelSliderOtherCount.SetValueWithoutNotify(countInOtherSlots);
        }
        else
        {
            _squadPanelSliderOtherCount.gameObject.SetActive(false);
        }

        if (currentCount == 0 && freeCount == 0)
        {
            _buyingPanelSlider.gameObject.SetActive(false);
            _buyingPanelSliderTextCount.text = "";
            _warriorPanelInfo.SetUid("CharacterPanelAllWarriorsAreDeployed");
            _warriorPanelInfo.gameObject.SetActive(true);
            return;
        }
        else
        {
            _buyingPanelSlider.gameObject.SetActive(true);
            _warriorPanelInfo.gameObject.SetActive(false);
        }

        _buyingPanelSlider.minValue = 0;
        _buyingPanelSlider.maxValue = allCount;
        _buyingPanelSlider.SetValueWithoutNotify(settedCount);
        _buyingPanelSliderTextCount.text = currentCount.ToString();

        _buyingPanelSlider.SetOnValueChanged((ev) =>
        {
            if (_buyingPanelSlider.value > maxPossibleSliderCount)
            {
                _buyingPanelSlider.SetValueWithoutNotify(maxPossibleSliderCount);
                _buyingPanelSliderTextCount.text = maxPossibleCount.ToString();

                if (maxPossibleSliderCount > 0 && _currentWarriorsSlot.ContainsKey(warriorModel) && _currentWarriorsSlot[warriorModel] == maxPossibleCount)
                    return;
                if (maxPossibleSliderCount == 0)
                    return;
            }

            if (_buyingPanelSlider.value > countInOtherSlots)
            {
                int value = (int)_buyingPanelSlider.value - countInOtherSlots;
                if (!_currentWarriorsSlot.ContainsKey(warriorModel))
                    _currentWarriorsSlot.Add(warriorModel, value);
                else
                    _currentWarriorsSlot[warriorModel] = value;

                _buyingPanelSliderTextCount.text = _currentWarriorsSlot[warriorModel].ToString();
            }
            else
            {
                if (_currentWarriorsSlot.ContainsKey(warriorModel))
                    _currentWarriorsSlot.Remove(warriorModel);

                _buyingPanelSlider.SetValueWithoutNotify(countInOtherSlots);
                _buyingPanelSliderTextCount.text = "0";
            }

            UpdateSquadWarriorCount();
            UpdateSquadWarriorButton(warriorButton);
            string warriorsCountStr = _currentWarriorsSlot.ContainsKey(warriorModel) && _currentWarriorsSlot[warriorModel] > 0 ? $"<color=green>{_currentWarriorsSlot[warriorModel]}</color>" : "";
            int freeValue = allCount - (int)_buyingPanelSlider.value;
            warriorsCountStr += freeValue > 0 ? $"({freeValue})" : "";
            _selectedButton.SetDescription(warriorsCountStr);
        });
    }

    private void UpdateSquadHeroesCount()
    {
        // _maxSquadWarriorCount = 0;
        // foreach (HeroController hero in _currentSquadHeroes)
        // {
        //     if (hero != null)
        //         _maxSquadWarriorCount += hero.SquadCount;
        // }

        // UpdateSquadWarriorCount();
    }

    private void UpdateSquadWarriorCount()
    {
        _currentSquadWarriorCount = 0;

        foreach (KeyValuePair<WarriorButton, Dictionary<WarriorModel, int>> currentSquadWarrior in _currentSquadWarriors)
        {
            int warriorsCount = 0;
            foreach (int warriorCount in currentSquadWarrior.Value.Values)
            {
                warriorsCount += warriorCount;
            }
            currentSquadWarrior.Key.CountText.text = warriorsCount.ToString();
            _currentSquadWarriorCount += warriorsCount;
        }

        _squadPanelTextCount.SetUid($"#CharacterPanelSqualTroops {_currentSquadWarriorCount}/<color=green>{_maxSquadWarriorCount}</color>");
        _squadPanelSlider.maxValue = _maxSquadWarriorCount;
        _squadPanelSlider.value = _currentSquadWarriorCount;
    }

    private void ShowInfoPanel(WarriorModel warriorModel)
    {
        _buyingPanel.SetActive(false);
        _warriorPanelInfo.gameObject.SetActive(true);

        if (freeSlotsCount > 0)
        {
            BuildingController buildingController = _militaryYard.GetBuildingController;
            _warriorPanelInfo.SetUid($"#Required #{buildingController.GetName} #ShortLevel {warriorModel.GetRequirementLevel}");
        }
        else
        {
            BuildingController buildingController = _settlementController.towmComponent.GetBuildingController;
            _warriorPanelInfo.SetUid($"#UnitLimitReached #{buildingController.GetName}");
        }

        _warriorPanelInfo.SetColor(Color.red);
    }

    private void UpdatePrice(WarriorModel warriorModel)
    {
        int count = (int)_buyingPanelSlider.value;

        int indexSetedResources = 0;
        Dictionary<ResourcesEnum, int> cost = warriorModel.GetCost;
        bool canTrain = true;
        _currentCost.Clear();
        foreach (KeyValuePair<ResourcesEnum, int> costItem in cost)
        {
            if (costItem.Key == ResourcesEnum.seconds)
                continue;

            ImageWithText resourcePanel = _buyingPanelResources[indexSetedResources];
            resourcePanel.SetActive(true);
            resourcePanel.Image.sprite = _uiManager.GetResourceSprite(costItem.Key);
            int currentCostValue = costItem.Value * count;
            _currentCost.Add(costItem.Key, currentCostValue);
            resourcePanel.Text.text = currentCostValue.ToCompactString();
            bool isHaveResource = _playerData.IsHaveResource(costItem.Key, currentCostValue);
            if (!isHaveResource)
                canTrain = false;
            resourcePanel.Text.color = isHaveResource ? Color.white : Color.red;
            indexSetedResources++;
        }
        for (int i = indexSetedResources; i < _buyingPanelResources.Count; i++)
            _buyingPanelResources[i].SetActive(false);

        _buyingPanelTimeText.SetUid($"#Time {(cost[ResourcesEnum.seconds] * count).ToTimeString()}");
        _buyingPanelSliderTextCount.text = count.ToString();
        _acceptButton.interactable = canTrain;
    }

    private void Close()
    {
        if (_selectedButton != null)
        {
            _selectedButton.SetActiveFrame(false);
            _selectedButton = null;
        }
        if (_squadSelectedButtonFrame != null)
        {
            _squadSelectedButtonFrame.color = _unselectedColor;
            _squadSelectedButtonFrame = null;
        }

        _actionButton.gameObject.SetActive(false);

        _squadPanelSliderOtherCount.gameObject.SetActive(false);
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);

        SelectedCharacterEvent = null;
        _actionButton.gameObject.SetActive(false);

        if (_uiManager.IsOpenedPanel(_uiManager.ActionPanel.transform))
            _uiManager.ActionPanel.Show((PlayerSquadController)_currentSquadController);
    }
}
