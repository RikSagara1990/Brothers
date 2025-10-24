using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterPanel : MonoBehaviour
{
    [SerializeField] List<CharacterButton> _characterButtons;
    [SerializeField] Image _characterImage;
    [SerializeField] LocalizeText _characterName;
    [SerializeField] GameObject _noCharacterLabel;
    [SerializeField] GameObject _workerStatsPanel;
    [SerializeField] Image _buildingIcon;
    [SerializeField] LocalizeText _buildingName;
    [SerializeField] List<IconCountSlider> _statsSliders;
    [SerializeField] Button _exitButton;

    private CharacterButton _selectedButton;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;

    [Inject]
    public void Construct(UIManager uiManager, PlayerData playerData, GameSettings gameSettings)
    {
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
    }

    public void Show()
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);

        List<WorkerController> workersControllers = _playerData.GetWorkers;
        List<CharacterButton> characterButtons = Extensions.AdjustObjectCount(_characterButtons, workersControllers.Count);
        for (int i = 0; i < workersControllers.Count; i++)
        {
            WorkerController workerController = workersControllers[i];
            CharacterButton characterButton = characterButtons[i];
            characterButtons[i].Initialize(workerController, _uiManager, () =>
            {
                if (_selectedButton == characterButton)
                    return;

                if (_selectedButton != null)
                    _selectedButton.SetActiveFrame(false);
                _selectedButton = characterButton;
                ShowCharacter(workerController);
            });
        }

        ShowNoCharacter(workersControllers == null || workersControllers.Count == 0);
        if (characterButtons.Count > 0)
            characterButtons[0].OnClickInvoke();

        _exitButton.SetOnClick(() => Close());
    }

    private void ShowCharacter(WorkerController workerController)
    {
        _characterImage.SetSpriteAndExpand(workerController.CharacterModel.GetIcon, 0.8f);
        _characterName.SetUid(workerController.CharacterModel.GetUidName);
        ShowCharacterStats(workerController);
    }

    private void ShowNoCharacter(bool active)
    {
        _noCharacterLabel.SetActive(active);
        _characterImage.gameObject.SetActive(!active);
        _workerStatsPanel.SetActive(!active);
        if (!active)
            _characterName.SetUid("");
    }

    public void ShowCharacterStats(WorkerController workerController)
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
