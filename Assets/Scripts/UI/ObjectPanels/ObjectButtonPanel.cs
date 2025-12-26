using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectButtonPanel : ObjectPanelBase<IInteractPanelObject>
{
    [SerializeField] private Image _resourceImage;
    [SerializeField] private Button _button;
    public override PanelType GetPanelType() => PanelType.ButtonPanel;
    public override void Initialize(IInteractPanelObject panelObject)
    {
        _resourceImage.gameObject.SetActive(true);
        _resourceImage.sprite = panelObject.GetPanelIcon();
        _button.enabled = true;
        _button.SetOnClick(() => panelObject.Interact());
    }
}
