using System;
using System.Collections.Generic;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class CharacterBaseController : IUidObject, IAnimControllerRunner
{
    [SerializeField] private int _level = 1;
    public Action<int> ChangeHealthEvent;
    public CharacterAnimController CharacterAnimController;
    public TypeBySquadTurn TypeBySquadTurn => _model.GetTypeBySquadTurn();
    public CharacterModel CharacterModel => _model;
    public string UID => CharacterModel.UID;
    public int Level => _level;
    public int GetAttack => _attack;
    public int GetDef => _def;
    public int GetHp => _hp;
    public int GetMaxHp => _maxHp;
    public SquadController SquadController => _squadController;
    public int SquadSlot => _squadSlot;
    public virtual bool IsPlayerCharacter => false;
    public bool IsDead => _hp < 1;

    protected SettlementController _settlementController;
    protected MainAnimControllerPool _mainAnimControllerPool;
    protected ManagerTerrainGrid _managerTerrainGrid;
    protected GameSettings _gameSettings;
    protected CharacterModel _model;
    private int _attack, _def, _hp, _maxHp;
    private SquadController _squadController;
    private int _squadSlot;


    [Inject]
    public void Construct(
        CharacterModel model,
        CharacterAnimController characterAnimController,
        MainAnimControllerPool mainAnimControllerPool,
        ManagerTerrainGrid managerTerrainGrid,
        GameSettings gameSettings)
    {
        if (model == null)
        {
            FileLogger.LogError($"Can't Initialize characterController because missing model");
            return;
        }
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

    protected void SetLevel(int Level)
    {
        _level = Level;
        UpdateStats();
    }

    private void UpdateStats()
    {
        _attack = _gameSettings.GetHeroAttackStat(_model, Level);
        _def = _gameSettings.GetHeroDefStat(_model, Level);
        _maxHp = _gameSettings.GetHeroHpStat(_model, Level);
        _hp = _maxHp;
        ChangeHealthEvent?.Invoke(0);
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
        if (CharacterAnimController)
            CharacterAnimController.Disable();
    }

    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }

    public void RemoveSquad()
    {
        if (SquadController == null)
            return;

        this.SquadController.RemoveCharacter(this);
        _squadController = null;
    }

    public void SetSquad(int slot, SquadController squadController)
    {
        if (_squadController == squadController && squadController.SlotsCharacters.ContainsKey(slot) && squadController.SlotsCharacters[slot] == this)
            return;

        if (_squadController != null && (_squadController != squadController || _squadSlot != slot))
            _squadController.RemoveCharacter(this);

        _squadController = squadController;
        _squadSlot = slot;

        if (squadController != null && (!squadController.SlotsCharacters.ContainsKey(slot) || squadController.SlotsCharacters[slot] != this))
            squadController.SetCharacter(slot, this);
    }

    public virtual Vector3 GetPosition()
    {
        if (CharacterAnimController != null)
            return CharacterAnimController.transform.position;

        if (_settlementController)
            return _settlementController.GetMainBuildingExitPos();

        return Vector3.zero;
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
        if (_hp > _maxHp)
            _hp = _maxHp;

        if (value < 0)
        {
            if (_hp <= 0)
            {
                _hp = 0;
                Dead();
            }
            else
            {
                CharacterAnimController.SetAction(ActionType.Hit);
            }
        }
        FileLogger.Log($"{UID} changed hp : {_hp}", CharacterAnimController.gameObject);

        ChangeHealthEvent?.Invoke(value);
    }

    protected void SetHealth(int value)
    {
        _hp = value;
        FileLogger.Log($"{UID} set hp : {_hp}", CharacterAnimController.gameObject);

        ChangeHealthEvent?.Invoke(value);
    }

    private void Dead()
    {
        if (CharacterAnimController == null)
            return;

        float randomY = UnityEngine.Random.Range(0f, 360f);
        CharacterAnimController.transform.rotation = Quaternion.Euler(0, randomY, 0);
        float deadAnimTime = CharacterAnimController.GetCachedAnimationDuration("Dead");
        CharacterAnimController.SetAction(ActionType.Dead);
        SquadController.StartCoroutine(Extensions.InvokeWithTime(() => DisableView(), deadAnimTime));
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
