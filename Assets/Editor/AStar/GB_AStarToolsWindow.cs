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

    [MenuItem("GoldenBoy/A*")]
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

            if (GUILayout.Button("Update Grid"))
            {
                if (_currentManagerTerrainGrid.IsShowGrid)
                    _currentManagerTerrainGrid.HideGrid();

                _currentTerainGrid.CalculateGrid(Terrain.activeTerrain, _nodeSize, _walkingAngle, _calculateNodeCorner);
                ShowGrid();
            }

            if (_currentManagerTerrainGrid)
            {
                if (_currentManagerTerrainGrid.IsShowGrid)
                {
                    if (GUILayout.Button("Hide Grid"))
                        _currentManagerTerrainGrid.HideGrid();
                }
                else
                {
                    if (GUILayout.Button("Show Grid"))
                    {
                        ShowGrid();
                    }

                }
            }
            else
            {
                GUILayout.Label("Missing ManagerTerrainGrid!", statusStyleError);
                if (GUILayout.Button("Create ManagerTerrainGrid"))
                    CreateManager();
            }
        }
    }

    private void ShowGrid()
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

        Camera sceneCamera = sceneView.camera;

        CalculateVisibleTerrainBounds(sceneCamera, terrain, out Bounds visibleBounds);
        _currentManagerTerrainGrid.ShowGrid(visibleBounds);
    }

    private void CalculateVisibleTerrainBounds(Camera camera, Terrain terrain, out Bounds bounds)
    {
        bounds = new Bounds();
        bool firstHit = true;

        for (float x = 0; x <= 1; x += 0.1f)
        {
            for (float y = 0; y <= 1; y += 0.1f)
            {
                Ray ray = camera.ViewportPointToRay(new Vector3(x, y, 0));
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, Mathf.Infinity) &&
                    hit.collider.gameObject == terrain.gameObject)
                {
                    if (firstHit)
                    {
                        bounds = new Bounds(hit.point, Vector3.zero);
                        firstHit = false;
                    }
                    else
                    {
                        bounds.Encapsulate(hit.point);
                    }
                }
            }
        }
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
        _currentTerainGrid.CalculateGrid(Terrain.activeTerrain, _nodeSize, _walkingAngle, _calculateNodeCorner);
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
}
