public class HeroController : CharacterBaseController
{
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
    private GameSettings _gameSettings;

    public HeroController(MainAnimControllerPool mainAnimControllerPool, HeroModel heroModel, SettlementController settlementController, GameSettings gameSettings)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _heroModel = heroModel;
        _settlementController = settlementController;
        _gameSettings = gameSettings;
        UpdateStats();
        EnableCharacterViewController();
    }

    private void UpdateStats()
    {
        _attack = _gameSettings.GetHeroAttackStat(_heroModel, Level);
        _def = _gameSettings.GetHeroDefStat(_heroModel, Level);
        _hp = _gameSettings.GetHeroHpStat(_heroModel, Level);
        _squadCount = _gameSettings.GetSquadCount(_heroModel, this);
    }

    #region CharacterBaseController
    public override TypeBySquadTurn TypeBySquadTurn => _heroModel.GetTypeBySquadTurn();
    public override CharacterModel CharacterModel => _heroModel;

    #endregion CharacterBaseController
}
