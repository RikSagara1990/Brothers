using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class SquadWorldPanel : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _rectTransform;
    
    private IInteractInvisibleButton _interactInvisibleButton;
    private CameraManager _cameraManager;
    private UIManager _uiManager;

    [Inject]
    public void Construct(CameraManager cameraManager, UIManager uiManager)
    {
        _cameraManager = cameraManager;
        _uiManager = uiManager;
    }

    private void Initialize(IInteractInvisibleButton interactInvisibleButton)
    {
        _interactInvisibleButton = interactInvisibleButton;
        _button.SetOnClick(() => _uiManager.ObjectSelectedPanel.Show(interactInvisibleButton));
        UpdateSize();
        _cameraManager.ZoomChanged += UpdateSize;
    }

    public void OnDisable()
    {
        if (_interactInvisibleButton != null)
        {
            _cameraManager.ZoomChanged -= UpdateSize;
            if (_uiManager.ObjectSelectedPanel.IsOpen(_interactInvisibleButton))
                _uiManager.ObjectSelectedPanel.Hide();
        }
    }

    private void UpdateSize()
    {
        float zoomFactor = _cameraManager.GetCurrentZoonFactor();
        Vector3 canvasScale = _uiManager.CanvasUiRectTr.localScale;
        Vector2 buttonSize = _interactInvisibleButton.GetButtonSize();

        _rectTransform.localScale = buttonSize * canvasScale * zoomFactor;
    }
}
