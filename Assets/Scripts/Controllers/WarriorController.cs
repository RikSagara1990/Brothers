using UnityEngine;
using Zenject;

public class WarriorController : ICharacter
{
    public WarriorModel Model;
    [SerializeField] private CharacterAnimController _characterAnimController;
    public int Count;

    private CharacterAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;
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

    public ICharacterModel CharacterModel => Model;
    public string UID => Model.UID;
    public TypeBySquadTurn TypeBySquadTurn => Model.TypeBySquadTurn;

    public CharacterAnimController GetCharacterViewController()
    {
        if (_characterAnimController != null)
            return _characterAnimController;

        _characterAnimController = _mainAnimControllerPool.GetCharacterAnimController(Model);
        return _characterAnimController;
    }

    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }
    #endregion ICharacter

}
