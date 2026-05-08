using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class ManualAttackTask : ITask
{
    public string UID => GetTaskType().ToString() + "_" + enemySquad.GetGridPosition();
    public bool IsLoadingData() => _isInitialized;
    public PlayerSquadController playerSquad;
    public SquadController enemySquad;
    public BattleData battleData;
    protected PathTrack _toPath;
    public bool IsAttack = true;
    private bool _isInitialized = false;
    private JObject _jobject;
    private UIManager _uiManager;
    private TaskManager _taskManager;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(
        UIManager uiManager,
        TaskManager taskManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager, 
        LoadSceneManager loadSceneManager)
    {
        _uiManager = uiManager;
        _taskManager = taskManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _loadSceneManager = loadSceneManager;
    }

    public void Initialize(List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, bool attack = true)
    {
        this.playerSquad = playerSquad;
        this.enemySquad = enemySquad;
        IsAttack = attack;
        _toPath = _taskManager.CreatePathTrack();
        _toPath.Initialize(path, GameSettings.CharacterSpeed);

        SendData();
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
        if (IsAttack)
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
        return playerSquad.IsHaveTask(this) && enemySquad.IsHaveTask(this) && _isInitialized;
    }

    public void StartTask()
    {
        if (!_isInitialized)
            LoadData(_jobject);

        playerSquad.SetTask(this);
        enemySquad.SetTask(this);
    }

    public void UpdateTask()
    {
        if (IsFinished() || _isInitialized)
            return;

        if (!IsStartTask())
            StartTask();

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

    public void UnloadingData()
    {
        if (!_loadSceneManager.IsCurrentLoadTask(this))
            enemySquad = null;
    }

    #region ILoadingDataObject
    public void LoadData(JObject data)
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
    public JObject ToJson()
    {
        if (_jobject != null)
            return _jobject;

        JObject json = new JObject();

        json["type"] = GetTaskType().ToString();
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
    #endregion IFromJson
}
