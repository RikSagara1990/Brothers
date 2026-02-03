using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class CostPanel : MonoBehaviour
{
    public Button Button;
    public Image Icon;
    public LocalizeText Name;
    public LocalizeText Description;
    public List<ImageWithText> Resources;
    public LocalizeText Time;
    public GameObject LockParent;
    public List<LocalizeText> LocksNames;
    public List<TextMeshProUGUI> LocksLevels;

    private PlayerData _playerData;
    private UIManager _uiManager;

    [Inject]
    public void Construct(PlayerData playerData, UIManager uiManager)
    {
        _playerData = playerData;
        _uiManager = uiManager;
    }

    public void Initialize(IPurchasePanelObject costPanelObject, UIManager uiManager, UnityEngine.Events.UnityAction clickAction)
    {
        Icon.sprite = costPanelObject.GetPurchaseIcon();
        Name.SetUid(costPanelObject.GetPurchaseNameUid());
        if (Description != null)
            Description.SetUid(costPanelObject.GetPurchaseDescriptionUid());
        if (costPanelObject.IsAvailablePurchase())
        {
            Dictionary<ResourcesEnum, int> cost = costPanelObject.GetPurchaseCost();
            if (_playerData.IsHaveResource(cost))
            {
                LockParent.SetActive(false);
            }
            else
            {
                LockParent.SetActive(true);
                LockParent.transform.SetSiblingIndex(Name.transform.GetSiblingIndex() + 1);
            }

            int indexSetedResources = 0;
            foreach (KeyValuePair<ResourcesEnum, int> costItem in cost)
            {
                if (costItem.Key == ResourcesEnum.seconds)
                    continue;

                ImageWithText resourcePanel = Resources[indexSetedResources];
                resourcePanel.SetActive(true);
                resourcePanel.Image.sprite = uiManager.GetResourceSprite(costItem.Key);
                resourcePanel.Text.text = costItem.Value.ToCompactString();
                resourcePanel.Text.color = _playerData.IsHaveResource(costItem.Key, costItem.Value) ? _uiManager.textColorNormal : _uiManager.textColorWarning;
                indexSetedResources++;
            }
            for (int i = indexSetedResources; i < Resources.Count; i++)
                Resources[i].SetActive(false);

            if (cost.ContainsKey(ResourcesEnum.seconds))
            {
                int timeCostInSecond = cost[ResourcesEnum.seconds];
                Time.SetUid($"#Time {timeCostInSecond.ToTimeString()}");
            }
            else
            {
                Time.SetUid("");
            }
            Button.interactable = true;
            Button.SetOnClick(clickAction);
        }
        else
        {
            LockParent.transform.SetAsLastSibling();
            LockParent.SetActive(true);
            Button.interactable = false;
        }
    }
}
