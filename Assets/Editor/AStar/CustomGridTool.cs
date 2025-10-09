using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEditor;
using UnityEngine;

public class CustomOccupieTool : EditorWindow
{
    private CustomOccupieNode _customOccupieNode;
    private ManagerTerrainGrid _currentManagerTerrainGrid;
    private List<NodeView> _removeNodeView = new List<NodeView>();
    private List<NodeView> _addNodeView = new List<NodeView>();

    [MenuItem("GoldenBoy/Grid/CustomOccupieTool")]
    private static void CreateWindow()
    {
        CustomOccupieTool window = GetWindow<CustomOccupieTool>();
        window.FindManagerTerrainGrid();
        window.Show();
        window.titleContent.text = "CustomOccupieTool";
    }

    private void OnGUI()
    {
        GUIStyle statusStyleError = new GUIStyle(EditorStyles.label);
        statusStyleError.normal.textColor = Color.red;
        if (!_currentManagerTerrainGrid)
        {
            GUILayout.Label("Missing ManagerTerrainGrid!", statusStyleError);
            return;
        }

        _customOccupieNode = (CustomOccupieNode)EditorGUILayout.ObjectField("Building View", _customOccupieNode, typeof(CustomOccupieNode), true);
        if (_customOccupieNode != null)
        {
            if (GUILayout.Button("ShowGrid"))
            {
                ShowGrid();
                if (_customOccupieNode.GetLocalOccupiedGridPositios() != null)
                    ShowOccupieNodes();
            }
            else
            {
                DrawDragDropList("Remove Node Views", _removeNodeView);
                EditorGUILayout.Space();
                DrawDragDropList("Add Node Views", _addNodeView);

                if (_removeNodeView.Count > 0 || _addNodeView.Count > 0)
                    if (GUILayout.Button("Update OccupiedNode"))
                    {
                        UpdateOccupiedNode();
                        ShowGrid();
                        ShowOccupieNodes();
                    }

                if (GUILayout.Button("Calculate SpriteBounds"))
                {
                    ShowGrid();
                    CalculateSpriteBounds();
                    ShowOccupieNodes();
                }
                if (GUILayout.Button("Set values in prefab"))
                {
                    SetValuesInPrefab();
                }
            }
        }
    }

    private void DrawDragDropList(string label, List<NodeView> list)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

        Rect dropArea = GUILayoutUtility.GetRect(0, 50, GUILayout.ExpandWidth(true));
        GUI.Box(dropArea, "Move here NodeViews", EditorStyles.helpBox);

        Event evt = Event.current;
        if (dropArea.Contains(evt.mousePosition))
        {
            if (evt.type == EventType.DragUpdated)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                evt.Use();
            }
            else if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();

                foreach (Object draggedObject in DragAndDrop.objectReferences)
                {
                    if (draggedObject is GameObject gameObject)
                    {
                        NodeView nodeView = gameObject.GetComponent<NodeView>();
                        if (nodeView != null && !list.Contains(nodeView))
                        {
                            list.Add(nodeView);
                        }
                    }
                    else if (draggedObject is NodeView nodeView)
                    {
                        if (!list.Contains(nodeView))
                        {
                            list.Add(nodeView);
                        }
                    }
                }
                evt.Use();
            }
        }

        for (int i = 0; i < list.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            list[i] = (NodeView)EditorGUILayout.ObjectField(list[i], typeof(NodeView), true);
            if (GUILayout.Button("X", GUILayout.Width(20)))
            {
                list.RemoveAt(i);
                i--;
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void UpdateOccupiedNode()
    {
        Vector2Int parentGridPos = _currentManagerTerrainGrid.Vector3ToGridPos(_customOccupieNode.GetParentPosition());
        List<Vector2Int> localOccupiedGridPositions = _customOccupieNode.GetLocalOccupiedGridPositios();
        foreach (NodeView nodeView in _removeNodeView)
        {
            Vector2Int localPos = nodeView.GetGridPosition - parentGridPos;
            if (nodeView != null && localOccupiedGridPositions.Contains(localPos))
                localOccupiedGridPositions.Remove(localPos);
        }
        _removeNodeView.Clear();

        foreach (NodeView nodeView in _addNodeView)
        {
            Vector2Int localPos = nodeView.GetGridPosition - parentGridPos;
            if (nodeView != null && !localOccupiedGridPositions.Contains(localPos))
                localOccupiedGridPositions.Add(nodeView.GetGridPosition - parentGridPos);
        }
        _addNodeView.Clear();
        _customOccupieNode.SetLocalOccupiedGridPositios(localOccupiedGridPositions);


    }

    private void SetValuesInPrefab()
    {
        if (_customOccupieNode == null) return;

        if (!PrefabUtility.IsPartOfPrefabInstance(_customOccupieNode.gameObject))
        {
            Debug.Log("Object is not a prefab instance");
            return;
        }

        GameObject prefabAsset = PrefabUtility.GetCorrespondingObjectFromOriginalSource(_customOccupieNode.gameObject);
        if (prefabAsset == null)
        {
            Debug.LogError("Failed to get prefab asset");
            return;
        }

        CustomOccupieNode prefabNode = prefabAsset.GetComponent<CustomOccupieNode>();
        if (prefabNode == null)
        {
            Debug.LogError("Prefab doesn't have CustomOccupieNode component");
            return;
        }

        CopyValuesToPrefab(_customOccupieNode, prefabNode);

        EditorUtility.SetDirty(prefabAsset);
        AssetDatabase.SaveAssets();

        Debug.Log($"Values successfully set to prefab: {prefabAsset.name}");
    }

    private void CopyValuesToPrefab(CustomOccupieNode source, CustomOccupieNode target)
    {
        Undo.RecordObject(target, "Set Prefab Values");

        if (source.GetLocalOccupiedGridPositios() != null)
        {
            target.SetLocalOccupiedGridPositios(source.GetLocalOccupiedGridPositios());
        }
    }

    private void ShowOccupieNodes()
    {
        _currentManagerTerrainGrid.SetActiveOccupiedNodeObject(_customOccupieNode, true);
    }

    private void CalculateSpriteBounds()
    {
        List<SpriteRenderer> spriteRenderers = Extensions.GetComponentsInChildrenOnly<SpriteRenderer>(_customOccupieNode.transform);
        HashSet<Vector2Int> dictOccupiedNode = new();
        List<Vector2Int> localOccupiedGridPositions = new();
        Vector2Int parentGridPos = _currentManagerTerrainGrid.Vector3ToGridPos(_customOccupieNode.GetParentPosition());
        foreach (SpriteRenderer spriteRenderer in spriteRenderers)
        {
            Bounds worldBounds = spriteRenderer.bounds;

            Vector3[] corners = new Vector3[4];
            corners[0] = new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z);
            corners[1] = new Vector3(worldBounds.max.x, worldBounds.min.y, worldBounds.min.z);
            corners[2] = new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.max.z);
            corners[3] = new Vector3(worldBounds.max.x, worldBounds.min.y, worldBounds.max.z);

            Bounds terrainBounds = new Bounds();
            bool firstPoint = true;

            foreach (Vector3 corner in corners)
            {
                Vector3 projectedPoint = new Vector3(corner.x, 0, corner.z);

                if (firstPoint)
                {
                    terrainBounds = new Bounds(projectedPoint, Vector3.zero);
                    firstPoint = false;
                }
                else
                {
                    terrainBounds.Encapsulate(projectedPoint);
                }
            }

            Vector2Int minVector = _currentManagerTerrainGrid.Vector3ToGridPos(worldBounds.min);
            Vector2Int maxVector = _currentManagerTerrainGrid.Vector3ToGridPos(worldBounds.max);
            for (int x = minVector.x; x <= maxVector.x; x++)
            {
                for (int y = minVector.y; y < maxVector.y; y++)
                {
                    Vector2Int gridPos = new Vector2Int(x, y);
                    TerrainGrid.TerrainNode terrainNode = _currentManagerTerrainGrid.GetTerrainNode(gridPos);
                    if (!dictOccupiedNode.Contains(gridPos) && terrainNode != null)
                    {
                        dictOccupiedNode.Add(gridPos);
                        localOccupiedGridPositions.Add(gridPos - parentGridPos);
                    }
                }
            }
        }
        _customOccupieNode.SetLocalOccupiedGridPositios(localOccupiedGridPositions);
    }

    private void FindManagerTerrainGrid()
    {
        ManagerTerrainGrid[] allManagers = Resources.FindObjectsOfTypeAll<ManagerTerrainGrid>();
        foreach (ManagerTerrainGrid manager in allManagers)
        {
            GameObject managerGo = manager.gameObject;
            if (managerGo.scene.IsValid() && !EditorUtility.IsPersistent(managerGo) &&
            (managerGo.hideFlags == HideFlags.None || managerGo.hideFlags == HideFlags.HideInHierarchy))
            {
                _currentManagerTerrainGrid = manager;
                return;
            }
        }
    }

    public void ShowGrid()
    {
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
        {
            Debug.Log("No active scene view");
            return;
        }

        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.Log("No terrain in scene");
            return;
        }

        CalculateVisibleTerrainBounds(sceneView, terrain, out Bounds visibleBounds);
        _currentManagerTerrainGrid.ShowGrid(visibleBounds);
    }

    private void CalculateVisibleTerrainBounds(SceneView sceneView, Terrain terrain, out Bounds bounds)
    {
        bounds = new Bounds();
        var terrainData = terrain.terrainData;
        if (terrainData == null) return;

        Camera cam = sceneView.camera;
        Vector3 terrainPos = terrain.transform.position;
        Vector3 terrainSize = terrainData.size;

        Vector3[] worldCorners = new Vector3[4];

        worldCorners[0] = GetWorldPointOnTerrain(cam, new Vector3(0, 0, cam.farClipPlane), terrain);
        worldCorners[1] = GetWorldPointOnTerrain(cam, new Vector3(1, 0, cam.farClipPlane), terrain);
        worldCorners[2] = GetWorldPointOnTerrain(cam, new Vector3(0, 1, cam.farClipPlane), terrain);
        worldCorners[3] = GetWorldPointOnTerrain(cam, new Vector3(1, 1, cam.farClipPlane), terrain);

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;

        foreach (Vector3 corner in worldCorners)
        {
            if (corner.x < minX) minX = corner.x;
            if (corner.x > maxX) maxX = corner.x;
            if (corner.z < minZ) minZ = corner.z;
            if (corner.z > maxZ) maxZ = corner.z;
        }

        minX = Mathf.Clamp(minX, terrainPos.x, terrainPos.x + terrainSize.x);
        maxX = Mathf.Clamp(maxX, terrainPos.x, terrainPos.x + terrainSize.x);
        minZ = Mathf.Clamp(minZ, terrainPos.z, terrainPos.z + terrainSize.z);
        maxZ = Mathf.Clamp(maxZ, terrainPos.z, terrainPos.z + terrainSize.z);

        Vector3 center = new Vector3((minX + maxX) * 0.5f, terrainPos.y, (minZ + maxZ) * 0.5f);
        Vector3 size = new Vector3(maxX - minX, 0.1f, maxZ - minZ);

        bounds = new Bounds(center, size);
    }

    private Vector3 GetWorldPointOnTerrain(Camera cam, Vector3 viewportPoint, Terrain terrain)
    {
        Ray ray = cam.ViewportPointToRay(viewportPoint);
        Plane terrainPlane = new Plane(Vector3.up, terrain.transform.position);

        if (terrainPlane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }

        return ray.GetPoint(cam.farClipPlane);
    }

    private void OnDestroy()
    {
        if (_currentManagerTerrainGrid)
        {
            _currentManagerTerrainGrid.ClearNodeViewPool();
        }
    }
}
