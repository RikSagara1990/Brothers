using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class ManualAttackTask : Task<(List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, string battleScene, bool attack)>
{
    public override string UID => GetTaskType.ToString() + "_" + enemySquad.GetGridPosition();
    public override TaskType GetTaskType => TaskType.ManualAttackTask;
    public PlayerSquadController playerSquad;
    public SquadController enemySquad;
    public BattleData battleData;
    protected PathTrack _toPath;
    public bool IsAttack = true;
    public bool IsImmediateStart => _toPath == null;
    public string battleSceneUid;
    private UIManager _uiManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private LoadSceneManager _loadSceneManager;
    private SquadController _squadMoving => IsAttack ? playerSquad : enemySquad;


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

    public override void Initialize((List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, string battleScene, bool attack) parameters, bool inTaskQueue = false)
    {
        this.playerSquad = parameters.playerSquad;
        this.enemySquad = parameters.enemySquad;
        this.battleSceneUid = parameters.battleScene;
        IsAttack = parameters.attack;
        if (parameters.path != null)
        {
            _toPath = _taskManager.CreatePathTrack();
            _toPath.Initialize(parameters.path, GameSettings.CharacterSpeed);
        }

        base.Initialize(parameters, inTaskQueue);
    }

    public override DateTime GetFinishTime()
    {
        if (battleData == null)
            return DateTime.UtcNow.AddYears(1);
        else
            return DateTime.UtcNow;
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
        if (_toPath == null)
            return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _toPath.TimeStamp.Duration;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public override double GetRemainingTimeInSecond()
    {
        if (_toPath == null)
            return 0f;

        TimeSpan remaining = _toPath.TimeStamp.FinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public override bool IsFinished()
    {
        return battleData != null && !playerSquad.IsHaveTask(this);
    }

    public override bool IsNeedToUpdateTimerPanel()
    {
        if (_toPath == null)
            return false;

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

    public bool IsFinishedPath()
    {
        if (_toPath == null)
            return true;
        float distance = Vector3.Distance(_squadMoving.GetPosition(), _toPath.Path[^1]);
        if (distance > 0.1f)
            return false;
        return _toPath.IsFinished();
    }

    public override void UpdateTask()
    {
        base.UpdateTask();

        if (IsFinished())
            return;

        if (_toPath != null && (!_toPath.IsFinished() || !IsFinishedPath()))
        {
            _squadMoving.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }

        if (battleData == null)
        {
            if (_toPath == null)
            {
                _loadSceneManager.StartCombatAsync(this).Forget();
                return;
            }

            if (!playerSquad.IsInBattle)
                playerSquad.StartBattle();
            if (!enemySquad.IsInBattle)
                enemySquad.StartBattle();
        }
        else
        {
            playerSquad.FinishBattle();
            playerSquad.RemoveTask(this);
            if (playerSquad.Health < 1)
                playerSquad.SetOnBridgehead();

            if (enemySquad)
            {
                enemySquad.RemoveTask(this);
                enemySquad.FinishBattle();
            }
            ParceData();
        }
    }

    public override void UnloadingData()
    {
        if (!_loadSceneManager.IsCurrentLoadTask(this))
            enemySquad = null;

        base.UnloadingData();
    }

    private void ParceData()
    {
        if (battleData == null)
            return;

        bool isPlayerWinner = playerSquad.Health > 1 && battleData.battleSteps[^1].CharacterTurnUid != "leave";
        if (isPlayerWinner)
            enemySquad.HideView();
        else if (playerSquad.Health < 1)
            playerSquad.SetOnBridgehead();
        else if (battleData.battleSteps[^1].CharacterTurnUid != "leave")
            playerSquad.ToReturn();

        SendData();
    }

    public override void LoadData(JObject data)
    {
        if (string.IsNullOrEmpty(battleSceneUid))
            battleSceneUid = data["scene"].Value<string>();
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
            IsAttack = data["isAttack"].Value<bool>();
        if (_toPath == null && data["path"] != null)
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
        {
            if (battleData != null && _jobject["battleData"] == null)
                _jobject["battleData"] = battleData.ToJson();
            return _jobject;
        }

        JObject json = base.ToJson();

        json["scene"] = battleSceneUid;
        json["playerSquad"] = playerSquad.UID;
        json["enemySquad"] = enemySquad.UID;
        json["isAttack"] = IsAttack;
        if (json["path"] != null)
            json["path"] = _toPath.ToJson();

        return json;
    }
}
