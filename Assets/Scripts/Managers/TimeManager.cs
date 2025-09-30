using System.Collections.Generic;
using UnityEngine;

public class TimeManager
{
    public static float CalculatePathTime(List<Vector3> path, float speed)
    {
        if (path == null || path.Count < 2)
            return 0f;

        if (speed <= 0)
        {
            Debug.LogWarning("Speed must be greater than 0");
            return Mathf.Infinity;
        }

        return ManagerTerrainGrid.CalculatePathDistance(path) / speed;
    }

    public static List<Vector3> GetPositionAtTime(List<Vector3> path, float speed, float elapsedTime)
    {
        if (path == null || path.Count == 0 || speed <= 0)
            return null;

        if (elapsedTime <= 0)
            return new List<Vector3> { path[0] };

        float totalTime = CalculatePathTime(path, speed);
        if (elapsedTime >= totalTime)
            return new List<Vector3> { path[path.Count - 1] };

        float remainingTime = elapsedTime;
        List<Vector3> resultPath = new List<Vector3>{path[0]};

        for (int i = 1; i < path.Count && remainingTime > 0; i++)
        {
            float segmentDistance = Vector3.Distance(path[i - 1], path[i]);
            float segmentTime = segmentDistance / speed;

            if (segmentTime <= remainingTime)
            {
                resultPath.Add(path[i]);
                remainingTime -= segmentTime;
            }
            else
            {
                float ratio = remainingTime / segmentTime;
                Vector3 partialPosition = Vector3.Lerp(path[i - 1], path[i], ratio);
                resultPath.Add(partialPosition);
                remainingTime = 0;
            }
        }

        return resultPath;
    }
}
