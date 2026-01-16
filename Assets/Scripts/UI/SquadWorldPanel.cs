using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;


public class SquadWorldPanel : WorldPanel
{
    public override WorldPanelType GetTypePanel() => WorldPanelType.Squad;

    [SerializeField] private Button _button;
    [SerializeField] private GameObject _healthPanel;
    [SerializeField] private float _healthPositionOffset;
    [SerializeField] private Image _health;
    [SerializeField] private List<Image> _icons;

    private ISquadPanel _squadPanel;

    public override void Initialize(IPanelObject panelObject)
    {
        if (panelObject is ISquadPanel squadPanel)
            Initialize(squadPanel);
    }

    private void Initialize(ISquadPanel squadPanel)
    {
        _squadPanel = squadPanel;
        _interactInvisibleButton = squadPanel;
        _button.SetOnClick(() => _uiManager.ObjectSelectedPanel.Show(squadPanel));
        UpdateSize();
        HideHealthPanel();
        _cameraManager.ZoomChanged += UpdateSize;
        squadPanel.StartBattleEvent += ShowHealthPanel;
        squadPanel.FinishBattleEvent += HideHealthPanel;
    }

    private void ShowHealthPanel()
    {
        Transform squadTransform = _squadPanel.GetSquadTransform();
        Vector3 healthWorldPos = squadTransform.position - squadTransform.forward * _healthPositionOffset;
        _healthPanel.transform.position = Camera.main.WorldToScreenPoint(healthWorldPos);
        _healthPanel.gameObject.SetActive(true);
        List<Sprite> icons = _squadPanel.GetSquadIcon();
        for (int i = 0; i < icons.Count; i++)
        {
            if (icons[i] != null)
            {
                _icons[i].gameObject.SetActive(true);
                _icons[i].sprite = icons[i];
            }
            else
            {
                _icons[i].gameObject.SetActive(false);
            }
        }
        UpdateHealth();
        _squadPanel.ChangeHealthEvent += UpdateHealth;
    }

    private void UpdateHealth()
    {
        _health.fillAmount = _squadPanel.GetHealthPercent();
    }

    private void HideHealthPanel()
    {
        _healthPanel.gameObject.SetActive(false);
        _squadPanel.ChangeHealthEvent -= UpdateHealth;
    }
}
