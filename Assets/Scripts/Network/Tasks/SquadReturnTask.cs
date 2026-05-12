using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class SquadReturnTask : SquadWalkTask<PlayerSquadController>
{
    public override TaskType GetTaskType => TaskType.SquadReturnTask;
    private CharacterBridgehead _characterBridgehead;
    private PlayerSquadController _playerSquadController;

    [Inject]
    public void Construct(
    CharacterBridgehead characterBridgehead)
    {
        _characterBridgehead = characterBridgehead;
    }


    public override void Initialize((List<Vector3> path, PlayerSquadController squadController, DateTime? startTime) parameter)
    {
        _playerSquadController = parameter.squadController;
        _squadController.transform.position = parameter.path[0];
        
        base.Initialize(parameter);
    }

    public override void StartTask()
    {
        _squadController.SetTask(this);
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
        else if (_squadController.IsHaveTask())
        {
            _squadController.transform.position = _characterBridgehead.transform.position;
            _squadController.RemoveTask(this);
            _playerSquadController.SetOnBridgehead();
        }
    }
}