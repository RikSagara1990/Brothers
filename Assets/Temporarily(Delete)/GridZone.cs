using System;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class GridZone : MonoBehaviour
{
    [Header("Точки зоны (в локальных координатах)")]
    public List<Vector3> localPoints = new List<Vector3>() {
        new Vector3(-2, 0, -2),
        new Vector3(-2, 0, 2),
        new Vector3(2, 0, 2),
        new Vector3(2, 0, -2)
    };

    [Header("Настройки отображения")]
    public Color zoneColor = new Color(1, 0, 0, 0.3f);
    public Color wireColor = Color.red;

    void OnDrawGizmos()
    {
        if (localPoints.Count < 2) return;

        Vector3[] worldPoints = GetWorldPoints();

        Gizmos.color = wireColor;
        for (int i = 0; i < worldPoints.Length; i++)
        {
            Vector3 current = worldPoints[i];
            Vector3 next = worldPoints[(i + 1) % worldPoints.Length];
            Gizmos.DrawLine(current, next);
        }

        if (worldPoints.Length >= 3)
        {
            Gizmos.color = zoneColor;
            Vector3 center = GetWorldCenter();
            for (int i = 0; i < worldPoints.Length; i++)
            {
                Vector3 current = worldPoints[i];
                Vector3 next = worldPoints[(i + 1) % worldPoints.Length];

                Gizmos.DrawLine(center, current);
                Gizmos.DrawLine(center, next);
            }
        }
    }

    public Vector3[] GetWorldPoints()
    {
        Vector3[] worldPoints = new Vector3[localPoints.Count];
        for (int i = 0; i < localPoints.Count; i++)
        {
            worldPoints[i] = transform.TransformPoint(localPoints[i]);
        }
        return worldPoints;
    }

    public List<Vector3> GetBounds()
    {
        return new List<Vector3>(GetWorldPoints());
    }

    Vector3 GetWorldCenter()
    {
        Vector3 center = Vector3.zero;
        foreach (Vector3 point in localPoints)
        {
            center += point;
        }
        return transform.TransformPoint(center / localPoints.Count);
    }

    public List<Vector2Int> GetBorderCells(ManagerTerrainGrid managerTerrainGrid)
    {
        HashSet<Vector2Int> allCells = new HashSet<Vector2Int>();
        Vector3[] worldPoints = GetWorldPoints();

        // Проходим по всему полигону и собираем ВСЕ ячейки
        for (int i = 0; i < worldPoints.Length; i++)
        {
            Vector3 start = worldPoints[i];
            Vector3 end = worldPoints[(i + 1) % worldPoints.Length];

            // Добавляем ячейки вершин и ребер
            allCells.Add(managerTerrainGrid.Vector3ToGridPos(start));
            allCells.Add(managerTerrainGrid.Vector3ToGridPos(end));

            // Линия между точками
            float distance = Vector3.Distance(start, end);
            int steps = Mathf.CeilToInt(distance / Mathf.Min(managerTerrainGrid.NodeSize.x, managerTerrainGrid.NodeSize.y));

            for (int j = 0; j <= steps; j++)
            {
                float t = (float)j / steps;
                Vector3 point = Vector3.Lerp(start, end, t);
                allCells.Add(managerTerrainGrid.Vector3ToGridPos(point));
            }
        }

        return new List<Vector2Int>(allCells);
    }

    private bool IsPointInPolygon(Vector3 point, Vector3[] polygon)
    {
        int polygonLength = polygon.Length;
        bool isInside = false;
        float x = point.x;
        float z = point.z;

        for (int i = 0, j = polygonLength - 1; i < polygonLength; j = i++)
        {
            float xi = polygon[i].x, zi = polygon[i].z;
            float xj = polygon[j].x, zj = polygon[j].z;

            bool intersect = ((zi > z) != (zj > z))
                && (x < (xj - xi) * (z - zi) / (zj - zi) + xi);

            if (intersect)
                isInside = !isInside;
        }

        return isInside;
    }
}