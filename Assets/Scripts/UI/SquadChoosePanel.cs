using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using static ManagerTerrainGrid;

public class SquadChoosePanel : MonoBehaviour
{
    [Serializable]
    public class CharacterCell
    {
        public Button Button;
        public Image ButtonImage;
        public Image Mask;
        public Image Image;
        public LocalizeText Text;
    }
    public event Action<SquadController> SelectedSquadEvent;
    public event Action CloseEvent;
    [SerializeField] private List<CharacterCell> _characterCells = new();
    [SerializeField] private LocalizeText _label, _squadLabel;
    [SerializeField] private Button _chooseButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _arrowLeftButton;
    [SerializeField] private Button _arrowRightButton;
    [SerializeField] private Color _playerSquadMaskColor, _enemySquadMaskColor;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private ManagerTerrainGrid _managerTerrainGrid;
    private SquadController _currentSquadController;
    private TaskManager _taskManager;
    private CameraManager _cameraManager;


    [Inject]
    public void Construct(UIManager uiManager, PlayerData playerData, ManagerTerrainGrid managerTerrainGrid, TaskManager taskManager, CameraManager cameraManager)
    {
        _uiManager = uiManager;
        _playerData = playerData;
        _managerTerrainGrid = managerTerrainGrid;
        _taskManager = taskManager;
        _cameraManager = cameraManager;
    }

    public void Show(SquadController squadController = null, Action<SquadController> onSelectedSquad = null)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);

        if (squadController == null)
            squadController = _playerData.GetFreeSquad();

        _currentSquadController = squadController;
        if (_currentSquadController.IsPlayerSquad)
        {
            _label.SetUid("SquadChoosePanelLabelChooseCharacter");
            _arrowLeftButton.gameObject.SetActive(true);
            _arrowLeftButton.SetOnClick(() => ChooseOtherPlayerSquad(true));
            _arrowRightButton.gameObject.SetActive(true);
            _arrowRightButton.SetOnClick(() => ChooseOtherPlayerSquad(false));

            _chooseButton.SetOnClick(() =>
            {
                SelectedSquadEvent?.Invoke(_currentSquadController);
                Close(false);
            });
        }
        else
        {
            _label.SetUid("SquadChoosePanelLabelEnemySquad");
            _arrowLeftButton.gameObject.SetActive(false);
            _arrowRightButton.gameObject.SetActive(false);

            _chooseButton.SetOnClick(() =>
            {
                Close(false);
                Show(_playerData.GetFreeSquad(), (playerSquad) => TryToCreateBattleTask((SquadController)squadController, (PlayerSquadController)playerSquad));
            });
        }

        ShowSquad();
        if (onSelectedSquad != null)
            SelectedSquadEvent += onSelectedSquad;

        _closeButton.SetOnClick(() => Close(true));
    }

    private void TryToCreateBattleTask(SquadController enemySquad, PlayerSquadController playerSquad)
    {
        List<RuntimeNodeData> pathToPosition = _managerTerrainGrid.GetPathOnNodes(playerSquad.GetPosition(), enemySquad.GetPosition());

        for (int i = 0; i < 3; i++)
            pathToPosition.RemoveAt(pathToPosition.Count - 1);

        for (int i = 0; i < pathToPosition.Count; i++)
        {
            if (pathToPosition[i].ObjectOnNode != null && pathToPosition[i].ObjectOnNode is SquadController enemy)
            {
                Close(false);
                _cameraManager.ShowPosition(enemy.GetPanelPosition(), 1f);
                return;
            }
        }
        List<Vector3> path = _managerTerrainGrid.RuntimeNodeDataListToWorldPosList(pathToPosition, false);
        _taskManager.CreateTaskQueue(playerSquad, enemySquad, path);
        Close(false);
    }

    private void ChooseOtherPlayerSquad(bool left)
    {
        List<PlayerSquadController> playerSquads = _playerData.Squads;
        if (playerSquads.Count <= 1)
            return;

        int currentIndex = playerSquads.IndexOf((PlayerSquadController)_currentSquadController);
        int newIndex = left ? currentIndex - 1 : currentIndex + 1;
        if (newIndex < 0)
            newIndex = playerSquads.Count - 1;
        else if (newIndex >= playerSquads.Count)
            newIndex = 0;
        _currentSquadController = playerSquads[newIndex];
        ShowSquad();
    }

    private void ShowSquad()
    {
        for (int i = 0; i < _characterCells.Count; i++)
        {
            int slotIndex = i;
            CharacterCell characterCell = _characterCells[slotIndex];
            CharacterBaseController character = _currentSquadController.SlotsCharacters.ContainsKey(slotIndex) ? _currentSquadController.SlotsCharacters[slotIndex] : null;
            if (character != null)
            {
                characterCell.ButtonImage.ChangeImageAlpha(1);
                characterCell.Image.enabled = true;
                characterCell.Mask.enabled = true;
                characterCell.Image.sprite = character.CharacterModel.GetIcon;
                characterCell.Text.SetUid($"#{character.CharacterModel.GetUidName} <br> {character.Level} #ShortLevel");
                characterCell.Text.GetTextMeshPro().verticalAlignment = TMPro.VerticalAlignmentOptions.Bottom;
            }
            else
            {
                characterCell.ButtonImage.ChangeImageAlpha(200);
                characterCell.Image.enabled = false;
                characterCell.Mask.enabled = false;
                characterCell.Text.SetUid(_currentSquadController.IsPlayerSquad ? "SquadChoosePanelLabelChooseCharacter" : "");
                characterCell.Text.GetTextMeshPro().verticalAlignment = TMPro.VerticalAlignmentOptions.Middle;
            }

            if (_currentSquadController.IsPlayerSquad)
            {
                characterCell.Button.interactable = true;
                characterCell.Mask.color = _playerSquadMaskColor;
                List<PlayerCharacterController> characters = _playerData.GetCharacters;
                characterCell.Button.SetOnClick(() =>
                {
                    _uiManager.CharactersPanel.Show(characters, (PlayerCharacterController)character);
                    _uiManager.CharactersPanel.SelectedCharacterEvent += (selectedCharacter) =>
                    {
                        SetCharacterinSquad(slotIndex, selectedCharacter);
                    };
                    _uiManager.CharactersPanel.CloseEvent += () =>
                    {
                        gameObject.SetActive(true);
                        _uiManager.SetOpenedPanel(transform);
                    };

                    Hide();
                });
            }
            else
            {
                characterCell.Button.interactable = false;
                characterCell.Mask.color = _enemySquadMaskColor;
            }
        }

        if (_currentSquadController.IsPlayerSquad)
        {
            int squadNumber = _playerData.Squads.IndexOf((PlayerSquadController)_currentSquadController) + 1;
            _squadLabel.SetUid($"#SquadChoosePanelPlayerSquad {squadNumber}");
        }
        else
        {
            _squadLabel.SetUid("SquadChoosePanelEnemySquad");
        }
    }

    private void SetCharacterinSquad(int slotIndex, CharacterBaseController character)
    {
        rework here
        if (_currentSquadController.SlotsCharacters.ContainsKey(slotIndex))
        {
            _currentSquadController.SlotsCharacters[slotIndex].squadController = null;
            _currentSquadController.SlotsCharacters[slotIndex] = character;
        }
        else
        {
            if (character.squadController != null)
            {
                int currentslotIndex = character.squadController.SlotsCharacters.FirstOrDefault(x => x.Value == character).Key;
                character.squadController.SlotsCharacters.Remove(currentslotIndex);
                character.squadController.UpdateSquad();
                character.squadController = null;
            }
            _currentSquadController.SlotsCharacters.Add(slotIndex, character);
        }

        character.squadController = _currentSquadController;

        gameObject.SetActive(true);
        _uiManager.SetOpenedPanel(transform);
        _currentSquadController.UpdateSquad();
        ShowSquad();
    }

    private void Hide()
    {
        gameObject.SetActive(false);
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
        SelectedSquadEvent = null;
    }
}
