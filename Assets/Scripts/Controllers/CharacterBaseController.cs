using System.Collections.Generic;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class CharacterBaseController : IUidObject, IAnimControllerRunner
{
    [SerializeField] private int _level = 1;
    public CharacterAnimController CharacterAnimController;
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
            this.CharacterAnimController = characterAnimController;
            this.CharacterAnimController.Initialize(model, this);
        }

        EnableView();
    }

    private void UpdateStats()
    {
        _attack = _gameSettings.GetHeroAttackStat(_model, Level);
        _def = _gameSettings.GetHeroDefStat(_model, Level);
        _hp = _gameSettings.GetHeroHpStat(_model, Level);
        if (squadController)
            squadController.UpdateStats();
    }

    public virtual CharacterAnimController EnableView()
    {
        if (CharacterAnimController != null)
            return CharacterAnimController;

        if (_mainAnimControllerPool == null)
            return null;

        CharacterAnimController = _mainAnimControllerPool.GetCharacterAnimController(CharacterModel, this);
        return CharacterAnimController;
    }

    public void DisableView()
    {
        CharacterAnimController.Disable();
    }

    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }

    public void RemoveSquad()
    {
        if (squadController == null)
            return;

        this.squadController.RemoveCharacter(this);
        squadController = null;
    }

    public void SetSquad(int slot, SquadController squadController)
    {
        if (this.squadController == squadController && squadController.SlotsCharacters.ContainsKey(slot) && squadController.SlotsCharacters[slot] == this)
            return;

        if (this.squadController != null && this.squadController != squadController)
            this.squadController.RemoveCharacter(this);

        this.squadController = squadController;
        if (squadController != null && (!squadController.SlotsCharacters.ContainsKey(slot) || squadController.SlotsCharacters[slot] != this))
            squadController.SetCharacter(slot, this);
    }

    public virtual Vector3 GetPosition()
    {
        if (CharacterAnimController != null)
            return CharacterAnimController.transform.position;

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

    public void ChangeHealth(int value)
    {
        _hp += value;

        if (_hp <= 0)
            Dead();
    }

    private void Dead()
    {
        float randomY = UnityEngine.Random.Range(0f, 360f);
        CharacterAnimController.transform.rotation = Quaternion.Euler(0, randomY, 0);
        float deadAnimTime = CharacterAnimController.GetCachedAnimationDuration("Dead");
        CharacterAnimController.SetAction(ActionType.Dead);
        squadController.StartCoroutine(Extensions.InvokeWithTime(() => DisableView(), deadAnimTime));
    }

    #region IAnimControllerRunner
    public void ClearAnimController(CharacterAnimController characterAnimController)
    {
        if (this.CharacterAnimController != characterAnimController)
            return;

        this.CharacterAnimController = null;
    }

    #endregion IAnimControllerRunner
}
