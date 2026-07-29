using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public class ResourceQuest : Quest
{
    private HashSet<string> _conditions;
    protected override void Initialize(QuestModel questModel)
    {
        _conditions = new HashSet<string>(questModel.Conditions);
        base.Initialize(questModel);
    }

    protected override void CheckConditionsAfterInitialize()
    {
        List<string> disabledResourcesUid = new();
        foreach (string resourceUid in _conditions)
        {
            ResourceObject resourceObject = _wordObjectRegistrationManager.GetObject<ResourceObject>(resourceUid);
            if (resourceObject != null && resourceObject.IsExtracted())
            {
                disabledResourcesUid.Add(resourceUid);
            }
            else
            {
                JObject resourceData = _wordObjectRegistrationManager.GetData(resourceUid);
                if (resourceData == null)
                    disabledResourcesUid.Add(resourceUid);
            }
        }
        foreach (string disabledResourceUid in disabledResourcesUid)
            _conditions.Remove(disabledResourceUid);
    }

    public override void CheckConditions(string uidObject, QuestAction questAction)
    {
        if (_conditions.Contains(uidObject))
        {
            if (questAction == QuestAction.Extracted)
                _conditions.Remove(uidObject);
            else if (questAction == QuestAction.Registered)
            {
                ResourceObject resourceObject = _wordObjectRegistrationManager.GetObject<ResourceObject>(uidObject);
                if (resourceObject != null && !resourceObject.IsExtracted())
                    _conditions.Remove(uidObject);
            }

            base.CheckConditions(uidObject, questAction);
        }
    }

    public override bool IsCompleted()
    {
        return _conditions.Count == 0;
    }

    public override void ShowHint()
    {
        foreach (string condition in _conditions)
        {
            ResourceObject resourceObject = _wordObjectRegistrationManager.GetObject<ResourceObject>(condition);
            if (resourceObject != null)
            {
                _cameraManager.ShowPosition(resourceObject.transform.position);
                _uiManager.Hint.Show(resourceObject);
            }
        }
    }
}
