using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class PathTrack : IGetLogInformation, IToJson, IFromJson
{
    public TimeStamp TimeStamp;
    public List<Vector3> Path;
    private float[] _segmentProgress;
    [Inject] private ManagerTerrainGrid _managerTerrainGrid;

    public void Initialize(List<Vector3> path, float speed, DateTime? startTime = null)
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

    public void Initialize(Vector3 startPos, Vector3 toPos, float speed, DateTime? startTime = null)
    {
        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(startPos, toPos, true);
        Initialize(path, speed, startTime);
    }

    public void Initialize(JObject jobject)
    {
        FromJson(jobject);
    }

    public string GetLogInfo()
    {
        string path = "";
        foreach (Vector3 pos in Path)
            path += $"{pos},";

        return $"PathTask : path {path}, TimeStamp {TimeStamp.GetLogInfo()} ";
    }

    public JObject ToJson()
    {
        JObject jobject = new JObject();
        jobject["startPos"] = new JArray { Path[0].x, Path[0].z };
        jobject["toPos"] = new JArray { Path[Path.Count - 1].x, Path[Path.Count - 1].z };
        jobject["startTime"] = TimeStamp.StartTime.ToUnixTimestamp();
        return jobject;
    }

    public void FromJson(JObject jobject)
    {
        if (Path == null)
        {
            Vector3 startPos = new Vector3(jobject["startPos"][0].Value<float>(), 0, jobject["startPos"][1].Value<float>());
            Vector3 toPos = new Vector3(jobject["toPos"][0].Value<float>(), 0, jobject["toPos"][1].Value<float>());
            Path = _managerTerrainGrid.GetPathOnVectors(startPos, toPos, true);
        }
        if (TimeStamp == null || TimeStamp.StartTime == default)
        {
            TimeStamp = new TimeStamp();
            long startTimeUnix = jobject["startTime"].Value<long>();
            TimeStamp.StartTime = startTimeUnix.FromUnixTimestamp();
            float travelTime = TimeManager.CalculatePathTime(Path, GameSettings.CharacterSpeed);
            TimeStamp.FinishTime = TimeStamp.StartTime.AddSeconds(travelTime);
        }
        if (_segmentProgress == null)
            CalculateSegmentProgress();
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
