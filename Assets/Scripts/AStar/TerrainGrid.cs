using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(menuName = "A*/Terrain grid")]
public class TerrainGrid : ScriptableObject
{
    #region CustomClasses
    [System.Serializable]
    public class TerrainNode
    {
        public Vector2Int GridPosition;
        public TerrainLayerTypes.TerrainNodeType TerrainNodeType;
        public Vector3 WorldPosition;
        [SerializeReference]
        public List<TerrainNode> NearNodes = new();
    }
    #endregion CustomClasses

    public const string PathToResources = "AStar/TerrainGrids";

    [SerializeField] private Vector2 _nodeSize = new Vector2(3, 3);
    [SerializeField] private float _walkingAngle = 30f;
    [SerializeField] private bool _calculateNodeCorners = false;

    [SerializeField] private SerializedDictionary<Vector2Int, TerrainNode> _grid;

    [SerializeField]
    private List<Vector2Int> _possibleDirectionsForWorldWalking = new List<Vector2Int>()
        {
            Vector2Int.down, Vector2Int.left, Vector2Int.up, Vector2Int.right, Vector2Int.one, new(-1,1), new(1,-1), new(-1,-1)
        };
    private Vector2 _minTerrainPos;
    private Vector2 _maxTerrainPos;

    public Vector2 NodeSize => _nodeSize;
    public float WalkingAngle => _walkingAngle;
    public bool CalculateNodeCorners => _calculateNodeCorners;
    public List<Vector2Int> PossibleDirectionsForWorldWalking => _possibleDirectionsForWorldWalking;

    public void CalculateGrid(Terrain terrain, Vector2 nodeSize, float walkingAngle, bool calculateNodeCorners, bool calculateStaticOccupations)
    {
#if UNITY_EDITOR
        TerrainLayerTypes.ForceInit();
        _nodeSize = nodeSize;
        _walkingAngle = walkingAngle;
        _calculateNodeCorners = calculateNodeCorners;

        TerrainData terrainData = terrain.terrainData;
        Vector3 terrainSize = terrainData.size;
        Vector3 terrainPos = terrain.GetPosition();

        //get scan terrain and create nodes
        int alphamapWidth = terrainData.alphamapWidth;
        int alphamapHeight = terrainData.alphamapHeight;
        float[,,] mSplatmapData = terrainData.GetAlphamaps(0, 0, alphamapWidth, alphamapHeight);
        int mNumTextures = mSplatmapData.Length / (alphamapWidth * alphamapHeight);

        _minTerrainPos = new Vector2(terrainPos.x, terrainPos.z);
        _maxTerrainPos = new Vector2(terrainPos.x + terrainSize.x, terrainPos.z + terrainSize.z);

        List<Vector2Int> occupationPositions = new();
        if (calculateStaticOccupations)
        {
            List<CustomOccupieNode> allCustomOccupieNodes = ManagerTerrainGrid.FindAllCustomOccupieNodes();
            foreach (CustomOccupieNode customOccupieNode in allCustomOccupieNodes)
            {
                if (!customOccupieNode.IsStaticObject() || !customOccupieNode.IsNodeBlocking())
                    continue;
                Vector3 parentPos = customOccupieNode.GetParentPosition();
                Vector2 positionInNodeSize = new Vector2(parentPos.x / nodeSize.x, parentPos.z / nodeSize.y);
                Vector2Int parentGridPos = new Vector2Int(Mathf.RoundToInt(positionInNodeSize.x), Mathf.RoundToInt(positionInNodeSize.y));
                foreach (Vector2Int LocalOccupiedPosition in customOccupieNode.GetLocalOccupiedGridPositios())
                {
                    occupationPositions.Add(LocalOccupiedPosition + parentGridPos);
                }
            }
        }

        Vector2Int gridSize = new Vector2Int(Mathf.RoundToInt(terrainSize.x / _nodeSize.x), Mathf.RoundToInt(terrainSize.z / _nodeSize.y));
        _grid = new SerializedDictionary<Vector2Int, TerrainNode>();
        Dictionary<Vector2Int, TerrainNode> nodesByGridPosition = new Dictionary<Vector2Int, TerrainNode>();
        Vector2 halfNodeSize = _nodeSize / 2;

        //Scaning Terrain and created node
        for (int y = 0; y < gridSize.y; y++)
        {
            for (int x = 0; x < gridSize.x; x++)
            {
                Vector3 positionOnTerrain = new Vector3(x * _nodeSize.x + halfNodeSize.x, 0, y * _nodeSize.y + halfNodeSize.y);

                int layerIndex = GetActiveTerrainTextureIdx(positionOnTerrain);
                TerrainLayer layer = terrain.terrainData.terrainLayers[layerIndex];
                TerrainLayerTypes.TerrainNodeType nodeType = TerrainLayerTypes.GetNodeTypeForLayer(layer);
                if (nodeType == null)
                {
                    Debug.LogError($"Missing NodeType for layer {layer}", layer);
                    continue;
                }

                Vector3 worldPosition = positionOnTerrain + terrainPos;
                worldPosition.y = terrain.SampleHeight(worldPosition);

                TerrainNode terrainNode = new TerrainNode
                {
                    GridPosition = new Vector2Int(x, y),
                    WorldPosition = worldPosition,
                    TerrainNodeType = nodeType,
                };

                if (calculateStaticOccupations)
                {
                    if (occupationPositions.Contains(terrainNode.GridPosition))
                        continue; //or you can take TerrainNodeType.IsWalkable = false
                }

                _grid.Add(terrainNode.GridPosition, terrainNode);
                nodesByGridPosition.Add(terrainNode.GridPosition, terrainNode);
            }
        }

        //check node angle
        foreach (var node in _grid.Values)
        {
            Vector2Int gridPosition = node.GridPosition;
            foreach (Vector2Int possibleDirection in _possibleDirectionsForWorldWalking)
            {
                if (nodesByGridPosition.TryGetValue(gridPosition + possibleDirection, out TerrainNode nearNode))
                {
                    Vector3 nodeWorldPos = node.WorldPosition;
                    Vector3 nearNodeWorldPos = nearNode.WorldPosition;
                    if (_calculateNodeCorners)
                    {
                        Vector3 corner1Pos = new Vector3(node.GridPosition.x * _nodeSize.x, 0, node.GridPosition.y * _nodeSize.y);
                        corner1Pos += terrainPos;
                        corner1Pos.y = terrain.SampleHeight(corner1Pos);
                        if (GetPositionsAngle(corner1Pos, nearNodeWorldPos) > _walkingAngle)
                            continue;
                        Vector3 corner2Pos = new Vector3(corner1Pos.x + _nodeSize.x, corner1Pos.y, corner1Pos.z);
                        corner2Pos.y = terrain.SampleHeight(corner2Pos);
                        if (GetPositionsAngle(corner1Pos, nearNodeWorldPos) > _walkingAngle)
                            continue;
                        Vector3 corner3Pos = new Vector3(corner1Pos.x + _nodeSize.x, corner1Pos.y + _nodeSize.y, corner1Pos.z);
                        corner2Pos.y = terrain.SampleHeight(corner2Pos);
                        if (GetPositionsAngle(corner1Pos, nearNodeWorldPos) > _walkingAngle)
                            continue;
                        Vector3 corner4Pos = new Vector3(corner1Pos.x, corner1Pos.y + _nodeSize.y, corner1Pos.z);
                        corner2Pos.y = terrain.SampleHeight(corner2Pos);
                        if (GetPositionsAngle(corner1Pos, nearNodeWorldPos) > _walkingAngle)
                            continue;
                    }

                    if (GetPositionsAngle(nodeWorldPos, nearNodeWorldPos) <= _walkingAngle)
                        node.NearNodes.Add(nearNode);
                }
            }
        }

        //deleted not walking nodes
        for (int y = 0; y < gridSize.y; y++)
        {
            for (int x = 0; x < gridSize.x; x++)
            {
                Vector2Int key = new Vector2Int(x, y);
                if (_grid.TryGetValue(key, out TerrainNode terrainNode) && terrainNode.NearNodes.Count == 0)
                    _grid.Remove(key);
            }
        }

        EditorUtility.SetDirty(this);
        Debug.Log("Grid calculation finished");

        float GetPositionsAngle(Vector3 pos1, Vector3 pos2)
        {
            Vector3 direction = (pos1 - pos2).normalized;
            Vector3 horizontalDirection = new Vector3(direction.x, 0, direction.z).normalized;
            return Vector3.Angle(direction, horizontalDirection);
        }

        int GetActiveTerrainTextureIdx(Vector3 position)
        {
            Vector3 terrainCord = ConvertToSplatMapCoordinate(position);
            int ret = 0;
            float comp = 0f;
            for (int i = 0; i < mNumTextures; i++)
            {
                if (comp < mSplatmapData[(int)terrainCord.z, (int)terrainCord.x, i])
                    ret = i;
            }
            return ret;
        }

        Vector3 ConvertToSplatMapCoordinate(Vector3 position)
        {
            Vector3 vecRet = new Vector3
            {
                x = position.x / terrainSize.x * alphamapWidth,
                z = position.z / terrainSize.z * alphamapHeight
            };
            return vecRet;
        }
#endif
    }

    public SerializedDictionary<Vector2Int, TerrainNode> GetTerrainNode()
    {
        return _grid;
    }

    public TerrainNode GetTerrainNode(Vector2Int gridPosition)
    {
        _grid.TryGetValue(gridPosition, out TerrainNode terrainNode);
        return terrainNode;
    }

    public void DeleteNode(Vector2Int gridPos)
    {
#if UNITY_EDITOR

        if (!_grid.ContainsKey(gridPos))
            return;
        TerrainNode nodeForDelete = _grid[gridPos];
        List<TerrainNode> keysForDelete = new() { nodeForDelete };
        for (int i = 0; i < keysForDelete.Count; i++)
        {
            foreach (KeyValuePair<Vector2Int, TerrainNode> pair in _grid)
            {
                if (pair.Value.NearNodes.Contains(keysForDelete[i]))
                    pair.Value.NearNodes.Remove(keysForDelete[i]);
                if (pair.Value.NearNodes.Count == 0)
                    keysForDelete.Add(pair.Value);
            }
            Vector2Int key = keysForDelete[i].GridPosition;
            _grid.Remove(key);
        }
        EditorUtility.SetDirty(this);
#endif
    }
}
