using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using static GoldenBoy.Extensions;
using Zenject;

public class SquadPanel : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _healthImage;
    [SerializeField] private Image _timeImage;
    [SerializeField] private Image _stateImage;
    [SerializeField] List<Image> _heroIcons = new();

    private CameraManager _cameraManager;
    private PlayerSquadController _squadController;
    private UIManager _uiManager;

    [Inject]
    public void Construct(CameraManager cameraManager, UIManager uiManager)
    {
        _cameraManager = cameraManager;
        _uiManager = uiManager;
        gameObject.SetActive(false);
    }

    public void Initialize(PlayerSquadController squad)
    {
        _squadController = squad;
        _squadController.ChangeStateEvent += UpdateStateIcon;
        gameObject.SetActive(true);

        UpdateHeroIcons();
        UpdateHealth();
        _button.SetOnClick(() =>
        {
            if (_cameraManager.IsShowPosition(_squadController.transform.position) || !_squadController.IsActive)
                _uiManager.SquadChoosePanel.Show(squad);
            else
                _cameraManager.ShowPosition(_squadController.GetPosition());
        });
    }

    public void Disable()
    {
        _squadController.ChangeStateEvent -= UpdateStateIcon;
        _squadController = null;
        gameObject.SetActive(false);
    }

    public void UpdateHeroIcons()
    {
        for (int i = 0; i < _heroIcons.Count; i++)
        {
            if (_squadController.SlotsCharacters.ContainsKey(i))
            {
                _heroIcons[i].gameObject.SetActive(true);
                _heroIcons[i].sprite = _squadController.SlotsCharacters[i].CharacterModel.GetIcon;

            }
            else
            {
                _heroIcons[i].gameObject.SetActive(false);
            }
        }
    }

    private void UpdateHealth()
    {
        if (_squadController.MaxHealth < 1)
            _healthImage.fillAmount = 0;
        else
            _healthImage.fillAmount = _squadController.Health / _squadController.MaxHealth;
    }

    private void UpdateStateIcon(Sprite icon)
    {
        if (icon == null)
        {
            _stateImage.gameObject.SetActive(false);
        }
        else
        {
            _stateImage.gameObject.SetActive(true);
            _stateImage.sprite = icon;
        }
    }

    private void UpdateTime()
    {
        if (!_squadController.IsHaveTask())
        {
            _timeImage.fillAmount = 0;
        }
        else
        {

        }
    }
}
