using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;

public class ObjectInvisibleButtonPanel : ObjectPanelBase<IInteractInvisibleButton>
{
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _rectTransform;
    private IInteractInvisibleButton _interactInvisibleButton;

    public override PanelType GetPanelType() => PanelType.InvisibleButtonPanel; 

    public override void Initialize(IInteractInvisibleButton panelObject)
    {
        _interactInvisibleButton = panelObject;
        _button.SetOnClick(() => _uiManager.ObjectSelectedPanel.Show(panelObject));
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
