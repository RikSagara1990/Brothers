public class WarriorController : CharacterBaseController
{
    public WarriorModel Model;
    public int Count;
    private CharacterBridgehead _characterBridgehead;

    public WarriorController(MainAnimControllerPool mainAnimControllerPool, WarriorModel warriorModel, int count, SettlementController settlementController)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        Model = warriorModel;
        Count = count;
        _settlementController = settlementController;
        _characterBridgehead = settlementController.characterBridgehead;
    }

    #region ICharacter

    public override CharacterModel CharacterModel => Model;
    public override TypeBySquadTurn TypeBySquadTurn => Model.GetTypeBySquadTurn();
    
    #endregion ICharacter

}
