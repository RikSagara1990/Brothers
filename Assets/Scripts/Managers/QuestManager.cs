using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using Zenject;

public class QuestManager : IInitializeObject, ISendDataObject, ILoadingDataObject
{
    public List<Quest> currentQuests = new();
    public Action<Quest> UpdateFirstQuestEvent;
    public string UID => "QuestManager";
    private const int MaxQuestCount = 7;
    private DiContainer _container;
    private int _lastQuestFinishedIndex = -1;
    private PlayerData _playerData;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private HashSet<string> _finishedQuestsList = new();

    [Inject]
    public void Construct(
        DiContainer container,
        PlayerData playerData,
        WorldObjectRegistrationManager worldObjectRegistrationManager
    )
    {
        _container = container;
        _playerData = playerData;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
    }

    public async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_playerData.IsLoadedData);
        await UniTask.WaitWhile(() => !_worldObjectRegistrationManager.IsInitialized);
    }

    private void SetCurrentQuests()
    {
        currentQuests.Clear();
        List<QuestModel> quests = GameModelManager.GetAllModels<QuestModel>();

        for (int i = _lastQuestFinishedIndex + 1; i < GameModelManager.GetModelCount<QuestModel>(); i++)
        {
            if (currentQuests.Count >= MaxQuestCount)
                break;

            QuestModel questModel = GameModelManager.GetModel<QuestModel>("Quest" + i);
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

                if (quest.IsCompleted() && currentQuests.IndexOf(quest) != 0)
                {
                    currentQuests.Remove(quest);
                    currentQuests.Insert(0, quest);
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
            SetQuestInEndList(quest);
            _finishedQuestsList.Add(quest.UID);
            if (_finishedQuestsList.Count >= MaxQuestCount)
            {
                _finishedQuestsList.Clear();
                SetCurrentQuests();
            }
            SendData();
        }
    }

    private void SetQuestInEndList(Quest quest)
    {
        bool isFirstQuest = currentQuests.IndexOf(quest) == 0;
        currentQuests.Remove(quest);
        currentQuests.Add(quest);
        if (isFirstQuest)
            UpdateFirstQuestEvent?.Invoke(currentQuests[0]);
    }

    #region ISendDataObject
    public void SendData()
    {
        JObject deltaData = new JObject();

        deltaData["startIndex"] = _lastQuestFinishedIndex;
        JArray finishedQuestAray = new JArray(_finishedQuestsList);
        deltaData["finished"] = finishedQuestAray;

        if (deltaData.HasValues)
            _playerData.SendData(this, deltaData);
    }

    public SendDataKey GetDataKey() => SendDataKey.none;
    #endregion ISendDataObject
    #region ILoadingDataObject

    public void LoadData(JObject data)
    {
        FileLogger.Log("Loading quests");
        if (data == null)
        {
            SetCurrentQuests();
            FileLogger.Log("Loaded quests");
            return;
        }

        _lastQuestFinishedIndex = data["startIndex"].Value<int>();
        SetCurrentQuests();
        JArray finishedQuestAray = data["finished"].Value<JArray>();
        _finishedQuestsList = finishedQuestAray.ToObject<HashSet<string>>();
        for (int i = currentQuests.Count - 1; i > -1; i--)
        {
            Quest quest = currentQuests[i];
            if (_finishedQuestsList.Contains(quest.UID))
            {
                quest.SetFinished();
                SetQuestInEndList(quest);
            }
        }
        FileLogger.Log("Loaded quests");
    }

    #endregion ILoadingDataObject
}
