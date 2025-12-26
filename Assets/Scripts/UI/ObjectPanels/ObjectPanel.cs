using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ObjectPanel : MonoBehaviour
{
    [SerializeField] private Image _buttonImage;
    [SerializeField] private Image _timerFillImage;
    [SerializeField] private Image _resourceImage;
    [SerializeField] private TextMeshProUGUI _timerTMPro;
    [SerializeField] private TextMeshProUGUI _countTMPro;
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _rectTransform;
    [SerializeField] private Color _buttonStandartColot;

    private ITimerPanelObject _timerPanelObject;
    private ICustomInteractPanel _customInteractPanel;
    private IInteractInvisibleButton _interactInvisibleButton;
    private CameraManager _cameraManager;
    private UIManager _uiManager;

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
    }

    public void Initialize(IPanelObject panelObject)
    {
        if (panelObject is ITimerPanelObject timerPanelObject)
            Initialize(timerPanelObject);
        else if (panelObject is ICustomInteractPanel customInteractPanel)
            Initialize(customInteractPanel);
        else if (panelObject is IInteractPanelObject interactPanelObject)
            Initialize(interactPanelObject);
        else if (panelObject is IInteractInvisibleButton interactInvisibleButton)
            Initialize(interactInvisibleButton);
    }

    private void Initialize(ITimerPanelObject timerPanelObject)
    {
        _timerPanelObject = timerPanelObject;
        _interactInvisibleButton = null;

        _buttonImage.color = _buttonStandartColot;
        _resourceImage.gameObject.SetActive(true);
        _resourceImage.sprite = timerPanelObject.GetPanelIcon();
        _timerTMPro.text = "";
        _countTMPro.text = timerPanelObject.GetInitializeLabel();
        _timerFillImage.fillAmount = 0;
        _button.enabled = false;
        _rectTransform.localScale = Vector2.one;
    }

    private void Initialize(IInteractPanelObject interactPanelObject)
    {
        _timerPanelObject = null;
        _customInteractPanel = null;
        _interactInvisibleButton = null;

        _buttonImage.color = _buttonStandartColot;
        _timerFillImage.fillAmount = 0;
        _resourceImage.gameObject.SetActive(true);
        _resourceImage.sprite = interactPanelObject.GetPanelIcon();
        _timerTMPro.text = "";
        _countTMPro.text = "";
        _button.enabled = true;
        _button.SetOnClick(() => interactPanelObject.Interact());
        _rectTransform.localScale = Vector2.one;
    }

    private void Initialize(ICustomInteractPanel customInteractPanel)
    {
        _timerPanelObject = null;
        _interactInvisibleButton = null;
        _customInteractPanel = customInteractPanel;

        _buttonImage.color = _buttonStandartColot;
        _timerPanelObject = null;
        _timerFillImage.fillAmount = 0;
        _resourceImage.gameObject.SetActive(true);
        _resourceImage.sprite = customInteractPanel.GetPanelIcon();
        _timerTMPro.text = "";
        _countTMPro.text = customInteractPanel.GetLabel();
        _button.enabled = true;
        _button.SetOnClick(() => customInteractPanel.Interact());
        _rectTransform.localScale = Vector2.one;
    }

    private void Initialize(IInteractInvisibleButton interactInvisibleButton)
    {
        _timerPanelObject = null;
        _customInteractPanel = null;
        _timerPanelObject = null;
        _interactInvisibleButton = interactInvisibleButton;
        _buttonImage.color = Color.clear;
        _timerFillImage.fillAmount = 0;
        _resourceImage.gameObject.SetActive(false);
        _timerTMPro.text = "";
        _countTMPro.text = "";
        _button.enabled = true;
        _button.SetOnClick(() => _uiManager.ObjectSelectedPanel.Show(interactInvisibleButton));
        UpdateSize();
        _cameraManager.ZoomChanged += UpdateSize;
    }

    private void Update()
    {
        if (_timerPanelObject != null)
            UpdateTimer();
        if (_customInteractPanel != null)
            UpdateLabel();
    }

    private void UpdateTimer()
    {
        if (!_timerPanelObject.IsNeedToUpdate())
            return;

        _timerPanelObject.GetUpdateValue(out float progress, out string remainingTime);
        _timerFillImage.fillAmount = progress;
        _timerTMPro.text = remainingTime;
    }

    private void UpdateSize()
    {
        float zoomFactor = _cameraManager.GetCurrentZoonFactor();
        Vector3 canvasScale = _uiManager.CanvasUiRectTr.localScale;
        Vector2 buttonSize = _interactInvisibleButton.GetButtonSize();

        _rectTransform.localScale = buttonSize * canvasScale * zoomFactor;
    }

    private void UpdateLabel()
    {
        if (!_customInteractPanel.IsNeedToUpdate())
            return;

        _countTMPro.text = _customInteractPanel.GetLabel();
    }
}
