using System;
using System.Collections.Generic;
using UnityEngine;

public class AttackTask : ITask
{
    private SquadController _attackingSquad;
    private SquadController _defendingSquad;
    private UIManager _uiManager;
    private TimeStamp _tampStamp;
    private BattleData _battleData;
    private int _currentHpIndex;
    public AttackTask(DateTime StartTime, SquadController attackingSquad, SquadController defendingSquad, UIManager uiManager, GameSettings gameSettings)
    {
        _attackingSquad = attackingSquad;
        _defendingSquad = defendingSquad;
        _uiManager = uiManager;
        _tampStamp.StartTime = StartTime;
        _battleData = gameSettings.CalculateBattle(attackingSquad, defendingSquad);
        double fightDuraction = _battleData.HealthLog.Count * GameSettings.AttackTimeInSecond;
        _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(fightDuraction);
    }

    public Sprite GetIcon()
    {
        return _uiManager.GetActionSprite(ActionType.Fight);
    }

    public string GetLogInfo()
    {
        return $"AttackTask: {_attackingSquad.GetUID()} to {_defendingSquad.GetUID()}";
    }

    public string GetNameUid()
    {
        return "AttackTask";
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
        double fightDuraction = _currentHpIndex + 1 * GameSettings.AttackTimeInSecond;
        return currentTime > _tampStamp.StartTime.AddSeconds(fightDuraction);
    }

    private void ShowChangeHelath()
    {
        DateTime currentTime = DateTime.UtcNow;
        double pastSeconds = (currentTime - _tampStamp.StartTime).TotalSeconds;
        _currentHpIndex = (int)(pastSeconds / GameSettings.AttackTimeInSecond);

    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _tampStamp.FinishTime && _battleData == null;
    }

    public bool IsNeedToUpdateTimerPanel()
    {
        return false;
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (IsNeedChangeHealth())
            ShowChangeHelath();
    }
}

// public class PlayerAttackTask : ITask
// {
//     private PlayerSquadController _playerSquad;
//     private SquadController _defendingSquad;
//     private SquadWalkTask _walkTask;
//     private UIManager _uiManager;
//     private TimeStamp _tampStamp;
//     private BattleData _battleData;
//     public PlayerAttackTask(PlayerSquadController playerSquad, SquadController defendingSquad, List<Vector3> path, UIManager uiManager, GameSettings gameSettings)
//     {
//         _uiManager = uiManager;
//         _playerSquad = playerSquad;
//         _defendingSquad = defendingSquad;
//         _walkTask = new(path, playerSquad, _uiManager);
//         _tampStamp = new TimeStamp();
//         _tampStamp.StartTime = _walkTask.GetFinishTime();
//         _battleData = gameSettings.CalculateBattle(playerSquad, defendingSquad)
//         _tampStamp.FinishTime = _tampStamp.StartTime.AddSeconds(GameSettings.FightTimeInSecond);
//     }

//     public Sprite GetIcon()
//     {
//         if (!_walkTask.IsFinished())
//             return _walkTask.GetIcon();

//         return _uiManager.GetActionSprite(ActionType.Fight);
//     }

//     public string GetLogInfo()
//     {
//         return $"PlayerAttackTask: {_playerSquad.GetUID()} to {_defendingSquad.GetUID()} in ";
//     }

//     public string GetNameUid()
//     {
//         return "PlayerAttackTask";
//     }

//     public float GetProgress()
//     {
//         throw new NotImplementedException();
//     }

//     public double GetRemainingTimeInSecond()
//     {
//         throw new NotImplementedException();
//     }

//     public bool IsFinished()
//     {
//         throw new NotImplementedException();
//     }

//     public bool IsNeedToUpdateTimerPanel()
//     {
//         throw new NotImplementedException();
//     }

//     public void UpdateTask()
//     {
//         throw new NotImplementedException();
//     }
// }

public class SquadReturnTask : SquadWalkTask
{
    private CharacterBridgehead _characterBridgehead;
    private PlayerSquadController _playerSquadController;
    public SquadReturnTask(List<Vector3> path, PlayerSquadController squadController, UIManager uiManager, CharacterBridgehead characterBridgehead)
        : base(path, squadController, uiManager)
    {
        _squadController = squadController;
        _uiManager = uiManager;
        _characterBridgehead = characterBridgehead;
        _playerSquadController = squadController;
        _toPath = new(path, GameSettings.CharacterSpeed);
        _squadController.transform.position = path[0];
        _squadController.SetTask(this);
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

    public SquadWalkTask(List<Vector3> path, SquadController squadController, UIManager uiManager)
    {
        _squadController = squadController;
        _uiManager = uiManager;
        _toPath = new(path, GameSettings.CharacterSpeed);
        _squadController.SetTask(this);
    }

    public virtual string GetLogInfo()
    {
        return $"SquadWalk: {_squadController.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
    }

    public virtual string GetNameUid()
    {
        return $"SquadWalk to {_toPath.Path[_toPath.Path.Count - 1]}";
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
        militaryYard.SetTask(this);
    }
    public string GetLogInfo()
    {
        return $"Train warriors: {_warriorModel.UID}, Count : {_count}, Runner: {_militaryYard.UID}, InBuilding: {_militaryYard.UID}, TimeInfo : {_tampStamp.GetLogInfo()}. ";
    }

    public string GetNameUid()
    {
        return $"Train warriors";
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

    public bool IsNeedToUpdateTimerPanel()
    {
        return !IsFinished();
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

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
    private CharacterTaskRunner _runner;
    private BuildingController _buildingController;
    private DateTime _finishTime;
    private int _level;
    private UIManager _uiManager;
    public BuildTask(List<Vector3> path, CharacterTaskRunner worker, BuildingController buildingController, int level, UIManager uiManager)
    {
        _runner = worker;
        _level = level;
        _buildingController = buildingController;
        _toPath = new(path, GameSettings.CharacterSpeed);
        _finishTime = _toPath.TimeStamp.FinishTime.AddSeconds(buildingController.GetUpdateTime());
        _uiManager = uiManager;
        _buildingController.SetTask(this);
        _runner.SetTask(this);
    }

    public string GetLogInfo()
    {
        return $"Build Building: {_buildingController.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}. ";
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
    private CharacterTaskRunner _runner;
    private ResourceObject _resource;
    private UIManager _uiManager;
    public ResourceTask(List<Vector3> path, CharacterTaskRunner worker, ResourceObject resource, UIManager uiManager, List<Vector3> pathFrom = null)
    {
        _runner = worker;
        _resource = resource;
        _uiManager = uiManager;
        _toPath = new(path, GameSettings.CharacterSpeed);
        DateTime miningFinishTime = _toPath.TimeStamp.FinishTime.AddSeconds(resource.MiningTime);
        List<Vector3> fromPathList;
        if (pathFrom == null)
        {
            fromPathList = new List<Vector3>(path);
            fromPathList.Reverse();
        }
        else
        {
            fromPathList = pathFrom;
        }
        _fromPath = new(fromPathList, GameSettings.CharacterSpeed, miningFinishTime);
        _runner.SetTask(this);
    }

    public string GetLogInfo()
    {
        return $"Resource: {_resource.UID}, Runner: {_runner.GetUID()}, ToPath: {_toPath.GetLogInfo()}, FromPath: {_fromPath.GetLogInfo()}. ";
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = _fromPath.TimeStamp.StartTime - _toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - _toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    private bool IsFinishedMining()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= _fromPath.TimeStamp.StartTime;
    }

    private bool IsMining()
    {
        return _toPath.IsFinished() && !IsFinishedMining();
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return _resource.IsExtracted() && !_runner.IsHaveTask() && currentTime >= _fromPath.TimeStamp.FinishTime;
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
        else if (!_fromPath.IsFinished())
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
        TimeSpan remaining = _fromPath.TimeStamp.StartTime - DateTime.UtcNow;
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
        return _uiManager.GetResourceSprite(_resource.Type);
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
