using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ManualAttackTask : ITask
{
    public PlayerSquadController playerSquad;
    public SquadController enemySquad;
    public BattleData battleData;
    protected PathTrack _toPath;
    public bool _attack = true;
    private bool _isInitialized = false;

    private UIManager _uiManager;
    private TaskManager _taskManager;

    [Inject]
    public void Construct(
        UIManager uiManager,
        TaskManager taskManager)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
    }

    public void Initialize(List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, bool attack = true)
    {
        this.playerSquad = playerSquad;
        this.enemySquad = enemySquad;
        _attack = attack;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed);
        _isInitialized = true;
    }

    public DateTime GetFinishTime()
    {
        return _toPath.TimeStamp.FinishTime;
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Attack);
    }

    public string GetLogInfo()
    {
        if (_attack)
            return $"ManualAttackTask: player squad {playerSquad.GetUID()} attack to {enemySquad.GetUID()}";
        else
            return $"ManualAttackTask: enemy {enemySquad.GetUID()} deattackfend to {playerSquad.GetUID()}";
    }

    public TaskType GetTaskType() => TaskType.ManualAttackTask;

    public float GetProgress()
    {
        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _toPath.TimeStamp.Duration;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _toPath.TimeStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public bool IsFinished()
    {
        return battleData != null;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _toPath.TimeStamp.FinishTime;
    }

    public bool IsStartTask()
    {
        return playerSquad.IsHaveTask(this) && enemySquad.IsHaveTask(this);
    }

    public void InitializeData()
    {
        playerSquad.SetTask(this);
        enemySquad.SetTask(this);
    }

    public void UpdateTask()
    {
        if (IsFinished() || _isInitialized)
            return;

        if (!IsStartTask())
            InitializeData();

        if (!_toPath.IsFinished())
        {
            if (_attack)
                playerSquad.SetPositionWithRotation(_toPath.GetCurrentPosition());
            else
                enemySquad.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }

        if (battleData == null)
        {
            if (!playerSquad.IsInBattle)
                playerSquad.StartBattle();
            if (!enemySquad.IsInBattle)
                enemySquad.StartBattle();
        }
        else
        {
            playerSquad.RemoveTask(this);
            enemySquad.RemoveTask(this);
            playerSquad.FinishBattle();
            enemySquad.FinishBattle();
        }
    }
}
