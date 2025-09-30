using System;
using System.Collections.Generic;
using UnityEngine;

public class ResourceTask : ITask
{
    public PathTask toPath, fromPath;
    public WorkerController Worker;
    public ResourceObject Resource;
    public ResourceTask(List<Vector3> path, WorkerController worker, ResourceObject resource)
    {
        foreach (Vector3 item in path)
        {
            Debug.Log(item);
        }

        Worker = worker;
        Resource = resource;
        toPath = new(path, MovingViewController.Speed);
        DateTime miningFinishTime = toPath.TimeStamp.FinishTime.AddSeconds(resource.MiningTime);
        List<Vector3> fromPathList = new List<Vector3>(path);
        fromPathList.Reverse();
        fromPath = new(fromPathList, MovingViewController.Speed, miningFinishTime);
    }

    public void Finish()
    {
        if (!Resource.IsExtracted())
            Resource.Extract();

        if (Worker.IsViewActive)
            Worker.RemoveTask();
    }

    public float GetProgress()
    {
        if (IsFinished()) return 1f;

        DateTime currentTime = DateTime.UtcNow;
        TimeSpan totalTime = fromPath.TimeStamp.StartTime - toPath.TimeStamp.FinishTime;
        TimeSpan elapsedTime = currentTime - toPath.TimeStamp.FinishTime;

        return Mathf.Clamp01((float)(elapsedTime.TotalSeconds / totalTime.TotalSeconds));
    }

    public bool IsFinishedMining()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= fromPath.TimeStamp.StartTime;
    }

    public bool IsMining()
    {
        return toPath.IsFinished() && !IsFinishedMining();
    }

    public bool IsFinished()
    {
        DateTime currentTime = DateTime.UtcNow;
        return currentTime >= fromPath.TimeStamp.FinishTime;
    }

    public void StartTask()
    {
        Worker.SetTask(this);
    }

    private ActionType GetActionType()
    {
        if (IsMining())
            return Resource.GetActionType();
        return ActionType.None;
    }

    public void UpdateTask()
    {
        if (IsFinished())
            return;

        if (!toPath.IsFinished())
        {
            Worker.SetPositionWithRotation(toPath.GetCurrentPosition());
            return;
        }
        else if (!IsFinishedMining())
        {
            Worker.Do(GetActionType());
            return;
        }
        else if (!Resource.IsExtracted())
        {
            Worker.Do(GetActionType());
            Resource.Extract();
        }
        else if (!fromPath.IsFinished())
        {
            if (!Resource.IsExtracted())
                Resource.Extract();

            Worker.SetPositionWithRotation(fromPath.GetCurrentPosition());
            return;
        }
    }

    public double GetRemainingTimeInSecond()
    {
        TimeSpan remaining = fromPath.TimeStamp.StartTime - DateTime.UtcNow;
        return Math.Max(0, remaining.TotalSeconds);
    }
}

public class PathTask
{
    public TimeStamp TimeStamp;
    public List<Vector3> Path;
    private float[] _segmentProgress;
    public PathTask(List<Vector3> path, float speed, DateTime? startTime = null)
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

    private void CalculateSegmentProgress()
    {
        _segmentProgress = new float[Path.Count - 2];
        float totalDistance = ManagerTerrainGrid.CalculatePathDistance(Path);

        for (int i = 0; i < _segmentProgress.Length; i++)
        {
            float segmentDistance = Vector3.Distance(Path[i], Path[i + 1]);
            float prevSegmentProgress = i > 0 ? _segmentProgress[i] : 0;
            float segmentProgress = (prevSegmentProgress + segmentDistance) / totalDistance;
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
public class TimeStamp
{
    public DateTime StartTime;
    public DateTime FinishTime;
    public TimeSpan Duration => FinishTime - StartTime;
}

[System.Serializable]
public class ActionTask
{
    public ActionType ActionType;
    public string actionData;
}
