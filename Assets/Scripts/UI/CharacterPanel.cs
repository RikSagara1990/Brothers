using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterPanel : MonoBehaviour
{
    [SerializeField] private List<CharacterButton> _characterButtons;
    [SerializeField] private Image _characterImage;
    [SerializeField] private LocalizeText _characterName;
    [SerializeField] private GameObject _noCharacterLabel;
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
    [SerializeField] private GameObject _buyingPanel;
    [SerializeField] private List<ImageWithText> _buyingPanelResources;
    [SerializeField] private LocalizeText _buyingPanelTimeText;
    [SerializeField] private Slider _buyingPanelSlider;
    [SerializeField] private TextMeshProUGUI _buyingPanelSliderTextCount;
    [SerializeField] private Button _buyingPanelButton;
    [SerializeField] private LocalizeText _warriorPanelInfo;

    private CharacterButton _selectedButton;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private MilitaryYardComponent _militaryYard;
    private SettlementController _settlementController;
    private TaskManager _taskManager;
    private Dictionary<ResourcesEnum, int> _currentCost = new();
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

    public void Show(MilitaryYardComponent militaryYard)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _workerPanel.SetActive(false);
        _buyingPanel.SetActive(true);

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

    public void Show()
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _workerPanel.SetActive(true);
        _buyingPanel.SetActive(false);

        _militaryYard = null;

        List<WorkerController> workersControllers = _playerData.GetWorkers;
        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, workersControllers.Count);
        for (int i = 0; i < workersControllers.Count; i++)
        {
            WorkerController workerController = workersControllers[i];
            CharacterButton characterButton = characterButtons[i];
            characterButtons[i].Initialize(workerController.CharacterModel, workerController.GetCurrentTaskUid(), () =>
            {
                if (_selectedButton == characterButton)
                    return;

                if (_selectedButton != null)
                    _selectedButton.SetActiveFrame(false);
                _selectedButton = characterButton;
                ShowCharacter(workerController.CharacterModel);
                ShowCharacterStats(workerController);
            });
        }

        ShowNoCharacter(workersControllers == null || workersControllers.Count == 0);
        if (characterButtons.Count > 0)
            characterButtons[0].OnClickInvoke();

        _exitButton.SetOnClick(() => Close());
    }

    private void ShowCharacter(ICharacterModel characterModel)
    {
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

    private void ShowCharacterStats(WorkerController workerController)
    {
        if (!_characterImage.gameObject.activeSelf)
            _characterImage.gameObject.SetActive(true);

        int indexSetedSlidder = 0;
        foreach (Profession profession in Enum.GetValues(typeof(Profession)))
        {
            if (profession == Profession.None)
                continue;

            int level = workerController.GetProfessionLevel(profession);
            float progress = workerController.GetProfessionProgress(profession);
            Sprite icon = _uiManager.GetProfessionSprite(profession);
            _statsSliders[indexSetedSlidder].Initialize(icon, level.ToString(), progress);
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
        _warriorPanelStatAtk.text = warriorModel.GetBaseAttack.ToString();
        _warriorPanelStatDef.text = warriorModel.GetBaseDef.ToString();
        _warriorPanelStatHp.text = warriorModel.GetBaseHp.ToString();
        _warriorPanelStatWeight.text = warriorModel.GetBaseWeight.ToString();
    }

    private void ShowBuyingPanel(WarriorModel warriorModel)
    {
        _buyingPanel.SetActive(true);
        _warriorPanelInfo.gameObject.SetActive(false);

        int maxTrainCount = _militaryYard.GetMaxTrainCount();
        _buyingPanelSlider.maxValue = maxTrainCount < freeSlotsCount ? maxTrainCount : freeSlotsCount;
        _buyingPanelSlider.SetOnValueChanged((ev) => UpdatePrice(warriorModel));
        _buyingPanelSlider.value = _buyingPanelSlider.maxValue;
        _buyingPanelButton.SetOnClick(() =>
        {
            _playerData.RemoveResource(_currentCost);
            _taskManager.CreateTrainTask(_militaryYard, warriorModel, (int)_buyingPanelSlider.value);
            Close();
        });
        UpdatePrice(warriorModel);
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
            _warriorPanelInfo.SetUid($"UnitLimitReached #{buildingController.GetName}");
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
        _buyingPanelButton.interactable = canTrain;
    }

    private void Close()
    {
        if (_selectedButton != null)
        {
            _selectedButton.SetActiveFrame(false);
            _selectedButton = null;
        }

        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
