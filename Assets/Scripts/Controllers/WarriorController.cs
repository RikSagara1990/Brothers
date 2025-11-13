using UnityEngine;
using Zenject;

public class WarriorController : ICharacter
{
    [SerializeField] private CharacterAnimController _characterAnimController;
    [SerializeField] private WarriorModel _warriorModel;
    public int Count;

    private CharacterAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;
    private CharacterBridgehead _characterBridgehead;

    public WarriorController(MainAnimControllerPool mainAnimControllerPool, WarriorModel warriorModel, int count, SettlementController settlementController)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _warriorModel = warriorModel;
        Count = count;
        _settlementController = settlementController;
        _characterBridgehead = settlementController.characterBridgehead;
    }

    #region ICharacter

    public ICharacterModel CharacterModel => _warriorModel;
    public string UID => _warriorModel.UID;
    public TypeBySquadTurn TypeBySquadTurn => _warriorModel.TypeBySquadTurn;

    public CharacterAnimController GetCharacterViewController()
    {
        if (_characterAnimController != null)
            return _characterAnimController;

        _characterAnimController = _mainAnimControllerPool.GetCharacterAnimController(_warriorModel);
        return _characterAnimController;
    }

    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }
    #endregion ICharacter

}
