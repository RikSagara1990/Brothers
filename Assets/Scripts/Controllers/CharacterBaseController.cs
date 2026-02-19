using System.Collections.Generic;
using UnityEngine;
using Zenject;

public abstract class CharacterBaseController : IUidObject, IAnimControllerRunner
{
    [SerializeField] protected CharacterAnimController _characterAnimController;
    public abstract TypeBySquadTurn TypeBySquadTurn { get; }
    public abstract CharacterModel CharacterModel { get; }
    public string UID => CharacterModel.UID;

    protected SettlementController _settlementController;
    protected MainAnimControllerPool _mainAnimControllerPool;
    protected ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(SettlementController settlementController, MainAnimControllerPool mainAnimControllerPool, ManagerTerrainGrid managerTerrainGrid)
    {
        _settlementController = settlementController;
        _mainAnimControllerPool = mainAnimControllerPool;
        _managerTerrainGrid = managerTerrainGrid;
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
