using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Zenject;

public class BuildUpdatePanel : MonoBehaviour
{
    [SerializeField] private LocalizeText _title;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Image _Icon;
    [SerializeField] private LocalizeText _levelText;
    [SerializeField] private LocalizeText _descriptionText;
    [SerializeField] private List<ImageWithText> _resources;
    [SerializeField] private LocalizeText _timeText;
    [SerializeField] private Button _updateButton;
    [SerializeField] private GameObject _workerLabel;
    [SerializeField] private Button _workerButton;
    [SerializeField] private Image _workerImage;
    [SerializeField] private Image _addWorkerImage;
    [SerializeField] private LocalizeText _workerDescription;
    [SerializeField] private List<IconCountSlider> _statsSliders;

    private UIManager _uiManager;
    private BuildingController _buildingController;
    private PlayerData _playerData;
    private TaskManager _taskManager;

    [Inject]
    public void Construct(UIManager uiManager, PlayerData playerData, TaskManager taskManager)
    {
        _uiManager = uiManager;
        _playerData = playerData;
        _taskManager = taskManager;
    }

    public void Show(BuildingController buildingController)
    {
        gameObject.SetActive(true);
        _uiManager.SetOpenedPanel(transform);
        _buildingController = buildingController;

        ShowBuildingInformation();
        ShowUpdateInformation();
        ShowWorkerInformation();
        _closeButton.SetOnClick(Close);
    }

    private void ShowBuildingInformation()
    {
        _title.SetUid(_buildingController.GetName);
        _Icon.sprite = _buildingController.GetIcon();
        if (_buildingController.IsUpdate())
            _levelText.SetUid($"#{_buildingController.GetName} #BuildUpdatePanelBuilding");

        else
            _levelText.SetUid($"#{_buildingController.GetName} #ShortLevel {_buildingController.GetCurrentLevel}");
        _descriptionText.SetUid(_buildingController.GetDescriptionUid());
    }

    private void ShowWorkerInformation()
    {
        if (_buildingController.GetCurrentLevel < 1 || _buildingController.model.GetWorkerProfession == Profession.None)
        {
            _workerImage.gameObject.SetActive(false);
            _workerDescription.SetUid("");
            _statsSliders[0].transform.parent.gameObject.SetActive(false);
            _addWorkerImage.gameObject.SetActive(false);
            _workerButton.gameObject.SetActive(false);
            _workerLabel.SetActive(false);
            return;
        }

        _workerButton.gameObject.SetActive(true);
        _workerLabel.SetActive(true);
        PlayerCharacterController workerController = _buildingController.GetCurrentWorker;
        if (workerController == null)
        {
            _workerImage.gameObject.SetActive(false);
            _workerDescription.SetUid("");
            _statsSliders[0].transform.parent.gameObject.SetActive(false);
            _addWorkerImage.gameObject.SetActive(true);
        }
        else
        {
            _workerImage.gameObject.SetActive(true);
            _workerImage.sprite = workerController.CharacterModel.GetIcon;
            float productMultiply = workerController.GetProfessionLevel(_buildingController.model.GetWorkerProfession) * GameSettings.ProfessionProductMultiply;
            string description = $"#{workerController.CharacterModel.GetUidName} \n #BuildUpdatePanelProductivity <color=\"green\">+ {productMultiply}%</color>";
            _workerDescription.SetUid(description);
            _statsSliders[0].transform.parent.gameObject.SetActive(true);
            _addWorkerImage.gameObject.SetActive(false);

            int indexSetedSlidder = 0;
            foreach (Profession profession in Enum.GetValues(typeof(Profession)))
            {
                if (profession == Profession.None)
                    continue;

                string levelStr = workerController.GetProfessionLevel(profession).ToString();
                if (profession == _buildingController.model.GetWorkerProfession)
                    levelStr = $"<color=\"green\">{levelStr}</color>";
                float progress = workerController.GetProfessionProgress(profession);
                Sprite icon = _uiManager.GetProfessionSprite(profession);
                _statsSliders[indexSetedSlidder].Initialize(icon, levelStr, progress);
                indexSetedSlidder++;
            }
        }

        _workerButton.SetOnClick(() =>
        {

            _uiManager.CharactersPanel.SelectedCharacterEvent += (character) =>
            {
                if (character is PlayerCharacterController selectedWorkerController)
                {
                    _buildingController.SetWorker(selectedWorkerController);
                    Show(_buildingController);
                }
            };

            List<PlayerCharacterController> workersControllers = _playerData.GetCharacters.FindAll(worker => worker.IsHaveTask() == false);
            workersControllers = workersControllers.OrderByDescending(worker => worker.GetProfessionLevel(_buildingController.model.GetWorkerProfession)).ToList();
            _uiManager.CharactersPanel.Show(workersControllers, null, _buildingController.model.GetWorkerProfession);
            Close();
        });
    }

    private void ShowUpdateInformation()
    {
        if (_buildingController.IsUpdate())
        {
            foreach (ImageWithText resource in _resources)
                resource.SetActive(false);

            _timeText.SetUid("<color=\"red\"> #BuildUpdatePanelBuilding </color>");
            _updateButton.gameObject.SetActive(false);
            return;
        }

        _updateButton.gameObject.SetActive(true);
        List<KeyValuePair<IPurchasePanelObject, int>> lockRequirements = _buildingController.GetLockNameRequirements();
        if (lockRequirements == null || lockRequirements.Count == 0)
        {
            Dictionary<ResourcesEnum, int> cost = _buildingController.GetPurchaseCost();
            _updateButton.interactable = _playerData.IsHaveResource(cost);

            int indexSetedResources = 0;
            foreach (KeyValuePair<ResourcesEnum, int> costItem in cost)
            {
                if (costItem.Key == ResourcesEnum.seconds)
                    continue;

                ImageWithText resourcePanel = _resources[indexSetedResources];
                resourcePanel.SetActive(true);
                resourcePanel.Image.sprite = _uiManager.GetResourceSprite(costItem.Key);
                resourcePanel.Text.text = costItem.Value.ToCompactString();
                resourcePanel.Text.color = _playerData.IsHaveResource(costItem.Key, costItem.Value) ? _uiManager.textColorNormalBlack : _uiManager.textColorWarning;
                indexSetedResources++;
            }
            for (int i = indexSetedResources; i < _resources.Count; i++)
                _resources[i].SetActive(false);

            if (cost.ContainsKey(ResourcesEnum.seconds))
            {
                int timeCostInSecond = cost[ResourcesEnum.seconds];
                _timeText.SetUid($"#Time {timeCostInSecond.ToTimeString()}");
            }
            else
            {
                _timeText.SetUid("");
            }

            _updateButton.SetOnClick(ButtonBuildAction);
        }
        else
        {
            foreach (ImageWithText resource in _resources)
                resource.SetActive(false);
            string lockDescription = "#Required : ";
            for (int i = 0; i < lockRequirements.Count; i++)
            {
                lockDescription += $"<color=\"red\">#{lockRequirements[i].Key.GetPurchaseNameUid()} #ShortLevel {lockRequirements[i].Value} </color>\n";
            }
            _timeText.SetUid(lockDescription);
            _updateButton.interactable = true;
            _updateButton.SetOnClick(() => Show((BuildingController)lockRequirements[0].Key));
        }
    }

    private void ButtonBuildAction()
    {
        _taskManager.CreateBuildingTask(_buildingController, _buildingController.GetCurrentLevel + 1);
        Close();
    }

    private void Close()
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
