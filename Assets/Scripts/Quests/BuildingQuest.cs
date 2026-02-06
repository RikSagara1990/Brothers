using GoldenBoy.FileLogger;
using Zenject;

public class BuildingQuest : Quest
{
    private string _buildingUid;
    private int _requiredLevel;
    private BuildingController _buildingController;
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
        if (!_buildingController)
            _buildingController = _settlementController.GetBuildingController(_buildingUid);
        return _buildingController.GetCurrentLevel >= _requiredLevel;
    }

    public override void ShowHint()
    {
        if (!_buildingController)
            _buildingController = _settlementController.GetBuildingController(_buildingUid);

        if (_buildingController.GetCurrentLevel >= 1)
        {
            _cameraManager.ShowPosition(_buildingController.GetPosition());
            _uiManager.Hint.Show(_buildingController);
        }
        else
        {
            _uiManager.BuilldingPanel.Show(_buildingController.BuildingType, _buildingController);
        }
        return;
    }
}
