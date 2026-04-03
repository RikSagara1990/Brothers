using System.Collections.Generic;
using GoldenBoy.Extension;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;


public class SquadWorldPanel : WorldPanel
{
    public override WorldPanelType GetTypePanel() => WorldPanelType.Squad;

    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _healthPanel;
    [SerializeField] private float _healthPositionOffset;
    [SerializeField] private Image _health;
    [SerializeField] private List<Image> _icons;
    [SerializeField] private Button _startBattleButton;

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
        _button.SetOnClick(() =>
        {
            if (squadPanel.IsNeedShowPanel())
                _uiManager.ObjectSelectedPanel.Show(squadPanel);
        });

        UpdateSize();
        if (_squadPanel.IsShowHealthPanel())
            ShowHealthPanel();
        else
            HideHealthPanel();
        _cameraManager.ZoomChanged += UpdateSize;
        squadPanel.StartBattleEvent += () =>
        {
            if (_squadPanel.IsShowHealthPanel())
                ShowHealthPanel();      
        };
        squadPanel.FinishBattleEvent += HideHealthPanel;
    }

    // private void ShowBattleButton()
    // {
    //     _startBattleButton.gameObject.SetActive(true);
    //     _startBattleButton.onClick.RemoveAllListeners();
    //     _startBattleButton.onClick.AddListener(() =>
    //     {
    //         _squadPanel.StartBattleEvent?.Invoke();
    //         _startBattleButton.gameObject.SetActive(false);
    //     });
    // }

    private void ShowHealthPanel()
    {
        _healthPanel.transform.position = Camera.main.WorldToScreenPoint(_squadPanel.GetHealthPanelPosition());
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

    protected override void UpdateSize()
    {
        base.UpdateSize();

        Vector2 parentScale = _rectTransform.localScale;
        _healthPanel.localScale = new Vector2(1 / parentScale.x, 1 / parentScale.y);
    }
}
