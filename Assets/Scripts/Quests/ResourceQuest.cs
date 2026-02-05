using System.Collections.Generic;

public class ResourceQuest : Quest
{
    private HashSet<string> _conditions;
    protected override void Initialize(QuestModel questModel)
    {
        _conditions = new HashSet<string>(questModel.Conditions);
        base.Initialize(questModel);
    }

    public override void CheckConditions(string uidObject, QuestAction questAction)
    {
        if (_conditions.Contains(uidObject))
        {
            if (questAction == QuestAction.Extracted)
                _conditions.Remove(uidObject);
            else if (questAction == QuestAction.Registered)
            {
                IPanelObject panelObject = _wordObjectRegistrationManager.GetPanelObject(uidObject);
                if (panelObject != null && !panelObject.IsActive)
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
            IPanelObject panelObject = _wordObjectRegistrationManager.GetPanelObject(condition);
            if (panelObject != null)
            {
                _cameraManager.ShowPosition(panelObject.GetPosition());
                _uiManager.Hint.Show(panelObject);
            }
        }
    }
}
