using UnityEngine;

public class NodeView : MonoBehaviour
{
    [SerializeField] private MeshRenderer _borderRenderer;
    [SerializeField] private Vector2Int _gridPosition;

    public void SetActive(bool active)
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(active);
    }

    public void ColorBorder(Material mat)
    {
        if (mat != null)
            _borderRenderer.material = mat;
    }

    public void Initialize(TerrainGrid terrainGrid, TerrainGrid.TerrainNode terrainNode)
    {
        transform.position = terrainNode.WorldPosition + new Vector3(0, 0.001F, 0);
        gameObject.SetActive(true);
        ColorBorder(terrainNode.TerrainNodeType.ViewMaterial);
        transform.localScale = terrainGrid.NodeSize;
        _gridPosition = terrainNode.GridPosition;
        gameObject.name = terrainNode.GridPosition.ToString();
    }

    public Vector2Int GetGridPosition => _gridPosition;

#if UNITY_EDITOR
    public void DeleteNode()
    {
        if (!gameObject.activeInHierarchy)
            return;

        ManagerTerrainGrid managerTerrainGrid = transform.parent.GetComponent<ManagerTerrainGrid>();
        if (managerTerrainGrid)
            managerTerrainGrid.DeleteTerainNode(_gridPosition);

        SetActive(false);
    }
#endif
}
