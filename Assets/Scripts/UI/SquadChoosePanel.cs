using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class SquadChoosePanel : MonoBehaviour
{
    public class CharacterCell
    {
        public Button Button;
        public Image ButtonImage;
        public Image Mask;
        public Image Image;
        public LocalizeText Text;
    }
    public event Action<SquadController> SelectedSquadEvent;
    [SerializeField] private List<CharacterCell> _characterCells = new();
    [SerializeField] private LocalizeText _label, _squadLabel;
    [SerializeField] private Button _chooseButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _arrowLeftButton;
    [SerializeField] private Button _arrowRightButton;
    [SerializeField] private Color _playerSquadMaskColor, _enemySquadMaskColor;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private SquadController _currentSquadController;


    [Inject]
    public void Construct(UIManager uiManager, PlayerData playerData)
    {
        _uiManager = uiManager;
        _playerData = playerData;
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
            _label.SetUid("SquadChoosePanelLabelYourSquad");
            _arrowLeftButton.gameObject.SetActive(true);
            _arrowLeftButton.SetOnClick(() => ChooseOtherPlayerSquad(true));
            _arrowRightButton.gameObject.SetActive(true);
            _arrowRightButton.SetOnClick(() => ChooseOtherPlayerSquad(false));
        }
        else
        {
            _label.SetUid("SquadChoosePanelLabelEnemySquad");
            _arrowLeftButton.gameObject.SetActive(false);
            _arrowRightButton.gameObject.SetActive(false);
        }

        ShowSquad();
        if (onSelectedSquad != null)
            SelectedSquadEvent += onSelectedSquad;

        _chooseButton.SetOnClick(() =>
        {
            SelectedSquadEvent?.Invoke(_currentSquadController);
            Close();
        });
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
                characterCell.Image.sprite = character.CharacterModel.GetIcon;
                characterCell.Text.SetUid($"#{character.CharacterModel.GetUidName} <br> {character.Level} #ShortLevel");
                characterCell.Text.GetTextMeshPro().verticalAlignment = TMPro.VerticalAlignmentOptions.Bottom;
            }
            else
            {
                characterCell.ButtonImage.ChangeImageAlpha(0);
                characterCell.Image.enabled = false;
                characterCell.Text.SetUid(_currentSquadController.IsPlayerSquad ? "SquadChoosePanelLabelChooseCharacter" : "");
                characterCell.Text.GetTextMeshPro().verticalAlignment = TMPro.VerticalAlignmentOptions.Middle;
            }

            if (_currentSquadController.IsPlayerSquad)
            {
                characterCell.Button.interactable = true;
                characterCell.Mask.color = _playerSquadMaskColor;
                List<PlayerCharacterController> characters = _playerData.GetCharacters;
                characterCell.Button.SetOnClick(() => _uiManager.CharactersPanel.Show(characters, (PlayerCharacterController)character));
                _uiManager.CharactersPanel.SelectedCharacterEvent += (selectedCharacter) =>
                {
                    SetCharacterinSquad(slotIndex, selectedCharacter);
                };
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
        if (_currentSquadController.SlotsCharacters.ContainsKey(slotIndex))
            _currentSquadController.SlotsCharacters[slotIndex] = character;
        else
            _currentSquadController.SlotsCharacters.Add(slotIndex, character);

        ShowSquad();
    }

    private void Close()
    {
        _uiManager.ClosePanel(transform);
        gameObject.SetActive(false);
        SelectedSquadEvent = null;
    }
}
