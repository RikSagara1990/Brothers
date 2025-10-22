using System.Collections.Generic;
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
        SerializedDictionary<ResourcesEnum, int> cost = costPanelObject.GetPurchaseCost();
        for (int i = 0; i < Resources.Count; i++)
        {
            bool active = i < cost.Count && cost[i].Key != ResourcesEnum.seconds;
            Resources[i].SetActive(active);
            if (active)
            {
                Resources[i].Image.sprite = uiManager.GetResourceSprite(cost[i].Key);
                Resources[i].Text.text = cost[i].Value.ToCompactString();
                Resources[i].Text.color = _playerData.IsHaveResource(cost[i].Key, cost[i].Value) ? Color.white : Color.red;
            }
        }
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
