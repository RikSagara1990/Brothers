using System;
using System.Collections.Generic;
using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class QuestsPanel : MonoBehaviour
{
    [Serializable]
    public class QuestButton
    {
        public Button Button;
        public LocalizeText Name;
        public List<ImageWithText> Resources;
        public Image Icon;
    }
    [SerializeField] List<QuestButton> _questButtons = new();
    [SerializeField] private Color _questTextComplitedColor;
    [SerializeField] private Color _questTextNormalColor;
    [SerializeField] private Color _questTextFinishedColor;
    [SerializeField] private Color _questIconComplitedColor;
    [SerializeField] private Button _closeButton;
    private UIManager _uiManager;
    private QuestManager _questManager;



    [Inject]
    public void Construct(UIManager uiManager, QuestManager questManager)
    {
        _uiManager = uiManager;
        _questManager = questManager;
    }
    public void Show()
    {
        gameObject.SetActive(true);
        _uiManager.SetOpenedPanel(transform);
        List<Quest> currentQuests = _questManager.currentQuests;
        for (int i = 0; i < _questButtons.Count; i++)
        {

            if (i >= currentQuests.Count)
                UpdateQuestButton(_questButtons[i], null);
            else
                UpdateQuestButton(_questButtons[i], currentQuests[i]);
        }

        _closeButton.SetOnClick(Close);
    }

    public void UpdateQuestButton(QuestButton questButton, Quest quest)
    {
        if (quest == null)
        {
            questButton.Button.gameObject.SetActive(false);
            return;
        }

        questButton.Button.gameObject.SetActive(true);
        QuestModel questModel = quest.QuestModel;
        questButton.Name.SetUid(questModel.UidText);
        if (quest.IsTakeAward())
        {
            questButton.Name.SetColor(_questTextFinishedColor);
            questButton.Icon.color = _questIconComplitedColor;
            questButton.Button.interactable = false;
        }
        else if (quest.IsCompleted())
        {
            questButton.Name.SetColor(_questTextComplitedColor);
            questButton.Icon.color = Color.white;
            questButton.Button.interactable = true;
            questButton.Button.SetOnClick(() =>
            {
                quest.TakeAward();
                UpdateQuestButton(questButton, quest);
            });
        }
        else
        {
            questButton.Button.interactable = false;
            questButton.Name.SetColor(_questTextNormalColor);
            questButton.Icon.color = Color.white;
        }
        Dictionary<ResourcesEnum, int> award = questModel.Award;
        List<ResourcesEnum> awardKeys = new(award.Keys);
        for (int j = 0; j < questButton.Resources.Count; j++)
        {
            if (j >= award.Count)
            {
                questButton.Resources[j].SetActive(false);
                continue;
            }

            questButton.Resources[j].SetActive(true);
            questButton.Resources[j].Image.sprite = _uiManager.GetResourceSprite(awardKeys[j]);
            questButton.Resources[j].Text.text = award[awardKeys[j]].ToString();
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
