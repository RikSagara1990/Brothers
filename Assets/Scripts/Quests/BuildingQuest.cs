using GoldenBoy.FileLogger;
using Zenject;

public class BuildingQuest : Quest
{
    private string _buildingUid;
    private int _requiredLevel;
    protected override void Initialize(QuestModel questModel)
    {
        int bracketIndex = questModel.Conditions[0].IndexOf('(');

        if (bracketIndex == -1)
        {
            _buildingUid = questModel.Conditions[0];
            _requiredLevel = 1;
            return;
        }
        _buildingUid = questModel.Conditions[0].Substring(0, bracketIndex).Trim();
        int closingBracketIndex = questModel.Conditions[0].IndexOf(')', bracketIndex);
        string levelStr = questModel.Conditions[0].Substring(bracketIndex + 1, closingBracketIndex - bracketIndex - 1);
        if (!int.TryParse(levelStr, out _requiredLevel))
        {
            FileLogger.LogError($"Failed to parse required level from quest: {questModel.UID}");
        }

        base.Initialize(questModel);
    }

    public override void CheckConditions(string uidObject, QuestAction questAction)
    {
        if (_buildingUid == uidObject && questAction == QuestAction.Upgraded)
            base.CheckConditions(uidObject, questAction);
    }
    public override bool IsCompleted()
    {
        BuildingController buildingController = _settlementController.GetBuildingController(_buildingUid);
        return buildingController.GetCurrentLevel >= _requiredLevel;
    }

    public override void ShowHint()
    {
        return;
    }
}
