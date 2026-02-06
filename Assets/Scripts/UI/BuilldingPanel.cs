using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuilldingPanel : MonoBehaviour
{
    #region CustomClass
    [Serializable]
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
    [SerializeField] List<CostPanel> _buildingButtons = new();
    [SerializeField] Scrollbar _scrollbar;
    [SerializeField] Button _closeButton;
    [SerializeField] List<BuildingTypeButton> _buildingTypeButtons = new();
    [SerializeField] GameObject _confirmationPanel;
    [SerializeField] Button __confirmationPanelAcceptButton, __confirmationPanelCancelButton;
    [SerializeField] HorizontalLayoutGroup _layoutGroup;

    private SettlementController _settlementController;
    private TaskManager _taskManager;
    private UIManager _uiManager;
    private PlayerData _playerData;

    private bool _isInitialized = false;

    [Inject]
    public void Construct(SettlementController settlementController, TaskManager taskManager, UIManager uiManager, PlayerData playerData)
    {
        _settlementController = settlementController;
        _taskManager = taskManager;
        _uiManager = uiManager;
        _playerData = playerData;
    }

    public void Show(BuildingType buildingType = BuildingType.Resource, BuildingController selectedBuildingController = null)
    {
        Initialize();
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _confirmationPanel.SetActive(false);
        List<BuildingController> buildingControllers = _settlementController.GetUnbuiltBuildings(buildingType);
        ShowTypeButton(buildingType);
        List<CostPanel> buildingButtons = Extensions.AdjustObjectCount(_buildingButtons, buildingControllers.Count);
        for (int i = 0; i < buildingControllers.Count; i++)
        {
            BuildingController buildingController = buildingControllers[i];
            buildingButtons[i].Initialize(buildingController, _uiManager, () => ShowConfirmationPanel(buildingController));
        }

        if (selectedBuildingController)
        {
            int indexButton = buildingControllers.IndexOf(selectedBuildingController);
            if (indexButton != -1)
            {
                _layoutGroup.CalculateLayoutInputHorizontal();
                _layoutGroup.SetLayoutHorizontal();
                CostPanel targetPanel = buildingButtons[indexButton];
                Vector3 panelPos = targetPanel.transform.position;
                panelPos.y += targetPanel.RectTransform.rect.height * 0.5f * _uiManager.CanvasUiRectTr.localScale.y;
                _uiManager.Hint.Show(panelPos);
            }
        }
    }

    private void Initialize()
    {
        if (_isInitialized)
            return;

        foreach (BuildingTypeButton buildingTypeButton in _buildingTypeButtons)
            buildingTypeButton.Initialize(this);

        _closeButton.SetOnClick(Close);
        _isInitialized = true;
    }

    private void ShowTypeButton(BuildingType buildingType)
    {
        __buildingButtonsPanel.SetActive(true);
        foreach (BuildingTypeButton buildingTypeButton in _buildingTypeButtons)
        {
            Color color = buildingTypeButton.Icon.color;
            color.a = buildingTypeButton.BuildingType == buildingType ? 1 : 0f;
            buildingTypeButton.Icon.color = color;
        }
    }

    private void ShowConfirmationPanel(BuildingController buildingController)
    {
        Dictionary<ResourcesEnum, int> cost = buildingController.GetPurchaseCost();
        if (!_playerData.IsHaveResource(cost))
            return;

        __buildingButtonsPanel.SetActive(false);
        _confirmationPanel.SetActive(true);
        buildingController.ShowPreview();
        __confirmationPanelAcceptButton.SetOnClick(() =>
        {
            HideConfirmationPanel();
            ITask task = _taskManager.CreateBuildingTask(buildingController, buildingController.GetCurrentLevel + 1);
            buildingController.HidePriview();
            if (task != null)
            {
                _playerData.RemoveResource(cost);
                buildingController.SetTask(task);
            }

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
        _uiManager.ClosePanel(transform);
    }
}
