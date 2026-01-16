using System.Collections.Generic;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using static ManagerTerrainGrid;

public class ActionPanel : MonoBehaviour
{
    [SerializeField] RectTransform _rectTransform;
    [SerializeField] Sprite _walkSpite, _attackSpite, _resourceSprite;
    [SerializeField] Image _image;
    [SerializeField] LocalizeText _label;
    [SerializeField] List<Button> _buttons;
    [SerializeField] List<LocalizeText> _buttonLabels;
    [SerializeField] HorizontalLayoutGroup _contentSizeFitter;
    [SerializeField] HorizontalLayoutGroup _horizontalLayoutGroup;
    [SerializeField] Button _hideButton;
    [SerializeField] float _standartSize = 510f;
    [Header("Squad panel")]
    [SerializeField] RectTransform _squadPanel;
    [SerializeField] Slider _squadSlider;
    [SerializeField] TextMeshProUGUI _squadCount;
    [SerializeField] Button _squadLeftArrow, _squadRightArrow, _squadButton;
    [SerializeField] List<Image> _squadHeroIcons;
    [SerializeField] GameObject _squadCreate;
    [Header("Enemy panel")]
    [SerializeField] GameObject _enemyPanel;
    [SerializeField] List<Image> _enemyHeroes;
    [SerializeField] List<TextMeshProUGUI> _enemyHeroLevels;
    [SerializeField] List<Image> _enemyWarriorsSlot1;
    [SerializeField] List<Image> _enemyWarriorsSlot2;
    [SerializeField] List<Image> _enemyWarriorsSlot3;
    [SerializeField] List<TextMeshProUGUI> _enemyWarriorCounts;
    [Header("Loot panel")]
    [SerializeField] RectTransform _lootPanel;
    [SerializeField] List<LootPanel> _loots;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private TaskManager _taskManager;
    private ManagerTerrainGrid _managerTerrainGrid;
    private PlayerSquadController _playerSquadController;
    private SettlementController _settlementController;
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(TaskManager taskManager, UIManager uiManager, PlayerData playerData, ManagerTerrainGrid managerTerrainGrid, SettlementController settlementController, CameraManager cameraManager)
    {
        _taskManager = taskManager;
        _uiManager = uiManager;
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _settlementController = settlementController;
        _cameraManager = cameraManager;
    }
    public void Show(Vector3 position)
    {
        _uiManager.ClickEffectSetPosition(position);
        _uiManager.ClickEffectSetActive(true);

        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _enemyPanel.gameObject.SetActive(false);
        _lootPanel.gameObject.SetActive(false);
        _image.gameObject.SetActive(true);
        _image.sprite = _walkSpite;
        _label.SetUid("ActionPanelMarch");
        ShowPlayerSquad();
        for (int i = 1; i < _buttons.Count; i++)
            _buttons[i].gameObject.SetActive(false);
        _buttonLabels[0].SetUid("ActionPanelMarch");
        _buttonLabels[0].SetPreferredSize();
        _buttons[0].SetOnClick(() =>
        {
            List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(_playerSquadController.GetPosition(), position, false);
            if (path != null && path.Count > 0)
                _taskManager.CreateSquadWalkTask(path, _playerSquadController);
            Close();
        });
        UpdatePanelSize();
        _hideButton.SetOnClick(() =>
        {
            Close();
        });
    }

    public void Show(EnemySquadControllerer enemySquadController)
    {
        enemySquadController.ToSelectObject();
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _image.gameObject.SetActive(false);
        _label.SetUid("");
        ShowEnemySquad(enemySquadController);
        ShowPlayerSquad();

        List<RuntimeNodeData> pathToPosition;
        if (_playerSquadController)
            pathToPosition = _managerTerrainGrid.GetPathOnNodes(_playerSquadController.transform.position, enemySquadController.transform.position);
        else
            pathToPosition = _managerTerrainGrid.GetPathOnNodes(_settlementController.characterBridgehead.transform.position, enemySquadController.transform.position);
        if (pathToPosition == null)
        {
            FileLogger.LogError($"Path for {enemySquadController.gameObject} is not found!");
            return;
        }

        for (int i = 0; i < pathToPosition.Count; i++)
        {
            if (pathToPosition[i].ObjectOnNode != null && pathToPosition[i].ObjectOnNode is EnemySquadControllerer enemySquad)
            {
                _cameraManager.ShowPosition(enemySquad.GetPanelPosition(), 1f);
                return;
            }
        }


        for (int i = 0; i < 3; i++)
            pathToPosition.RemoveAt(pathToPosition.Count - 1);

        List<Vector3> path = _managerTerrainGrid.RuntimeNodeDataListToWorldPosList(pathToPosition, false);

        //add loots
        for (int i = 1; i < _buttons.Count; i++)
            _buttons[i].gameObject.SetActive(false);
        _buttonLabels[0].SetUid("ActionPanelMarch");
        _buttonLabels[0].SetPreferredSize();
        _buttons[0].SetOnClick(() =>
        {
            _taskManager.CreateTaskQueue(_playerSquadController, enemySquadController, path);
            Close();
        });
        _hideButton.SetOnClick(() =>
        {
            Close();
        });
    }

    private void ShowEnemySquad(EnemySquadControllerer enemySquadController)
    {
        _enemyPanel.SetActive(true);
        for (int i = 0; i < _enemyHeroes.Count; i++)
        {
            HeroController heroController = enemySquadController.heroes[i];
            if (heroController == null)
            {
                _enemyHeroes[i].gameObject.SetActive(false);
                _enemyHeroLevels[i].text = "";
            }
            else
            {
                _enemyHeroes[i].gameObject.SetActive(true);
                _enemyHeroes[i].sprite = heroController.CharacterModel.GetIcon;
                _enemyHeroLevels[i].text = heroController.Level.ToString();
            }
        }
        int warriorCountForOneIcon = enemySquadController.MaxSquadWarriorCount / enemySquadController.slotsWarriors.Count / _enemyWarriorsSlot1.Count;

        for (int i = 0; i < enemySquadController.slotsWarriors.Count; i++)
        {
            if (i == 0)
                ShowWarriors(_enemyWarriorsSlot1, enemySquadController.slotsWarriors[i], i, warriorCountForOneIcon);
            else if (i == 1)
                ShowWarriors(_enemyWarriorsSlot2, enemySquadController.slotsWarriors[i], i, warriorCountForOneIcon);
            else if (i == 2)
                ShowWarriors(_enemyWarriorsSlot3, enemySquadController.slotsWarriors[i], i, warriorCountForOneIcon);
        }
    }

    private void ShowWarriors(List<Image> warriorsIcons, List<KeyValuePair<WarriorModel, int>> slowWarriors, int slotIndex, int countForOneIcon)
    {
        List<KeyValuePair<WarriorModel, int>> warriorIconCount = GameSettings.CalculateWarriorViewCount(slowWarriors, countForOneIcon);
        int warriorCount = 0;

        int iconIndex = 0;
        foreach (KeyValuePair<WarriorModel, int> pairModelIconsCount in warriorIconCount)
        {
            for (int i = 0; i < pairModelIconsCount.Value; i++)
            {
                warriorsIcons[iconIndex].gameObject.SetActive(true);
                warriorsIcons[iconIndex].sprite = pairModelIconsCount.Key.GetIcon;
                iconIndex++;
            }
        }
        for (int i = iconIndex; i < warriorsIcons.Count; i++)
            warriorsIcons[i].gameObject.SetActive(false);

        for (int x = 0; x < slowWarriors.Count; x++)
            warriorCount += slowWarriors[x].Value;

        _enemyWarriorCounts[slotIndex].text = warriorCount > 0 ? warriorCount.ToString() : "";
    }

    private void ShowLoots()
    {

    }

    public void Show(PlayerSquadController squadController)
    {
        gameObject.SetActive(true);
        _uiManager.ClickEffectSetActive(true);
        ShowSquad(squadController);
    }

    public void ShowPlayerSquad()
    {
        List<PlayerSquadController> squadControllers = _playerData.Squads;
        int indexNotEmptySquad = 0;
        if (squadControllers[0])
        {
            for (int i = 0; i < squadControllers.Count; i++)
                if (!squadControllers[i].IsEmpty)
                    indexNotEmptySquad = i;
        }

        _squadPanel.gameObject.SetActive(true);
        ShowSquad(squadControllers[indexNotEmptySquad]);
        _squadLeftArrow.SetOnClick(() =>
        {
            int currentIndex = _playerData.Squads.IndexOf(_playerSquadController) - 1;
            if (currentIndex < 0)
                currentIndex = _playerData.Squads.Count - 1;
            ShowSquad(_playerData.Squads[currentIndex]);
        });

        _squadRightArrow.SetOnClick(() =>
        {
            int currentIndex = _playerData.Squads.IndexOf(_playerSquadController) + 1;
            if (currentIndex >= _playerData.Squads.Count)
                currentIndex = 0;
            ShowSquad(_playerData.Squads[currentIndex]);
        });

        _squadButton.SetOnClick(() =>
        {
            Hide();
            _uiManager.CharacterPanel.ChooseSquad(_playerSquadController);
        });
    }

    private void ShowSquad(PlayerSquadController squadController)
    {
        _playerSquadController = squadController;

        if (squadController.IsEmpty)
        {
            _squadSlider.gameObject.SetActive(false);
            _squadCount.text = "";
            foreach (Image image in _squadHeroIcons)
                image.gameObject.SetActive(false);
            _squadCreate.gameObject.SetActive(true);
            _buttons[0].gameObject.SetActive(false);
        }
        else
        {
            _buttons[0].gameObject.SetActive(true);
            _squadSlider.gameObject.SetActive(true);
            _squadSlider.maxValue = squadController.MaxSquadWarriorCount;
            _squadSlider.value = squadController.CurrentSquadWarriorCount;
            _squadCount.text = $"{squadController.CurrentSquadWarriorCount}/{squadController.MaxSquadWarriorCount}";
            for (int i = 0; i < _squadHeroIcons.Count; i++)
            {
                HeroController heroController = squadController.heroes[i];
                if (heroController == null)
                {
                    _squadHeroIcons[i].gameObject.SetActive(false);
                }
                else
                {
                    _squadHeroIcons[i].gameObject.SetActive(true);
                    _squadHeroIcons[i].sprite = heroController.CharacterModel.GetIcon;
                }
            }
            _squadCreate.gameObject.SetActive(false);
        }
    }

    private void UpdatePanelSize()
    {
        _contentSizeFitter.CalculateLayoutInputHorizontal();
        Vector2 size = _rectTransform.sizeDelta;
        size.x = _squadPanel.gameObject.activeSelf ? _squadPanel.sizeDelta.x : _horizontalLayoutGroup.preferredWidth;
        size.y = _standartSize + (_lootPanel.gameObject.activeSelf ? _lootPanel.sizeDelta.y : 0);
        _rectTransform.sizeDelta = size;
    }

    private void Hide()
    {
        gameObject.SetActive(false);
        _uiManager.ClickEffectSetActive(false);
    }

    private void Close()
    {
        _uiManager.ClickEffectSetActive(false);
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
