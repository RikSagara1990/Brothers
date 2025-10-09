using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ControlPanel : MonoBehaviour
{
    [SerializeField] private Button _buildingButton;
    private UIManager _uiManager;

    private bool _isInitialized;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }

    private bool _initialized;

    private void OnEnable()
    {
        if (!_initialized)
            Initialized();
    }

    private void Initialized()
    {
        _buildingButton.SetOnClick(() => _uiManager.BuilldingPanel.Show());
    }
}
