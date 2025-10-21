using UnityEngine;

public class HeroController : ICharacter
{
    [SerializeField] private CharacterAnimController _characterAnimController;
    private HeroModel _heroModel;
    private int _level;
    private MainAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;

    #region ICharacter
    public TypeBySquadTurn TypeBySquadTurn => _heroModel.TypeBySquadTurn;
    public string UID => _heroModel.UID;
    public ICharacterModel CharacterModel => _heroModel;

    public CharacterAnimController GetCharacterViewController()
    {
        if (_characterAnimController != null)
            return _characterAnimController;

        _characterAnimController = _mainAnimControllerPool.GetCharacterAnimController(_heroModel);
        _characterAnimController.TeleportToPosition(_settlementController.GetMainBuildingExitPos());
        return _characterAnimController;
    }

    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }

    #endregion ICharacter

    public HeroController(MainAnimControllerPool mainAnimControllerPool, HeroModel heroModel, SettlementController settlementController)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _heroModel = heroModel;
        _settlementController = settlementController;
        GetCharacterViewController();
    }


}
