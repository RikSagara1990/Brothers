using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuilldingPanel : MonoBehaviour
{
    #region CustomClass
    [Serializable]
    public class BuildingButton : Button
    {
        public Button Button;
        public Image Icon;
        public TextMeshProUGUI Name;
        public TextMeshProUGUI Description;
        public List<ImageWithText> Resources;
        public TextMeshProUGUI Time;

        public void Initialize(BuildingController buildingController, UIManager uiManager, BuilldingPanel builldingPanel)
        {
            Icon.sprite = buildingController.GetMainSprite;
            bool isHaveBuilding = buildingController.GetCurrentLevel > 0;
            if (isHaveBuilding)
                Name.text = buildingController.UID;
            else
                Name.text = $"{buildingController.UID} Lv{buildingController.GetCurrentLevel + 1}" ;
            Description.text = "";
            SerializedDictionary<ResourcesEnum, int> cost = buildingController.Cost;
            for (int i = 0; i < Resources.Count; i++)
            {
                bool active = i < cost.Count;
                Resources[i].SetActive(active);
                if (active)
                {
                    Resources[i].Image.sprite = uiManager.GetResourceSprite(cost[i].Key);
                    Resources[i].Text.text = cost[i].Value.ToCompactString();
                }
            }
            Time.text = buildingController.BuildingTimeByMinutes.ToCompactString();

            this.SetOnClick(() => builldingPanel.ShowConfirmationPanel(buildingController));
        }
    }

    [Serializable]
    public class BuildingTypeButton : Button
    {
        public BuildingType BuildingType;
        public Image Icon;

        public void Initialize(BuilldingPanel builldingPanel)
        {
            this.SetOnClick(() => builldingPanel.Show(this.BuildingType));
        }
    }
    #endregion
    [SerializeField] GameObject __buildingButtonsPanel;
    [SerializeField] List<BuildingButton> _buildingButtons = new();
    [SerializeField] Scrollbar _scrollbar;
    [SerializeField] Button _closeButton;
    [SerializeField] List<BuildingTypeButton> _buildingTypeButtons = new();
    [SerializeField] GameObject _confirmationPanel;
    [SerializeField] Button __confirmationPanelAcceptButton, __confirmationPanelCancelButton;

    private PlayerData _playerData;
    private TaskManager _taskManager;
    private UIManager _uiManager;

    private bool _isInitialized;

    [Inject]
    public void Construct(PlayerData playerData, TaskManager taskManager, UIManager uiManager)
    {
        _playerData = playerData;
        _taskManager = taskManager;
        _uiManager = uiManager;
    }

    public void Show(BuildingType buildingType = BuildingType.Resource)
    {
        Initialize();
        gameObject.SetActive(true);
        _confirmationPanel.SetActive(false);
        List<BuildingController> buildingControllers = _playerData.GetUnbuiltBuildings(buildingType);
        ShowTypeButton(buildingType);
        List<BuildingButton> buildingButtons = Extensions.AdjustObjectCount(_buildingButtons, buildingControllers.Count);
    }

    private void Initialize()
    {
        if (_isInitialized)
            return;

        foreach (BuildingTypeButton buildingTypeButton in _buildingTypeButtons)
            buildingTypeButton.Initialize(this);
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

    }
}
