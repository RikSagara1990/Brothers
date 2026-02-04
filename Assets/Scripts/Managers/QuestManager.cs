using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class QuestManager : MonoBehaviour
{
    public List<Quest> currentQuests = new();
    public Action<Quest> UpdateFirstQuestEvent;
    private int currentQuestIndex = 0;

    private WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private PlayerData _playerData;
    private QuestPanel _questPanel;

    [Inject]
    public void Construct(WorldObjectRegistrationManager wordObjectRegistrationManager, PlayerData playerData)
    {
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _playerData = playerData;
        SetCurrentQuests();
    }

    private void OnEnable()
    {
        if (currentQuests.Count == 0)
            SetCurrentQuests();
    }

    private void SetCurrentQuests()
    {
        //yield return new WaitWhile(() => !_wordObjectRegistrationManager.IsInitialized());
        currentQuests.Clear();
        List<QuestModel> quests = GameModelManager.GetAllModels<QuestModel>();

        int maxIndex = 7 - currentQuestIndex % 7;
        for (int i = 0; i < 11; i++)
        {
            QuestModel questModel = GameModelManager.GetModel<QuestModel>("Quest" + (i + currentQuestIndex));
            if (questModel != null)
            {
                Quest quest = new Quest(this, questModel, _wordObjectRegistrationManager, _playerData);
                if (quest.IsCompleted())
                {
                    currentQuests.Insert(0, quest);
                    UpdateFirstQuestEvent?.Invoke(quest);
                }

                else
                {
                    currentQuests.Add(quest);
                }
            }
            else
            {
                break;
            }
        }
        UpdateFirstQuestEvent?.Invoke(currentQuests[0]);
    }

    public void UpdateQuestQueue(Quest quest)
    {
        if (quest.IsCompleted())
        {
            currentQuests.Remove(quest);
            currentQuests.Insert(0, quest);
            UpdateFirstQuestEvent?.Invoke(quest);
        }
        else if (quest.IsTakeAward())
        {
            bool isFirstQuest = currentQuests.IndexOf(quest) == 0;
            currentQuests.Remove(quest);
            currentQuests.Add(quest);
            if (isFirstQuest)
                UpdateFirstQuestEvent?.Invoke(quest);
        }
    }
}
