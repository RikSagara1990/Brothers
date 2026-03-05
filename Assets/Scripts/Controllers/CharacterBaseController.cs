using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class CharacterBaseController : IUidObject, IAnimControllerRunner
{
    [SerializeField] protected CharacterAnimController _characterAnimController;
    [SerializeField] private int _level = 1;
    public TypeBySquadTurn TypeBySquadTurn => _model.GetTypeBySquadTurn();
    public CharacterModel CharacterModel => _model;
    public string UID => CharacterModel.UID;
    public int Level => _level;
    public int GetAttack => _attack;
    public int GetDef => _def;
    public int GetHp => _hp;
    public SquadController squadController;

    protected SettlementController _settlementController;
    protected MainAnimControllerPool _mainAnimControllerPool;
    protected ManagerTerrainGrid _managerTerrainGrid;
    protected GameSettings _gameSettings;
    protected CharacterModel _model;
    private int _attack, _def, _hp;


    [Inject]
    public void Construct(
        CharacterModel model,
        CharacterAnimController characterAnimController,
        SettlementController settlementController,
        MainAnimControllerPool mainAnimControllerPool,
        ManagerTerrainGrid managerTerrainGrid,
        GameSettings gameSettings)
    {
        if (model == null)
        {
            FileLogger.LogError($"Can't Initialize characterController because missing model");
            return;
        }
        _settlementController = settlementController;
        _mainAnimControllerPool = mainAnimControllerPool;
        _managerTerrainGrid = managerTerrainGrid;
        _gameSettings = gameSettings;

        _model = model;
        UpdateStats();
        if (characterAnimController != null)
        {
            _characterAnimController = characterAnimController;
            _characterAnimController.Initialize(model, this);
        }

        EnableView();
    }

    private void UpdateStats()
    {
        _attack = _gameSettings.GetHeroAttackStat(_model, Level);
        _def = _gameSettings.GetHeroDefStat(_model, Level);
        _hp = _gameSettings.GetHeroHpStat(_model, Level);
    }

    public virtual CharacterAnimController EnableView()
    {
        if (_characterAnimController != null)
            return _characterAnimController;

        if (_mainAnimControllerPool == null)
            return null;

        _characterAnimController = _mainAnimControllerPool.GetCharacterAnimController(CharacterModel, this);
        return _characterAnimController;
    }

    public void DisableView()
    {
        _characterAnimController.Disable();
    }

    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }

    public virtual Vector3 GetPosition()
    {
        if (_characterAnimController != null)
            return _characterAnimController.transform.position;

        return _settlementController.GetMainBuildingExitPos();
    }

    public void ToMove(Vector3 position)
    {
        if (_managerTerrainGrid == null)
            return;

        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(GetPosition(), position, true);
        CharacterAnimController characterAnimController = EnableView();
        characterAnimController.SetPath(path);
    }

    #region IAnimControllerRunner
    public void ClearAnimController(CharacterAnimController characterAnimController)
    {
        if (_characterAnimController != characterAnimController)
            return;

        _characterAnimController = null;
    }
    #endregion IAnimControllerRunner
}
