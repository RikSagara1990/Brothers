using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;

public class ManualAttackTask : ITask
{
    public PlayerSquadController playerSquad;
    public SquadController enemySquad;
    public BattleData battleData;
    private UIManager _uiManager;
    protected PathTrack _toPath;
    public bool _attack = true;

    public ManualAttackTask(List<Vector3> path, PlayerSquadController playerSquad, SquadController enemySquad, UIManager uiManager, bool attack = true)
    {
        this.playerSquad = playerSquad;
        this.enemySquad = enemySquad;
        _uiManager = uiManager;
        _attack = attack;
        _toPath = new(path, GameSettings.CharacterSpeed);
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

    public string GetNameUid()
    {
        return "ManualAttackTask";
    }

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

    public void StartTask()
    {
        playerSquad.SetTask(this);
        enemySquad.SetTask(this);
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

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

public class AttackTask : ITask
{
    private SquadController _attackingSquad;
    private SquadController _defendingSquad;
    private UIManager _uiManager;
    private TimeStamp _tampStamp;
    private BattleData _battleData;
    private int _currentDoneStep = -1;
    public AttackTask(DateTime StartTime, SquadController attackingSquad, SquadController defendingSquad, UIManager uiManager, GameSettings gameSettings)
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

    public string GetNameUid()
    {
        return "AttackTask";
    }

    public void StartTask()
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
            StartTask();

        if (IsNeedChangeHealth())
            ShowBattleStep();
    }
}

public class TaskQueue : ITask
{
    private List<ITask> _queue;
    private int _currentIndex = -1;
    public TaskQueue(List<ITask> queue)
    {
        _queue = queue;
    }

    public Sprite GetIcon()
    {
        return _queue[_currentIndex].GetIcon();
    }

    public string GetLogInfo()
    {
        string logInfo = "TaskQueue: ";
        foreach (ITask task in _queue)
            logInfo += task.GetLogInfo();

        return logInfo;
    }

    public string GetNameUid()
    {
        string nameUid = "TaskQueue: ";
        foreach (ITask task in _queue)
            nameUid += task.GetNameUid();

        return nameUid;
    }

    public void StartTask()
    {
        if (_currentIndex != -1)
            return;

        _currentIndex = 0;
        _queue[_currentIndex].StartTask(); ;
    }

    public bool IsStartTask()
    {
        return _queue[0].IsStartTask();
    }

    public float GetProgress()
    {
        return _queue[_currentIndex].GetProgress() / (_currentIndex / _queue.Count - 1);
    }

    public double GetRemainingTimeInSecond()
    {
        return _queue[_currentIndex].GetRemainingTimeInSecond();
    }

    public bool IsFinished()
    {
        return _queue[_queue.Count - 1].IsFinished();
    }

    public DateTime GetFinishTime()
    {
        return _queue[_queue.Count - 1].GetFinishTime();
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return _queue[_currentIndex].IsNeedToUpdateTimerPanel();
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        _queue[_currentIndex].UpdateTask();

        if (_queue[_currentIndex].IsFinished())
        {
            if (_currentIndex == _queue.Count - 1)
                return;

            _currentIndex++;
            _queue[_currentIndex].StartTask();
            FileLogger.Log($"next task in queue {_queue[_currentIndex].GetLogInfo()}");
        }
    }
}

public class SquadReturnTask : SquadWalkTask
{
    private CharacterBridgehead _characterBridgehead;
    private PlayerSquadController _playerSquadController;
    public SquadReturnTask(List<Vector3> path, PlayerSquadController squadController, UIManager uiManager, CharacterBridgehead characterBridgehead, DateTime? startTime = null)
        : base(path, squadController, uiManager, startTime != null ? startTime : null)
    {
        _squadController = squadController;
        _uiManager = uiManager;
        _characterBridgehead = characterBridgehead;
        _playerSquadController = squadController;
        _squadController.transform.position = path[0];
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

    public override string GetNameUid()
    {
        return $"SquadReturn";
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

public class SquadWalkTask : ITask
{
    protected SquadController _squadController;
    protected PathTrack _toPath;
    protected UIManager _uiManager;

    public SquadWalkTask(List<Vector3> path, SquadController squadController, UIManager uiManager, DateTime? startTime = null)
    {
        _squadController = squadController;
        _uiManager = uiManager;
        _toPath = new(path, GameSettings.CharacterSpeed, startTime != null ? startTime : null);
        if (!squadController.IsActive)
            squadController.ShowView();
    }

    public virtual string GetLogInfo()
    {
        return $"SquadWalk: {_squadController.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public virtual string GetNameUid()
    {
        return $"SquadWalk to {_toPath.Path[_toPath.Path.Count - 1]}";
    }

    public virtual void StartTask()
    {
        _squadController.SetTask(this);
    }

    public virtual bool IsStartTask()
    {
        return _squadController.IsHaveTask(this);
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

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
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _toPath.TimeStamp.FinishTime && !_squadController.IsHaveTask();
    }

    public DateTime GetFinishTime()
    {
        return _toPath.TimeStamp.FinishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public virtual void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        if (!_toPath.IsFinished())
        {
            _squadController.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (_squadController.IsHaveTask())
        {
            _squadController.RemoveTask(this);
        }
    }

    public virtual Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Move);
    }
}
public class TrainTask : ITask
{
    private MilitaryYardComponent _militaryYard;
    private WarriorModel _warriorModel;
    private int _count;
    private TimeStamp _tampStamp;
    private PlayerData _playerData;
    private UIManager _uiManager;
    public TrainTask(PlayerData playerData, MilitaryYardComponent militaryYard, WarriorModel warriorModel, int count, UIManager uiManager)
    {
        _militaryYard = militaryYard;
        _warriorModel = warriorModel;
        _playerData = playerData;
        _count = count;
        _tampStamp = new TimeStamp();
        _tampStamp.StartTime = DateTime.UtcNow;
        int durationBySeconds = warriorModel.GetCost[ResourcesEnum.seconds] * count;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(durationBySeconds);
        _uiManager = uiManager;
    }
    public string GetLogInfo()
    {
        return $"Train warriors: {_warriorModel.UID}, Count : {_count}, Runner: {_militaryYard.UID}, InBuilding: {_militaryYard.UID}, TimeInfo : {_tampStamp.GetLogInfo()}. ";
    }

    public string GetNameUid()
    {
        return $"Train warriors";
    }

    public void StartTask()
    {
        _militaryYard.SetTask(this);
    }

    public bool IsStartTask()
    {
        return _militaryYard.IsHaveTask(this);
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

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _tampStamp.FinishTime && !_militaryYard.IsHaveTask(this);
    }

    public DateTime GetFinishTime()
    {
        return _tampStamp.FinishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        if (DateTime.UtcNow < _tampStamp.FinishTime)
            return;

        _militaryYard.RemoveTask(this);
        _playerData.AddWarriors(_warriorModel, _count, _militaryYard);
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetProfessionSprite(Profession.Instructor);
    }
}

public class BuildTask : ITask
{
    private PathTrack _toPath;
    private ITaskRunner _runner;
    private BuildingController _buildingController;
    private DateTime _finishTime;
    private int _level;
    private UIManager _uiManager;
    public BuildTask(List<Vector3> path, ITaskRunner worker, BuildingController buildingController, int level, UIManager uiManager)
    {
        _runner = worker;
        _level = level;
        _buildingController = buildingController;
        _toPath = new(path, GameSettings.CharacterSpeed);
        _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(buildingController.GetUpdateTime());
        _uiManager = uiManager;
        _buildingController.SetTask(this);
    }

    public string GetLogInfo()
    {
        return $"Build Building: {_buildingController.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public void StartTask()
    {
        _runner.SetTask(this);
    }

    public bool IsStartTask()
    {
        return _runner.IsHaveTask(this);
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _finishTime - _toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime && _buildingController.GetCurrentLevel == _level;
    }

    public DateTime GetFinishTime()
    {
        return _finishTime;
    }

    private bool IsFinishedBuild()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _finishTime;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return _toPath.IsFinished() && !IsFinished();
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        if (!_toPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedBuild())
        {
            if (!_runner.IsLookToVector(_buildingController.transform.position))
                _runner.LookTo(_buildingController.transform.position);
            _runner.SetAction(ActionType.Building);
            _buildingController.StartUpdate();
            return;
        }
        else if (_runner.IsHaveTask())
        {
            _buildingController.SetLevel(_level);
            _buildingController.RemoveTask(this);
            _runner.SetAction(ActionType.None);
            _runner.RemoveTask(this);
        }
    }
    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _finishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public string GetNameUid()
    {
        return $"#Building #{_buildingController.GetName}";
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Building);
    }
}

public class ResourceTask : ITask
{
    private PathTrack _toPath, _fromPath;
    private DateTime _miningFinishTime;
    private ITaskRunner _runner;
    private ResourceObject _resource;
    private UIManager _uiManager;
    public ResourceTask(List<Vector3> path, ITaskRunner worker, ResourceObject resource, UIManager uiManager, List<Vector3> pathFrom = null)
    {
        _runner = worker;
        _resource = resource;
        _uiManager = uiManager;
        _toPath = new(path, GameSettings.CharacterSpeed);
        _miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(resource.MiningTime);
        if (pathFrom == null)
            _fromPath = null;
        else
            _fromPath = new(pathFrom, GameSettings.CharacterSpeed, _miningFinishTime);
    }

    public void StartTask()
    {
        _runner.SetTask(this);
    }

    public bool IsStartTask()
    {
        return _runner.IsHaveTask(this);
    }

    public string GetLogInfo()
    {
        if (_fromPath != null)
            return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}, FromPath: {_fromPath.GetLogInfo()}. ";
        else
            return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime;
        if (_fromPath != null)
            totalTime = _fromPath.TimeStamp.StartTime - _toPath.TimeStamp.FinishTime;
        else
            totalTime = _miningFinishTime - _toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public DateTime GetFinishTime()
    {
        return _fromPath != null ? _fromPath.TimeStamp.FinishTime : _miningFinishTime;
    }

    private bool IsFinishedMining()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _miningFinishTime;
    }

    private bool IsMining()
    {
        return _toPath.IsFinished() && !IsFinishedMining();
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return _resource.IsExtracted() && !_runner.IsHaveTask() && (_fromPath == null || currentTime >= _fromPath.TimeStamp.FinishTime);
    }

    private ActionType GetActionType()
    {
        if (IsMining())
            return _resource.GetActionType();
        return ActionType.None;
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!IsStartTask())
            StartTask();

        if (!_toPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedMining())
        {
            _runner.SetAction(GetActionType());
            return;
        }
        else if (!_resource.IsExtracted())
        {
            _runner.SetAction(GetActionType());
            _resource.Extract();
        }
        else if (_fromPath != null && !_fromPath.IsFinished())
        {
            _runner.SetPositionWithRotation(_fromPath.GetCurrentPosition());
            return;
        }
        else if (_runner.IsHaveTask())
        {
            _runner.RemoveTask(this);
        }
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = _miningFinishTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return IsMining();
    }

    public string GetNameUid()
    {
        return "ResourceExtraction";
    }

    public Sprite GetIcon()
    {
        if (!IsFinishedMining())
            return _uiManager.GetResourceSprite(_resource.Type);
        else
            return _uiManager.SquadReturnIcon;
    }
}

public class PathTrack : IGetLogInformation
{
    public TimeStamp TimeStamp;
    public List<Vector3> Path;
    private float[] _segmentProgress;
    public PathTrack(List<Vector3> path, float speed, DateTime? startTime = null)
    {
        if (path == null || path.Count < 2)
            throw new ArgumentException("Path must contain at least 2 points");

        if (speed <= 0)
            throw new ArgumentException("Speed must be greater than 0");

        Path = path;
        CalculateSegmentProgress();
        float travelTime = TimeManager.CalculatePathTime(path, speed);

        TimeStamp = new TimeStamp();
        TimeStamp.StartTime = startTime ?? DateTime.UtcNow;
        TimeStamp.FinishTime = TimeStamp.StartTime.AddSeconds(travelTime);
    }

    public string GetLogInfo()
    {
        string path = "";
        foreach (Vector3 pos in Path)
            path += $"{pos},";

        return $"PathTask : path {path}, TimeStamp {TimeStamp.GetLogInfo()} ";
    }

    private void CalculateSegmentProgress()
    {
        _segmentProgress = new float[Path.Count - 2];
        float totalDistance = ManagerTerrainGrid.CalculatePathDistance(Path);

        for (int i = 0; i < _segmentProgress.Length; i++)
        {
            float segmentDistance = Vector3.Distance(Path[i], Path[i + 1]);
            float prevSegmentProgress = i > 0 ? _segmentProgress[i - 1] : 0;
            float segmentProgress = segmentDistance / totalDistance + prevSegmentProgress;
            _segmentProgress[i] = segmentProgress;
        }
    }

    public bool IsFinished()
    {
        return DateTime.UtcNow >= TimeStamp.FinishTime;
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan elapsedTime = currentTime - TimeStamp.StartTime;
        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / TimeStamp.Duration.TotalSeconds));
    }

    public Vector3 GetCurrentPosition()
    {
        float progress = GetProgress();
        return GetPositionAtProgress(progress);
    }

    private Vector3 GetPositionAtProgress(float progress)
    {
        if (Path == null || Path.Count == 0) return Vector3.zero;
        if (progress >= 1f) return Path[Path.Count - 1];
        if (progress <= 0f) return Path[0];

        float prevProgress, segmentLocalProgress;
        if (_segmentProgress.Length > 0 && _segmentProgress[_segmentProgress.Length - 1] > progress)
        {
            int nextSegmentIndex = FindNextSegmentIndex(progress);
            prevProgress = nextSegmentIndex > 0 ? _segmentProgress[nextSegmentIndex - 1] : 0f;
            float currentSegmentProgress = _segmentProgress[nextSegmentIndex];

            segmentLocalProgress = (progress - prevProgress) / (currentSegmentProgress - prevProgress);
            return Vector3.Lerp(Path[nextSegmentIndex], Path[nextSegmentIndex + 1], segmentLocalProgress);
        }

        prevProgress = _segmentProgress.Length > 0 ? _segmentProgress[_segmentProgress.Length - 1] : 0;
        segmentLocalProgress = (progress - prevProgress) / (1 - prevProgress);
        return Vector3.Lerp(Path[Path.Count - 2], Path[Path.Count - 1], segmentLocalProgress);
    }

    private int FindNextSegmentIndex(float progress)
    {
        for (int i = 0; i < _segmentProgress.Length; i++)
        {
            if (progress <= _segmentProgress[i])
                return i;
        }

        return _segmentProgress.Length - 1;
    }
}

[System.Serializable]
public class TimeStamp : IGetLogInformation
{
    public DateTime StartTime;
    public DateTime FinishTime;
    public TimeSpan Duration => FinishTime - StartTime;

    public string GetLogInfo()
    {
        return $"StartTime : {StartTime}, FinishTime {FinishTime}. ";
    }
}
