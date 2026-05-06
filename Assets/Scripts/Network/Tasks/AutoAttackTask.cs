using System;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class AutoAttackTask : ITask
{
    public string UID => GetTaskType().ToString() + "_" + _attackingSquad.GetGridPosition();
    public bool IsLoadingData() => _isInitialized;
    private bool _isInitialized = false;
    private SquadController _attackingSquad;
    private SquadController _defendingSquad;
    private TimeStamp _tampStamp;
    private BattleData _battleData;
    private int _currentDoneStep = -1;
    private JObject _jobject;

    private UIManager _uiManager;
    private GameSettings _gameSettings;


    [Inject]
    public void Construct(
      UIManager uiManager, GameSettings gameSettings)
    {
        _uiManager = uiManager;
        _gameSettings = gameSettings;
    }

    public void Initialize(DateTime StartTime, SquadController attackingSquad, SquadController defendingSquad)
    {
        _attackingSquad = attackingSquad;
        _defendingSquad = defendingSquad;
        _tampStamp = new();
        _tampStamp.StartTime = StartTime;
        _battleData = _gameSettings.CalculateBattle(attackingSquad, defendingSquad);
        double fightDuraction = _battleData.battleSteps.Count * GameSettings.AttackTimeInSecond;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(fightDuraction);

        SendData();
        _isInitialized = true;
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

    public void StartTask()
    {
        if (!_isInitialized)
            LoadData(_jobject);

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
        if (!IsStartTask())
            StartTask();

        if (IsFinished())
            return;

        if (IsNeedChangeHealth())
            ShowBattleStep();
    }

    public void UnloadingData()
    {
        _attackingSquad = null;
        _defendingSquad = null;
        _isInitialized = false;
    }

    #region ILoadingDataObject
    public void LoadData(JObject data)
    {
        if (_runner == null)
        {
            string runnerUid = data["runner"].Value<string>();
            _runner = _worldObjectRegistrationManager.GetObject<PlayerCharacterController>(runnerUid);
        }
        if (_resource == null)
        {
            string resourceUid = data["resourceUid"].Value<string>();
            _resource = _worldObjectRegistrationManager.GetObject<ResourceObject>(resourceUid);
            _resource.SetTask(this);
        }
        if (_toPath == null)
        {
            JObject pathData = data["path"] as JObject;
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(pathData);
        }
        if (_miningFinishTime == default)
        {
            _miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(_resource.MiningTime);
        }

        if (_fromPath == null && data.TryGetValue("exitPos", out var exitPosToken))
        {
            Vector3 exitPos = new Vector3(exitPosToken[0].Value<float>(), 0, exitPosToken[1].Value<float>());
            _fromPath = _taskManager.CreatePathTrack();
            _fromPath.Initialize(_toPath.Path[^1], exitPos, GameSettings.CharacterSpeed, _miningFinishTime);
        }
        _isInitialized = true;
    }
    #endregion ILoadingDataObject

    #region ISendDataObject
    public void SendData()
    {
        if (_jobject != null)
            return;

        _jobject = ToJson();
        _taskManager.SendData(this, _jobject);
    }
    #endregion ISendDataObject

    #region IFromJson

            //     _attackingSquad = attackingSquad;
        // _defendingSquad = defendingSquad;
        // _tampStamp = new();
        // _tampStamp.StartTime = StartTime;
        // _battleData = _gameSettings.CalculateBattle(attackingSquad, defendingSquad);
        // double fightDuraction = _battleData.battleSteps.Count * GameSettings.AttackTimeInSecond;
        // _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(fightDuraction);

        // SendData();
        // _isInitialized = true;
    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType().ToString();
        json["attackingSquad"] = _attackingSquad.GetUID();
        json["scene"] = _resource.gameObject.scene.name;
        json["path"] = _toPath.ToJson();
        json["resourceUid"] = _resource.UID;
        json["scene"] = _resource.gameObject.scene.name;
        if (_fromPath != null && _fromPath.Path.Count > 0)
        {
            var exitPos = _fromPath.Path[^1];
            json["exitPos"] = new JArray { exitPos.x, exitPos.z };
        }
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
    #endregion IFromJson
}
