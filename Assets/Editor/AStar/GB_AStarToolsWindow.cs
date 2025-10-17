using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GB_AStarToolsWindow : EditorWindow
{
    private TerrainGrid _currentTerainGrid = null;
    private ManagerTerrainGrid _currentManagerTerrainGrid;
    private Vector2 _nodeSize = new Vector2(3, 3);
    private float _walkingAngle = 30f;
    private bool _calculateNodeCorner;
    private bool _showOccupie;
    private bool _calculateStaticOccupations;
    private List<NodeView> _removeNodeView = new List<NodeView>();

    [MenuItem("GoldenBoy/Grid/A*")]
    private static void CreateWindow()
    {
        GB_AStarToolsWindow window = GetWindow<GB_AStarToolsWindow>();
        window.LoadTerrainGrid();
        window.FindManagerTerrainGrid();
        if (window._currentManagerTerrainGrid && window._currentTerainGrid)
            window._currentManagerTerrainGrid.SetTerrainGrid(window._currentTerainGrid);
        window.Show();
        window.titleContent.text = "A* Tools";
    }

    private void OnGUI()
    {
        GUIStyle statusStyleError = new GUIStyle(EditorStyles.label);
        statusStyleError.normal.textColor = Color.red;
        if (!Terrain.activeTerrain)
        {
            GUILayout.Label("Missing active terrain!", statusStyleError);
            return;
        }

        if (!_currentTerainGrid)
        {

            if (!TerrainLayerTypes.IsHaveTerrainLayerTypesInResource())
            {
                GUILayout.Label($"Missin file in Resources/{TerrainLayerTypes.TerrainLayerTypesPath}", statusStyleError);
                GUILayout.Label("Create it from AssetsMenu \"A*/TerrainLayerTypes\"");
            }
            else if (TerrainLayerTypes.ForceInit().Count > 0)
            {
                GUILayout.Label($"Check errors in Resources/{TerrainLayerTypes.TerrainLayerTypesPath}", statusStyleError);
            }
            else
            {
                GUILayout.Label("Missing Terrain Grid for current active scene!", statusStyleError);


                _nodeSize = EditorGUILayout.Vector2Field("Node size :", value: _nodeSize);
                _walkingAngle = EditorGUILayout.FloatField("Walking angle :", value: _walkingAngle);
                _calculateNodeCorner = EditorGUILayout.Toggle("Calculate node corners :", value: _calculateNodeCorner);
                _calculateStaticOccupations = EditorGUILayout.Toggle("Calculate Static Occupations :", value: _calculateStaticOccupations);
                if (GUILayout.Button("Create Terrain Grid"))
                {
                    CreateGrid();
                    FindManagerTerrainGrid();
                    if (_currentManagerTerrainGrid)
                        _currentManagerTerrainGrid.SetTerrainGrid(_currentTerainGrid);
                    else
                        CreateManager();

                    ShowGrid();
                }
            }
        }
        else
        {
            GUILayout.Label(_currentTerainGrid.name);

            _nodeSize = EditorGUILayout.Vector2Field("Node size :", value: _nodeSize);
            _walkingAngle = EditorGUILayout.FloatField("Walking angle :", value: _walkingAngle);
            _calculateNodeCorner = EditorGUILayout.Toggle("Calculate node corners :", value: _calculateNodeCorner);
            _calculateStaticOccupations = EditorGUILayout.Toggle("Calculate Static Occupations :", value: _calculateStaticOccupations);

            if (GUILayout.Button("Update Grid"))
            {
                if (_currentManagerTerrainGrid.IsShowGrid)
                    _currentManagerTerrainGrid.HideGrid();

                _currentTerainGrid.CalculateGrid(Terrain.activeTerrain, _nodeSize, _walkingAngle, _calculateNodeCorner, _calculateStaticOccupations);
                ShowGrid();
            }

            if (_currentManagerTerrainGrid)
            {
                if (_currentManagerTerrainGrid.IsShowGrid)
                {
                    if (GUILayout.Button("Hide Grid"))
                        _currentManagerTerrainGrid.HideGrid();

                    EditorGUILayout.Space();
                    DrawDragDropList("Remove Node Views", _removeNodeView);
                    if (_removeNodeView.Count > 0)
                        if (GUILayout.Button("Remove Nodes"))
                        {
                            RemoveNodes();
                            ShowGrid(_showOccupie);
                        }
                }
                else
                {
                    _showOccupie = EditorGUILayout.Toggle("Show Occupie:", value: _showOccupie);
                    if (GUILayout.Button("Show Grid"))
                    {
                        ShowGrid(_showOccupie);
                    }


                }
                if (GUILayout.Button("Clear nodeViewPool"))
                    _currentManagerTerrainGrid.ClearNodeViewPool();
            }
            else
            {
                GUILayout.Label("Missing ManagerTerrainGrid!", statusStyleError);
                if (GUILayout.Button("Create ManagerTerrainGrid"))
                    CreateManager();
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

    private void RemoveNodes()
    {
        foreach (NodeView nodeView in _removeNodeView)
            nodeView.DeleteNode();
        _removeNodeView.Clear();
    }

    public void ShowGrid(bool showOccupie = false)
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
        _currentManagerTerrainGrid.ShowGrid(visibleBounds, showOccupie);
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

    private void CreateGrid()
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.IsValid())
        {
            Debug.LogWarning("Missing active scene!");
            return;
        }

        if (!Terrain.activeTerrain)
        {
            Debug.LogWarning("Missing active terrain!");
            return;
        }

        if (!System.IO.Directory.Exists($"Assets/Resources/{TerrainGrid.PathToResources}"))
            System.IO.Directory.CreateDirectory($"Assets/Resources/{TerrainGrid.PathToResources}");

        _currentTerainGrid = Extensions.EditorMethodsWrapper.CreateObjectInstance<TerrainGrid>(activeScene.name, TerrainGrid.PathToResources);
        _currentTerainGrid.CalculateGrid(Terrain.activeTerrain, _nodeSize, _walkingAngle, _calculateNodeCorner, _calculateStaticOccupations);
    }

    private void CreateManager()
    {
        GameObject ManagerTerrainGridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scripts/AStar/ManagerTerrainGrid.prefab");
        if (ManagerTerrainGridPrefab)
        {
            GameObject ManagerTerrainGridGo = (GameObject)PrefabUtility.InstantiatePrefab(ManagerTerrainGridPrefab);
            _currentManagerTerrainGrid = ManagerTerrainGridGo.GetComponent<ManagerTerrainGrid>();
            _currentManagerTerrainGrid.SetTerrainGrid(_currentTerainGrid);
        }
    }

    private void LoadTerrainGrid()
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.IsValid())
        {
            Debug.LogWarning("Missing active scene!");
        }

        _currentTerainGrid = Resources.Load<TerrainGrid>($"{TerrainGrid.PathToResources}/{activeScene.name}");
        if (_currentTerainGrid)
        {
            _nodeSize = _currentTerainGrid.NodeSize;
            _walkingAngle = _currentTerainGrid.WalkingAngle;
            _calculateNodeCorner = _currentTerainGrid.CalculateNodeCorners;
        }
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

    private void OnDestroy()
    {
        if (_currentManagerTerrainGrid)
        {
            _currentManagerTerrainGrid.ClearNodeViewPool();
        }
    }
}
