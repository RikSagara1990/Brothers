using UnityEngine;
using Zenject;

public abstract class WorldPanel : MonoBehaviour
{
    public RectTransform GetRectTransform() => _rectTransform;
    [SerializeField] protected RectTransform _rectTransform;

    protected IInteractInvisibleButton _interactInvisibleButton;
    protected CameraManager _cameraManager;
    protected UIManager _uiManager;

    [Inject]
    public void Construct(CameraManager cameraManager, UIManager uiManager)
    {
        _cameraManager = cameraManager;
        _uiManager = uiManager;
    }

    public void OnDisable()
    {
        if (_interactInvisibleButton != null)
        {
            _cameraManager.ZoomChanged -= UpdateSize;
            if (_uiManager.ObjectSelectedPanel.IsOpen(_interactInvisibleButton))
                _uiManager.ObjectSelectedPanel.Hide();
        }
        gameObject.SetActive(false);
    }

    public virtual void Initialize(IPanelObject panelObject) { }

    protected virtual void UpdateSize()
    {
        float zoomFactor = _cameraManager.GetCurrentZoonFactor();
        Vector3 canvasScale = _uiManager.CanvasUiRectTr.localScale;
        Vector2 buttonSize = _interactInvisibleButton.GetButtonSize();

        _rectTransform.localScale = buttonSize * canvasScale * zoomFactor;
    }

    public abstract WorldPanelType GetTypePanel();
}
