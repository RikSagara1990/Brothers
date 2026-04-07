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
    public Image LockParent;
    public GameObject LockIcon;
    public List<LocalizeText> LocksNames;
    public List<TextMeshProUGUI> LocksLevels;
    public RectTransform RectTransform;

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

        List<KeyValuePair<IPurchasePanelObject, int>> lockRequirements = costPanelObject.GetLockNameRequirements();

        if (lockRequirements == null || lockRequirements.Count == 0)
        {
            LockIcon.SetActive(false);
            Dictionary<ResourcesEnum, int> cost = costPanelObject.GetPurchaseCost();
            if (_playerData.IsHaveResource(cost))
            {
                LockParent.gameObject.SetActive(false);
                Button.interactable = true;
            }
            else
            {
                LockParent.gameObject.SetActive(true);
                LockParent.ChangeImageAlpha(0.8f);
                LockParent.transform.SetSiblingIndex(Name.transform.GetSiblingIndex() + 1);

                Button.interactable = false;

                for (int i = 0; i < LocksNames.Count; i++)
                    LocksNames[i].transform.parent.gameObject.SetActive(false);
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
                resourcePanel.Text.color = _playerData.IsHaveResource(costItem.Key, costItem.Value) ? _uiManager.textColorNormalWhite : _uiManager.textColorWarning;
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
        else
        {
            LockIcon.SetActive(true);
            LockParent.transform.SetAsLastSibling();
            LockParent.gameObject.SetActive(true);

            LockParent.ChangeImageAlpha(1f);
            Button.interactable = false;

            for (int i = 0; i < LocksNames.Count; i++)
            {
                if (i >= lockRequirements.Count)
                {
                    LocksNames[i].transform.parent.gameObject.SetActive(false);
                }
                else
                {
                    LocksNames[i].transform.parent.gameObject.SetActive(true);
                    LocksNames[i].SetUid(lockRequirements[i].Key.GetPurchaseNameUid());
                    LocksLevels[i].text = lockRequirements[i].Value.ToString();
                }
            }
        }
    }
}
