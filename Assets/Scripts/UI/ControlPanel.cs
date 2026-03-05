using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ControlPanel : MonoBehaviour
{
    [SerializeField] private Button _charactersButton;
    [SerializeField] private Button _buildingButton;
    [SerializeField] private Button _mapButton;
    private UIManager _uiManager;
    private CameraManager _cameraManager;
    private SettlementController _settlementController;
    private PlayerData _playerData;

    private bool _isInitialized;

    [Inject]
    public void Construct(UIManager uiManager, CameraManager cameraManager, SettlementController settlementController, PlayerData playerData)
    {
        _uiManager = uiManager;
        _cameraManager = cameraManager;
        _settlementController = settlementController;
        _playerData = playerData;
    }

    private bool _initialized;

    private void OnEnable()
    {
        if (!_initialized)
            Initialized();
    }

    private void Initialized()
    {
        _charactersButton.SetOnClick(() => _uiManager.CharactersPanel.Show(_playerData.GetCharacters));
        _buildingButton.SetOnClick(() => _uiManager.BuilldingPanel.Show());
        _mapButton.SetOnClick(() => _cameraManager.ShowPosition(_settlementController.GetMainBuildingExitPos()));
    }
}
