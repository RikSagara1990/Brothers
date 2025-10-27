using System.Collections.Generic;
using System.Linq;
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
        Description.SetUid(costPanelObject.GetPurchaseDescriptionUid());
        Dictionary<ResourcesEnum, int> cost = costPanelObject.GetPurchaseCost();
        int indexSetedResources = 0;
        foreach (KeyValuePair<ResourcesEnum, int> costItem in cost)
        {
            if (costItem.Key == ResourcesEnum.seconds)
                continue;

            ImageWithText resourcePanel = Resources[indexSetedResources];
            resourcePanel.SetActive(true);
            resourcePanel.Image.sprite = uiManager.GetResourceSprite(costItem.Key);
            resourcePanel.Text.text = costItem.Value.ToCompactString();
            resourcePanel.Text.color = _playerData.IsHaveResource(costItem.Key, costItem.Value) ? Color.white : Color.red;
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

        Button.SetOnClick(clickAction);
    }
}
