using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Zenject;

public class QuestManager : IInitializeObject
{
    public List<Quest> currentQuests = new();
    public Action<Quest> UpdateFirstQuestEvent;

    private DiContainer _container;
    private int currentQuestIndex = 0;
    private PlayerData _playerData;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(
        DiContainer container,
        PlayerData playerData,
        WorldObjectRegistrationManager worldObjectRegistrationManager

    ){
        _container = container;
        _playerData = playerData;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        Initialize().Forget();
    }

    public async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_playerData.IsLoadedData);
        await UniTask.WaitWhile(() => !_worldObjectRegistrationManager.IsInitialized);
        SetCurrentQuests();
    }

    private void SetCurrentQuests()
    {
        currentQuests.Clear();
        List<QuestModel> quests = GameModelManager.GetAllModels<QuestModel>();

        int maxIndex = 7 - currentQuestIndex % 7;
        for (int i = 0; i < GameModelManager.GetModelCount<QuestModel>(); i++)
        {
            QuestModel questModel = GameModelManager.GetModel<QuestModel>("Quest" + (i + currentQuestIndex));
            if (questModel != null)
            {
                Quest quest;
                switch (questModel.QuestType)
                {
                    case QuestType.ResourceSpawn:
                        quest = _container.Instantiate<ResourceQuest>(new object[] { questModel }); ;
                        break;

                    case QuestType.Building:
                        quest = _container.Instantiate<BuildingQuest>(new object[] { questModel });
                        break;

                    default:
                        continue;
                }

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
        if (quest.IsCompleted() && !quest.IsTakeAward())
        {
            currentQuests.Remove(quest);
            currentQuests.Insert(0, quest);
            UpdateFirstQuestEvent?.Invoke(quest);
        }
        else if (quest.IsCompleted() && quest.IsTakeAward())
        {
            bool isFirstQuest = currentQuests.IndexOf(quest) == 0;
            currentQuests.Remove(quest);
            currentQuests.Add(quest);
            if (isFirstQuest)
                UpdateFirstQuestEvent?.Invoke(currentQuests[0]);
        }
    }
}
