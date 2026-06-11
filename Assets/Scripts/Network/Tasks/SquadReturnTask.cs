using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class SquadReturnTask : SquadWalkTask<PlayerSquadController>
{
    public override TaskType GetTaskType => TaskType.SquadReturnTask;
    private ServiceRegistry _serviceRegistry;
    private CharacterBridgehead _characterBridgehead;

    [Inject]
    public void Construct(
    ServiceRegistry serviceRegistry)
    {
        _serviceRegistry = serviceRegistry;
        TryToGetBridgehead();
    }

    public override void Initialize((List<Vector3> path, PlayerSquadController squadController, DateTime? startTime) parameter, bool inTaskQueue = false)
    {
        _squadController = parameter.squadController;
        _squadController.transform.position = parameter.path[0];
        if (_characterBridgehead == null)
            TryToGetBridgehead();

        base.Initialize(parameter, inTaskQueue);
    }

    private void TryToGetBridgehead()
    {
        SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
        if (settlementController)
            _characterBridgehead = settlementController.characterBridgehead;
    }

    public override bool IsFinished()
    {
        if (!base.IsFinished())
            return false;

        return _squadController.IsOnBridgehead;
    }

    public override bool IsStartTask()
    {
        return _squadController.IsHaveTask(this);
    }

    public override string GetLogInfo()
    {
        return $"SquadReturn: {_squadController.GetUID()}";
    }

    public override Sprite GetIcon()
    {
        return _uiManager.SquadReturnIcon;
    }

    public override void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!_toPath.IsFinished())
        {
            _squadController.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!_squadController.IsOnBridgehead)
        {
            if (_characterBridgehead == null)
                TryToGetBridgehead();
            if (_characterBridgehead)
            {
                _squadController.transform.position = _characterBridgehead.transform.position;
                _squadController.SetOnBridgehead();
            }
            _squadController.RemoveTask(this);
            _mainControllerPool.DisablePathLine(_toPath.Path);
        }
    }

    public override void LoadData(JObject data)
    {
        base.LoadData(data);

        if (_characterBridgehead == null)
            TryToGetBridgehead();
    }
}