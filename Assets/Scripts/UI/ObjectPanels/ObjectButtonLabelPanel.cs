using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectButtonLabelPanel : ObjectPanelBase<ICustomInteractPanel>
{
    [SerializeField] private Image _resourceImage;
    [SerializeField] private TextMeshProUGUI _countTMPro;
    [SerializeField] private Button _button;
    public override PanelType GetPanelType() => PanelType.ButtonLabelPanel;
    private ICustomInteractPanel _customInteractPanel;
    public override void Initialize(ICustomInteractPanel panelObject)
    {
        _customInteractPanel = panelObject;
        _resourceImage.sprite = panelObject.GetPanelIcon();
        _countTMPro.text = panelObject.GetLabel();
        _button.SetOnClick(() => panelObject.Interact());
    }

    private void Update()
    {
        if (_customInteractPanel != null)
            UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (!_customInteractPanel.IsNeedToUpdate())
            return;

        _countTMPro.text = _customInteractPanel.GetLabel();
    }
}
