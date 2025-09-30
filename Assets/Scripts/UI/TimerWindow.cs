using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TimerWindow : MonoBehaviour
{
    [SerializeField] private Image _timerFillImage;
    [SerializeField] private Image _resourceImage;
    [SerializeField] private TextMeshProUGUI _timerTMPro;
    [SerializeField] private TextMeshProUGUI _countTMPro;

    private ITimerPanelObject _timerPanelObject;

    public void Initialize(IPanelObject panelObject)
    {
        if (panelObject is ITimerPanelObject timerPanelObject)
            Initialize(timerPanelObject);
    }

    private void Initialize(ITimerPanelObject timerPanelObject)
    {
        _timerPanelObject = timerPanelObject;
        _timerPanelObject.GetInitializeValue(out Sprite icon, out string countStr);
        _resourceImage.sprite = icon;
        _timerTMPro.text = "";
        _countTMPro.text = countStr;
        _timerFillImage.fillAmount = 0;
    }

    private void Update()
    {
        UpdateTimer();
    }

    private void UpdateTimer()
    {
        if (!_timerPanelObject.IsNeedToUpdate())
            return;

        _timerPanelObject.GetUpdateValue(out float progress, out string remainingTime);
        _timerFillImage.fillAmount = progress;
        _timerTMPro.text = remainingTime;
    }
}
