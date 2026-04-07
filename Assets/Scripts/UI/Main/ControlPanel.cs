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
    private PlayerData _playerData;
    private ServiceRegistry _serviceRegistry;

    private bool _isInitialized;

    [Inject]
    public void Construct(
        UIManager uiManager,
        CameraManager cameraManager,
        PlayerData playerData,
        ServiceRegistry serviceRegistry)
    {
        _uiManager = uiManager;
        _cameraManager = cameraManager;
        _playerData = playerData;
        _serviceRegistry = serviceRegistry;
    }

    private void OnEnable()
    {
        if (!_isInitialized)
            Initialized();
    }

    private void Initialized()
    {
        _charactersButton.SetOnClick(() => _uiManager.CharactersPanel.Show(_playerData.GetCharacters));
        _buildingButton.SetOnClick(() => _uiManager.BuilldingPanel.Show());
        _mapButton.SetOnClick(() =>
        {
            if (_serviceRegistry.Has<SettlementController>())
                _cameraManager.ShowPosition(_serviceRegistry.Get<SettlementController>().GetMainBuildingExitPos());
        });

        _isInitialized = true;
    }
}
