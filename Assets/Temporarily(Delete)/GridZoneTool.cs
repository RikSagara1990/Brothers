using UnityEditor;
using UnityEngine;

public class CustomGridTool : EditorWindow
{
    private GridZone _gridZone;
    private ManagerTerrainGrid _currentManagerTerrainGrid;

    [MenuItem("GoldenBoy/Grid/CustomGridTool")]
    private static void CreateWindow()
    {
        CustomGridTool window = GetWindow<CustomGridTool>();
        window.FindManagerTerrainGrid();
        window.Show();
        window.titleContent.text = "CustomGridTool";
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

        _gridZone = (GridZone)EditorGUILayout.ObjectField("Grid Zone", _gridZone, typeof(GridZone), true);
        if (_gridZone != null)
        {
            if (GUILayout.Button("ShowGridZone"))
            {
                ShowGrid();
                ShowGridZone();
            }
        }
    }

    private void ShowGridZone()
    {
        _currentManagerTerrainGrid.SetActiveGridZone(_gridZone, true);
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
