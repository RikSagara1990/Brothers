using System;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class AutoAttackTask : Task<(DateTime StartTime, SquadController attackingSquad, SquadController defendingSquad)>
{
    public override string UID => GetTaskType.ToString() + "_" + _attackingSquad.GetGridPosition();
    public override TaskType GetTaskType => TaskType.AutoAttackTask;
    private SquadController _attackingSquad;
    private SquadController _defendingSquad;
    private TimeStamp _timeStamp;
    private BattleData _battleData;
    private int _currentDoneStep = -1;
    private UIManager _uiManager;
    private GameSettings _gameSettings;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;


    [Inject]
    public void Construct(
      UIManager uiManager,
      GameSettings gameSettings,
      WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _uiManager = uiManager;
        _gameSettings = gameSettings;

        _worldObjectRegistrationManager = worldObjectRegistrationManager;
    }

    public override void Initialize((DateTime StartTime, SquadController attackingSquad, SquadController defendingSquad) parameter)
    {
        _attackingSquad = parameter.attackingSquad;
        _defendingSquad = parameter.defendingSquad;
        _timeStamp = new();
        _timeStamp.StartTime = parameter.StartTime;
        _battleData = _gameSettings.CalculateBattle(parameter.attackingSquad, parameter.defendingSquad);
        double fightDuraction = _battleData.battleSteps.Count * GameSettings.AttackTimeInSecond;
        _timeStamp.FinishTime = _timeStamp.StartTime.AddSeconds(fightDuraction);

        base.Initialize(parameter);
    }

    public override Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Attack);
    }

    public override string GetLogInfo()
    {
        return $"AttackTask: {_attackingSquad.GetUID()} to {_defendingSquad.GetUID()}";
    }

    public override void StartTask()
    {
        base.StartTask();

        if (_currentDoneStep != -1)
            return;

        SetSquadsRotation();
        _attackingSquad.StartBattle();
        _defendingSquad.StartBattle();
        FileLogger.Log($"StartBattle : {_timeStamp.StartTime}", _attackingSquad.gameObject);
        ShowBattleStep();
    }

    public override bool IsStartTask()
    {
        return _currentDoneStep > -1 && _isInitialized;
    }

    public override float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _timeStamp.Duration;
        TimeSpan elapsedTime = currentTime - _timeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _timeStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    private bool IsNeedChangeHealth()
    {
        DateTime currentTime = DateTime.UtcNow;
        double fightDuraction = (_currentDoneStep + 1) * GameSettings.AttackTimeInSecond;
        return currentTime > _timeStamp.StartTime.AddSeconds(fightDuraction);
    }

    private void ShowBattleStep()
    {
        DateTime currentTime = DateTime.UtcNow;
        double pastSeconds = (currentTime - _timeStamp.StartTime).TotalSeconds;
        int currentStepByTime = (int)(pastSeconds / GameSettings.AttackTimeInSecond);

        while (_currentDoneStep < currentStepByTime)
        {
            _currentDoneStep++;
            BattleStep battleStep = _battleData.battleSteps[_currentDoneStep];
            foreach (BattleAction action in battleStep.Actions)
            {
                SquadController squadTarget = action.SquadTargetIndex == 0 ? _attackingSquad : _defendingSquad;
                CharacterBaseController character = squadTarget.GetCharacterByUid(action.CharacterTargetUid);
                character.ChangeHealth(action.Value);
            }


            if (_currentDoneStep >= _battleData.battleSteps.Count - 1)
            {
                _attackingSquad.FinishBattle();
                _defendingSquad.FinishBattle();
                FileLogger.Log($"Finish battle : {_timeStamp.StartTime}", _attackingSquad.gameObject);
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

    public override bool IsFinished()
    {
        return !_attackingSquad.IsInBattle && !_defendingSquad.IsInBattle && _currentDoneStep >= _battleData.battleSteps.Count - 1;
        //return _currentStepIndex >= _battleData.battleSteps.Count;

        // DateTime currentTime = DateTime.UtcNow;
        // return currentTime >= _tampStamp.FinishTime;
    }

    public override DateTime GetFinishTime()
    {
        return _timeStamp.FinishTime;
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        return false;
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished())
            return;

        if (IsNeedChangeHealth())
            ShowBattleStep();
    }

    public override void UnloadingData()
    {
        if (!_attackingSquad.IsPlayerSquad)
            _attackingSquad = null;
        if (!_defendingSquad.IsPlayerSquad)
            _defendingSquad = null;

        base.UnloadingData();
    }

    public override void LoadData(JObject data)
    {
        if (data == null)
            return;

        if (_battleData == null)
        {
            _battleData = BattleData.FromJson(data["battleData"] as JObject);
        }
        if (_attackingSquad == null)
        {
            string attackingSquadUid = _battleData.SquadControllersUIDs[0];
            _attackingSquad = _worldObjectRegistrationManager.GetObject<SquadController>(attackingSquadUid);
        }
        if (_defendingSquad == null)
        {
            string _defendingSquadUid = _battleData.SquadControllersUIDs[1];
            _defendingSquad = _worldObjectRegistrationManager.GetObject<SquadController>(_defendingSquadUid);
        }
        if (_timeStamp == null)
        {
            _timeStamp = new();
            long finishTimeUnix = data["finishTime"].Value<long>();
            _timeStamp.FinishTime = finishTimeUnix.FromUnixTimestamp();
            double fightDuraction = _battleData.battleSteps.Count * GameSettings.AttackTimeInSecond;
            _timeStamp.StartTime = _timeStamp.FinishTime.AddSeconds(-fightDuraction);
        }

        base.LoadData(data);
    }

    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType.ToString();
        json["scene"] = _attackingSquad.gameObject.scene.name;
        json["battleData"] = _battleData.ToJson();
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
}
