using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectPanel : MonoBehaviour
{
    [SerializeField] private Image _timerFillImage;
    [SerializeField] private Image _resourceImage;
    [SerializeField] private TextMeshProUGUI _timerTMPro;
    [SerializeField] private TextMeshProUGUI _countTMPro;
    [SerializeField] private Button _button;
    [SerializeField] private GameObject _buttonIconInteract;

    private ITimerPanelObject _timerPanelObject;
    private ICustomInteractPanel _customInteractPanel;

    public void Initialize(IPanelObject panelObject)
    {
        if (panelObject is ITimerPanelObject timerPanelObject)
            Initialize(timerPanelObject);
        else if (panelObject is ICustomInteractPanel customInteractPanel)
            Initialize(customInteractPanel);
        else if (panelObject is IInteractPanelObject interactPanelObject)
            Initialize(interactPanelObject);
    }

    private void Initialize(ITimerPanelObject timerPanelObject)
    {

        _timerPanelObject = timerPanelObject;

        _timerPanelObject.GetInitializeValue(out Sprite icon, out string countStr);
        _resourceImage.gameObject.SetActive(true);
        _resourceImage.sprite = icon;
        _timerTMPro.text = "";
        _countTMPro.text = countStr;
        _timerFillImage.fillAmount = 0;
        _buttonIconInteract.SetActive(false);
        _button.enabled = false;
    }

    private void Initialize(IInteractPanelObject timerPanelObject)
    {
        _timerPanelObject = null;
        _customInteractPanel = null;

        _timerFillImage.fillAmount = 0;
        _resourceImage.gameObject.SetActive(false);
        _timerTMPro.text = "";
        _countTMPro.text = "";
        _buttonIconInteract.SetActive(true);
        _button.enabled = true;
        _button.SetOnClick(() => timerPanelObject.Interact());
    }

    private void Initialize(ICustomInteractPanel customInteractPanel)
    {
        _timerPanelObject = null;
        _customInteractPanel = customInteractPanel;

        _timerPanelObject = null;
        _timerFillImage.fillAmount = 0;
        _resourceImage.gameObject.SetActive(true);
        _resourceImage.sprite = customInteractPanel.GetIcon();
        _timerTMPro.text = "";
        _countTMPro.text = customInteractPanel.GetLabel();
        _buttonIconInteract.SetActive(false);
        _button.enabled = true;
        _button.SetOnClick(() => customInteractPanel.Interact());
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

    private void UpdateLabel()
    {
        if (!_customInteractPanel.IsNeedToUpdate())
            return;

        _countTMPro.text = _customInteractPanel.GetLabel();
    }
}
