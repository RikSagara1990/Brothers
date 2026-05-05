using System;
using System.Collections.Generic;
using UnityEngine;

public class SquadReturnTask : SquadWalkTask
{
    private CharacterBridgehead _characterBridgehead;
    private PlayerSquadController _playerSquadController;


    public void Initialize(List<Vector3> path, PlayerSquadController squadController, CharacterBridgehead characterBridgehead, DateTime? startTime = null)
    {
        base.Initialize(path, squadController, startTime);
        _squadController = squadController;
        _characterBridgehead = characterBridgehead;
        _playerSquadController = squadController;
        _squadController.transform.position = path[0];
    }

    public override void InitializeData()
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

    public override TaskType GetTaskType() => TaskType.SquadReturnTask;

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