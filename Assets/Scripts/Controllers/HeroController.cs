using GoldenBoy.FileLogger;
using Zenject;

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

    [Inject]
    public void Construct(
    HeroModel heroModel,
    CharacterAnimController characterAnimController,
    GameSettings gameSettings)
    {
        if (!heroModel)
        {
            FileLogger.LogError($"Can't Initialize heroController because missing HeroModel");
            return;
        }

        _heroModel = heroModel;
        _gameSettings = gameSettings;
        UpdateStats();
        if (characterAnimController != null)
        {
            _characterAnimController = characterAnimController;
            _characterAnimController.Initialize(_heroModel, this);
        }

        EnableView();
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
