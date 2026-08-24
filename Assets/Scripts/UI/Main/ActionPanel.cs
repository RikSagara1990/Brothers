using System.Collections.Generic;
using static GoldenBoy.Extensions;
using GoldenBoy.FileLogger;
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
    [SerializeField] VerticalLayoutGroup _verticalLayoutGroup;
    [Header("Squad panel")]
    [SerializeField] RectTransform _squadPanel;
    [SerializeField] Button _squadLeftArrow, _squadRightArrow, _squadButton;
    [SerializeField] List<ImageWithText> _squadCharacters;
    [SerializeField] GameObject _squadCreate;
    [SerializeField] Toggle _autoBattleToggle;
    [Header("Enemy panel")]
    [SerializeField] GameObject _enemyPanel;
    [SerializeField] List<ImageWithText> characterPanelList;
    [Header("Loot panel")]
    [SerializeField] RectTransform _lootPanel;
    [SerializeField] List<LootPanel> _loots;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private TaskManager _taskManager;
    private ManagerTerrainGrid _managerTerrainGrid;
    private PlayerSquadController _playerSquadController;
    private ServiceRegistry _serviceRegistry;
    private CameraManager _cameraManager;
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(
        TaskManager taskManager,
        UIManager uiManager,
        PlayerData playerData,
        ManagerTerrainGrid managerTerrainGrid,
        ServiceRegistry serviceRegistry,
        CameraManager cameraManager,
        LoadSceneManager loadSceneManager)
    {
        _taskManager = taskManager;
        _uiManager = uiManager;
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _serviceRegistry = serviceRegistry;
        _cameraManager = cameraManager;
        _loadSceneManager = loadSceneManager;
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
        _lootPanel.gameObject.SetActive(false);
        ShowSquad(enemySquadController, characterPanelList);
        _autoBattleToggle.gameObject.SetActive(true);
        ShowPlayerSquad();

        List<RuntimeNodeData> pathToPosition = null;
        if (_playerSquadController)
            pathToPosition = _managerTerrainGrid.GetPathOnNodes(_playerSquadController.GetPosition(), enemySquadController.GetPosition());
        else
        {
            if (_serviceRegistry.Has<SettlementController>())
                pathToPosition = _managerTerrainGrid.GetPathOnNodes(_serviceRegistry.Get<SettlementController>().characterBridgehead.transform.position, enemySquadController.GetPosition());
        }

        if (pathToPosition == null)
        {
            FileLogger.LogError($"Path for {enemySquadController.gameObject} is not found!");
            return;
        }

        for (int i = 0; i < pathToPosition.Count; i++)
        {
            if (pathToPosition[i].ObjectOnNode != null && pathToPosition[i].ObjectOnNode is SquadController enemySquad)
            {
                _cameraManager.ShowPosition(enemySquad.GetPanelPosition(), 1f);
                return;
            }
        }

        int removeCount = 6;
        pathToPosition.RemoveRange(pathToPosition.Count - removeCount, removeCount);
        List<Vector3> path = _managerTerrainGrid.RuntimeNodeDataListToWorldPosList(pathToPosition, false);

        //add loots
        for (int i = 1; i < _buttons.Count; i++)
            _buttons[i].gameObject.SetActive(false);
        _buttonLabels[0].SetUid("ActionPanelMarch");
        _buttonLabels[0].SetPreferredSize();
        _buttons[0].SetOnClick(() =>
        {
            if (_autoBattleToggle.isOn)
                _taskManager.CreateTaskQueue(_playerSquadController, enemySquadController, path);
            else
            {
                if (_loadSceneManager.CurrentSceneName == "LocalMapOnly")
                    _taskManager.CreateManualAttackTask(_playerSquadController, enemySquadController, null, true);
                else
                    _taskManager.CreateManualAttackTask(_playerSquadController, enemySquadController, path, true);
            }

            Close();
        });
        _hideButton.SetOnClick(() =>
        {
            Close();
        });
        UpdatePanelSize();
    }

    private void ShowSquad(SquadController squadController, List<ImageWithText> characterPanelList)
    {
        if (characterPanelList == _squadCharacters)
        {
            _squadPanel.gameObject.SetActive(true);
            if (squadController.IsEmpty)
            {
                _squadCreate.gameObject.SetActive(true);
                _buttons[0].gameObject.SetActive(false);
            }
            else
            {
                _squadCreate.gameObject.SetActive(false);
                _buttons[0].gameObject.SetActive(true);
            }
        }
        else
        {
            _enemyPanel.SetActive(true);
        }

        for (int i = 0; i < characterPanelList.Count; i++)
        {
            if (squadController.SlotsCharacters.ContainsKey(i))
            {
                characterPanelList[i].Image.transform.parent.gameObject.SetActive(true);
                characterPanelList[i].Image.sprite = squadController.SlotsCharacters[i].CharacterModel.GetIcon;
                characterPanelList[i].Text.text = squadController.SlotsCharacters[i].Level.ToString();
            }
            else
            {
                characterPanelList[i].Image.transform.parent.gameObject.SetActive(false);
                characterPanelList[i].Text.text = "";
            }
        }

    }

    private void ShowLoots()
    {

    }

    public void Show(PlayerSquadController squadController)
    {
        gameObject.SetActive(true);
        _uiManager.ClickEffectSetActive(true);
        ShowSquad(squadController, _squadCharacters);
    }

    public void ShowPlayerSquad()
    {
        _playerSquadController = _playerData.GetFreeSquad();
        if (_playerSquadController == null)
            _playerSquadController = _playerData.Squads[0];

        ShowSquad(_playerSquadController, _squadCharacters);
        _squadPanel.gameObject.SetActive(true);

        _squadLeftArrow.SetOnClick(() =>
        {
            int currentIndex = _playerData.Squads.IndexOf(_playerSquadController) - 1;
            if (currentIndex < 0)
                currentIndex = _playerData.Squads.Count - 1;

            _playerSquadController = _playerData.Squads[currentIndex];
            ShowSquad(_playerSquadController, _squadCharacters);
        });

        _squadRightArrow.SetOnClick(() =>
        {
            int currentIndex = _playerData.Squads.IndexOf(_playerSquadController) + 1;
            if (currentIndex >= _playerData.Squads.Count)
                currentIndex = 0;

            _playerSquadController = _playerData.Squads[currentIndex];
            ShowSquad(_playerSquadController, _squadCharacters);
        });

        _squadButton.SetOnClick(() =>
        {
            Hide();

            _uiManager.SquadChoosePanel.CloseEvent += () =>
            {
                ShowSquad(_playerSquadController, _squadCharacters);
                gameObject.SetActive(true);
            };

            _uiManager.SquadChoosePanel.Show(_playerSquadController, squadController =>
            {
                ShowSquad(squadController, _squadCharacters);
                gameObject.SetActive(true);
            });
        });
    }

    private void UpdatePanelSize()
    {
        _contentSizeFitter.CalculateLayoutInputHorizontal();
        Vector2 size = _rectTransform.sizeDelta;
        size.x = _squadPanel.gameObject.activeSelf ? _squadPanel.sizeDelta.x : _horizontalLayoutGroup.preferredWidth;
        _verticalLayoutGroup.CalculateLayoutInputHorizontal();
        _verticalLayoutGroup.CalculateLayoutInputVertical();
        size.y = _verticalLayoutGroup.minHeight;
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
