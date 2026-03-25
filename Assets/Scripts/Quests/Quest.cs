using System.Collections.Generic;
using Zenject;

public abstract class Quest
{
    public QuestModel QuestModel => _questModel;
    protected QuestManager _questManager;
    protected QuestModel _questModel;
    protected WorldObjectRegistrationManager _wordObjectRegistrationManager;
    protected UIManager _uiManager;
    protected CameraManager _cameraManager;
    protected ServiceRegistry _serviceRegistry;
    private PlayerData _playerData;

    private bool _isTakeAward = false;

    [Inject]
    public virtual void Construct(
        QuestManager questManager,
        WorldObjectRegistrationManager wordObjectRegistrationManager,
        PlayerData playerData,
        UIManager uiManager,
        CameraManager cameraManager,
        QuestModel questModel,
        ServiceRegistry serviceRegistry)
    {
        _questManager = questManager;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _uiManager = uiManager;
        _playerData = playerData;
        _cameraManager = cameraManager;
        _questModel = questModel;
        _serviceRegistry = serviceRegistry;
        Initialize(questModel);
    }

    protected virtual void Initialize(QuestModel questModel)
    {
        Subscribe();
    }

    public virtual void CheckConditions(string uidObject, QuestAction questAction)
    {
        if (IsCompleted())
        {
            Unsubscribe();
            _questManager.UpdateQuestQueue(this);
        }
    }

    public abstract bool IsCompleted();

    public abstract void ShowHint();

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
        _wordObjectRegistrationManager.ObjectUidWithActionEvent += CheckConditions;
    }

    public void Unsubscribe()
    {
        _wordObjectRegistrationManager.ObjectUidWithActionEvent -= CheckConditions;
    }
}
