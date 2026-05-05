using System;
using GoldenBoy.FileLogger;
using UnityEngine;

public class AutoAttackTask : ITask
{
    private SquadController _attackingSquad;
    private SquadController _defendingSquad;
    private UIManager _uiManager;
    private TimeStamp _tampStamp;
    private BattleData _battleData;
    private int _currentDoneStep = -1;
    public AutoAttackTask(DateTime StartTime, SquadController attackingSquad, SquadController defendingSquad, UIManager uiManager, GameSettings gameSettings)
    {
        _attackingSquad = attackingSquad;
        _defendingSquad = defendingSquad;
        _uiManager = uiManager;
        _tampStamp = new();
        _tampStamp.StartTime = StartTime;
        _battleData = gameSettings.CalculateBattle(attackingSquad, defendingSquad);
        double fightDuraction = _battleData.battleSteps.Count * GameSettings.AttackTimeInSecond;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(fightDuraction);
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Attack);
    }

    public string GetLogInfo()
    {
        return $"AttackTask: {_attackingSquad.GetUID()} to {_defendingSquad.GetUID()}";
    }

    public TaskType GetTaskType() => TaskType.AutoAttackTask;

    public void InitializeData()
    {
        if (_currentDoneStep != -1)
            return;

        SetSquadsRotation();
        _attackingSquad.StartBattle();
        _defendingSquad.StartBattle();
        FileLogger.Log($"StartBattle : {_tampStamp.StartTime}", _attackingSquad.gameObject);
        ShowBattleStep();
    }

    public bool IsStartTask()
    {
        return _currentDoneStep > -1;
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _tampStamp.Duration;
        TimeSpan elapsedTime = currentTime - _tampStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _tampStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    private bool IsNeedChangeHealth()
    {
        DateTime currentTime = DateTime.UtcNow;
        double fightDuraction = (_currentDoneStep + 1) * GameSettings.AttackTimeInSecond;
        return currentTime > _tampStamp.StartTime.AddSeconds(fightDuraction);
    }

    private void ShowBattleStep()
    {
        DateTime currentTime = DateTime.UtcNow;
        double pastSeconds = (currentTime - _tampStamp.StartTime).TotalSeconds;
        int currentStepByTime = (int)(pastSeconds / GameSettings.AttackTimeInSecond);

        while (_currentDoneStep < currentStepByTime)
        {
            _currentDoneStep++;
            BattleStep battleStep = _battleData.battleSteps[_currentDoneStep];
            //battleStep.SquadTurn.SetAction(ActionType.Attack, battleStep.TurnSlotIndex);
            battleStep.SquadTarget.ChangeHealth(battleStep.TargetSlotIndex, battleStep.Value);

            if (_currentDoneStep >= _battleData.battleSteps.Count - 1 || battleStep.SquadTarget.Health <= 0)
            {
                _currentDoneStep = _battleData.battleSteps.Count - 1;
                _attackingSquad.FinishBattle();
                _defendingSquad.FinishBattle();
                FileLogger.Log($"Finish battle : {_tampStamp.StartTime}", _attackingSquad.gameObject);
                return;
            }
        }
    }

    private void SetSquadsRotation()
    {
        Vector3 direction = (_defendingSquad.transform.position - _attackingSquad.transform.position).normalized;
        _attackingSquad.LookTo(direction);
        direction = (_attackingSquad.transform.position - _defendingSquad.transform.position).normalized;
        _defendingSquad.LookTo(direction);
    }

    public bool IsFinished()
    {
        return !_attackingSquad.IsInBattle && !_defendingSquad.IsInBattle && _currentDoneStep >= _battleData.battleSteps.Count - 1;
        //return _currentStepIndex >= _battleData.battleSteps.Count;

        // DateTime currentTime = DateTime.UtcNow;
        // return currentTime >= _tampStamp.FinishTime;
    }

    public DateTime GetFinishTime()
    {
        return _tampStamp.FinishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return false;
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            InitializeData();

        if (IsNeedChangeHealth())
            ShowBattleStep();
    }
}
