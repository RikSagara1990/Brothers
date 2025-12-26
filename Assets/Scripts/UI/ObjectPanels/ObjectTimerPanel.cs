using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectTimerPanel : ObjectPanelBase<ITimerPanelObject>
{
    [SerializeField] private Image _timerFillImage;
    [SerializeField] private Image _resourceImage;
    [SerializeField] private TextMeshProUGUI _timerTMPro;
    [SerializeField] private TextMeshProUGUI _countTMPro;
    public override PanelType GetPanelType() => PanelType.TimerPanel;
    private ITimerPanelObject _timerPanelObject;
    public override void Initialize(ITimerPanelObject panelObject)
    {
        _timerPanelObject = panelObject;
        _resourceImage.sprite = _timerPanelObject.GetPanelIcon();
        _countTMPro.text = _timerPanelObject.GetInitializeLabel();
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
