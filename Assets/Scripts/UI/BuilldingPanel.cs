using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuilldingPanel : MonoBehaviour
{
    #region CustomClass
    public class BuildingTypeButton
    {
        public Button Button;
        public BuildingType BuildingType;
        public Image Icon;

        public void Initialize(BuilldingPanel builldingPanel)
        {
            Button.SetOnClick(() => builldingPanel.Show(BuildingType));
        }
    }
    #endregion
    [SerializeField] GameObject __buildingButtonsPanel;
    [SerializeField] List<CostWithImageButton> _buildingButtons = new();
    [SerializeField] Scrollbar _scrollbar;
    [SerializeField] Button _closeButton;
    [SerializeField] List<BuildingTypeButton> _buildingTypeButtons = new();
    [SerializeField] GameObject _confirmationPanel;
    [SerializeField] Button __confirmationPanelAcceptButton, __confirmationPanelCancelButton;

    private SettlementController _settlementController;
    private TaskManager _taskManager;
    private UIManager _uiManager;

    private bool _isInitialized;

    [Inject]
    public void Construct(SettlementController settlementController, TaskManager taskManager, UIManager uiManager)
    {
        _settlementController = settlementController;
        _taskManager = taskManager;
        _uiManager = uiManager;
    }

    public void Show(BuildingType buildingType = BuildingType.Resource)
    {
        Initialize();
        gameObject.SetActive(true);
        _confirmationPanel.SetActive(false);
        List<BuildingController> buildingControllers = _settlementController.GetUnbuiltBuildings(buildingType);
        ShowTypeButton(buildingType);
        List<CostWithImageButton> buildingButtons = Extensions.SetObjectCount(_buildingButtons, buildingControllers.Count);
        for (int i = 0; i < buildingButtons.Count; i++)
        {
            buildingButtons[i].Initialize(buildingControllers[i], _uiManager, ()=> ShowConfirmationPanel(buildingControllers[i]));
        }
    }

    private void Initialize()
    {
        if (_isInitialized)
            return;

        foreach (BuildingTypeButton buildingTypeButton in _buildingTypeButtons)
            buildingTypeButton.Initialize(this);

        _closeButton.SetOnClick(Close);
    }



    private void ShowTypeButton(BuildingType buildingType)
    {
        __buildingButtonsPanel.SetActive(true);
        foreach (BuildingTypeButton buildingTypeButton in _buildingTypeButtons)
        {
            Color color = buildingTypeButton.Icon.color;
            color.a = buildingTypeButton.BuildingType == buildingType ? 1 : 0.3f;
        }
    }

    private void ShowConfirmationPanel(BuildingController buildingController)
    {
        __buildingButtonsPanel.SetActive(false);
        _confirmationPanel.SetActive(true);
        buildingController.ShowPreview();
        __confirmationPanelAcceptButton.SetOnClick(() =>
        {
            HideConfirmationPanel();
            buildingController.HidePriview();
            buildingController.StartUpdate();
            Close();
        });

        __confirmationPanelCancelButton.SetOnClick(() =>
        {
            buildingController.HidePriview();
            HideConfirmationPanel();
            __buildingButtonsPanel.SetActive(true);
        });
    }

    private void HideConfirmationPanel()
    {
        _confirmationPanel.SetActive(false);
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
