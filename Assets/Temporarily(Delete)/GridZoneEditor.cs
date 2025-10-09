#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GridZone))]
public class GridZoneEditor : Editor
{
    private GridZone zone;
    
    void OnEnable()
    {
        zone = (GridZone)target;
    }
    
    void OnSceneGUI()
    {
        for (int i = 0; i < zone.localPoints.Count; i++)
        {
            EditorGUI.BeginChangeCheck();
            
            Vector3 worldPos = zone.transform.TransformPoint(zone.localPoints[i]);
            Vector3 newWorldPos = Handles.PositionHandle(worldPos, Quaternion.identity);
            
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(zone, "Move Zone Point");
                zone.localPoints[i] = zone.transform.InverseTransformPoint(newWorldPos);
            }
            
            Handles.Label(worldPos, $"Point {i}");
        }
        
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(10, 10, 200, 100));
        
        if (GUILayout.Button("Add Point"))
        {
            Undo.RecordObject(zone, "Add Point");
            Vector3 newPoint = zone.localPoints.Count > 0 ? 
                zone.localPoints[zone.localPoints.Count - 1] + new Vector3(1, 0, 0) : 
                Vector3.zero;
            zone.localPoints.Add(newPoint);
        }
        
        if (GUILayout.Button("Delete Last"))
        {
            if (zone.localPoints.Count > 0)
            {
                Undo.RecordObject(zone, "Delete Point");
                zone.localPoints.RemoveAt(zone.localPoints.Count - 1);
            }
        }
        
        GUILayout.EndArea();
        Handles.EndGUI();
    }
}
#endif