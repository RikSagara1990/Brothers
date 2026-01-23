using System.Collections.Generic;

public class Quest
{
    public QuestModel QuestModel => _questModel;
    private QuestManager _questManager;
    private QuestModel _questModel;
    private WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private PlayerData _playerData;
    private bool _isTakeAward = false;
    private List<string> _conditions;

    public Quest(QuestManager questManager, QuestModel questModel, WorldObjectRegistrationManager wordObjectRegistrationManager, PlayerData playerData)
    {
        _questManager = questManager;
        _questModel = questModel;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _playerData = playerData;
        _conditions = new List<string>(_questModel.Conditions);
        Subscribe();
    }


    public bool IsCompleted()
    {
        if (_questModel.QuestType == QuestType.ResourceSpawn)
        {
            foreach (string condition in _questModel.Conditions)
            {
                if (_wordObjectRegistrationManager.IsHaveObject(condition))
                    return false;
            }
        }

        return false;
    }

    public bool IsTakeAward()
    {
        return _isTakeAward;
    }

    public void TakeAward()
    {
        if (_isTakeAward)
            return;

        foreach (KeyValuePair<ResourcesEnum, int> resource in _questModel.Award)
        {
            _playerData.AddResources(resource.Key, resource.Value);
        }

        _isTakeAward = true;
        _questManager.UpdateQuestQueue(this);
    }

    public void Subscribe()
    {
        if (_questModel.QuestType == QuestType.ResourceSpawn)
        {
            _wordObjectRegistrationManager.UnregisterWordObjectEvent += CheckConditions;
        }
    }

    public void CheckConditions(string eventString)
    {
        foreach (string condition in _conditions)
        {
            if (condition == eventString)
                _conditions.Remove(condition);
        }
        if (_conditions.Count == 0)
        {
            Unsubscribe();
            _questManager.UpdateQuestQueue(this);
        }
    }

    public void Unsubscribe()
    {
        if (_questModel.QuestType == QuestType.ResourceSpawn)
        {
            _wordObjectRegistrationManager.UnregisterWordObjectEvent -= CheckConditions;
        }
    }
}
