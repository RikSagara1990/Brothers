using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class ManualAttackTask : Task<(List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, bool attack)>
{
    public override string UID => GetTaskType.ToString() + "_" + enemySquad.GetGridPosition();
    public override TaskType GetTaskType => TaskType.ManualAttackTask;
    public PlayerSquadController playerSquad;
    public SquadController enemySquad;
    public BattleData battleData;
    protected PathTrack _toPath;
    public bool IsAttack = true;
    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(
        UIManager uiManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager,
        LoadSceneManager loadSceneManager)
    {
        _uiManager = uiManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _loadSceneManager = loadSceneManager;
    }

    public override void Initialize((List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, bool attack) parameters)
    {
        this.playerSquad = parameters.playerSquad;
        this.enemySquad = parameters.enemySquad;
        IsAttack = parameters.attack;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(parameters.path, GameSettings.CharacterSpeed);

        base.Initialize(parameters);
    }

    public override DateTime GetFinishTime()
    {
        return _toPath.TimeStamp.FinishTime;
    }

    public override Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Attack);
    }

    public override string GetLogInfo()
    {
        if (IsAttack)
            return $"ManualAttackTask: player squad {playerSquad.GetUID()} attack to {enemySquad.GetUID()}";
        else
            return $"ManualAttackTask: enemy {enemySquad.GetUID()} deattackfend to {playerSquad.GetUID()}";
    }

    public override float GetProgress()
    {
        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _toPath.TimeStamp.Duration;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _toPath.TimeStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override bool IsFinished()
    {
        return battleData != null;
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _toPath.TimeStamp.FinishTime;
    }

    public override bool IsStartTask()
    {
        return playerSquad.IsHaveTask(this) && enemySquad.IsHaveTask(this) && _isInitialized;
    }

    public override void StartTask()
    {
        base.StartTask();

        playerSquad.SetTask(this);
        enemySquad.SetTask(this);
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished())
            return;

        if (!_toPath.IsFinished())
        {
            if (IsAttack)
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

    public override void UnloadingData()
    {
        if (!_loadSceneManager.IsCurrentLoadTask(this))
            enemySquad = null;

        base.UnloadingData();
    }

    public override void LoadData(JObject data)
    {
        if (playerSquad == null)
        {
            string playerSquadUid = data["playerSquad"].Value<string>();
            SquadController playerSquadController = _worldObjectRegistrationManager.GetObject<SquadController>(playerSquadUid);
            playerSquad = (PlayerSquadController)playerSquadController;
        }
        if (enemySquad == null)
        {
            string _enemySquadSquadUid = data["enemySquad"].Value<string>();
            enemySquad = _worldObjectRegistrationManager.GetObject<SquadController>(_enemySquadSquadUid);
        }
        if (IsAttack == false)
            IsAttack = data["finishTime"].Value<bool>();
        if (_toPath == null)
        {
            JObject pathData = data["path"] as JObject;
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(pathData);
        }

        base.LoadData(data);
    }

    public override JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType.ToString();
        json["scene"] = enemySquad.gameObject.scene.name;
        json["playerSquad"] = playerSquad.UID;
        json["enemySquad"] = enemySquad.UID;
        json["isAttack"] = IsAttack;
        json["path"] = _toPath.ToJson();
        json["finishTime"] = GetFinishTime().ToUnixTimestamp();

        JObject taskJson = new JObject
        {
            [UID] = json
        };
        return taskJson;
    }
}
