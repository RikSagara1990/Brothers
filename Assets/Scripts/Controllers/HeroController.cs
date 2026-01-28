using UnityEngine;

public class HeroController : ICharacter
{
    [SerializeField] private CharacterAnimController _characterAnimController;

    public int Level => _level;
    public int SquadCount => _squadCount;
    public int GetAttack => _attack;
    public int GetDef => _def;
    public int GetHp => _hp;
    public int GetWeight => 0;
    public int _attack, _def, _hp, _squadCount;
    public SquadController squadController;
    private HeroModel _heroModel;
    private int _level = 1;
    private MainAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;
    private GameSettings _gameSettings;

    public HeroController(MainAnimControllerPool mainAnimControllerPool, HeroModel heroModel, SettlementController settlementController, GameSettings gameSettings)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _heroModel = heroModel;
        _settlementController = settlementController;
        _gameSettings = gameSettings;
        UpdateStats();
        GetCharacterViewController();
    }

    private void UpdateStats()
    {
        _attack = _gameSettings.GetHeroAttackStat(_heroModel, Level);
        _def = _gameSettings.GetHeroDefStat(_heroModel, Level);
        _hp = _gameSettings.GetHeroHpStat(_heroModel, Level);
        _squadCount = _gameSettings.GetSquadCount(_heroModel, this);
    }

    #region ICharacter
    public TypeBySquadTurn TypeBySquadTurn => _heroModel.GetTypeBySquadTurn();
    public string UID => _heroModel.UID;
    public CharacterModel CharacterModel => _heroModel;

    public CharacterAnimController GetCharacterViewController()
    {
        if (_characterAnimController != null)
            return _characterAnimController;

        if (_mainAnimControllerPool == null)
            return null;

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
}
