using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using static GoldenBoy.Extensions;
using Debug = UnityEngine.Debug;

public class ManagerTerrainGrid : MonoBehaviour
{
    public enum ObstacleLayer
    {
        Default, Unit, HardObject
    }

    public class ObstaclesMask
    {
        private readonly HashSet<ObstacleLayer> _ignoreLayers = new();
        private readonly HashSet<ITerrainNodeObject> _ignoreObjects = new();

        public ObstaclesMask() { }

        public ObstaclesMask(params ObstacleLayer[] ignoreLayers)
        {
            Ignore(ignoreLayers);
        }

        public ObstaclesMask(params ITerrainNodeObject[] ignoreObjects)
        {
            Ignore(ignoreObjects);
        }

        public void Ignore(params ObstacleLayer[] ignoreLayers)
        {
            for (int i = 0; i < ignoreLayers.Length; i++)
                _ignoreLayers.Add(ignoreLayers[i]);
        }

        public void Ignore(params ITerrainNodeObject[] ignoreObjects)
        {
            for (int i = 0; i < ignoreObjects.Length; i++)
                _ignoreObjects.Add(ignoreObjects[i]);
        }

        public bool IsNodeOccupied(RuntimeNodeData node)
        {
            // can be extended to multiple objects on node
            return !IsIgnoredByMask(node.ObjectOnNode);
        }

        private bool IsIgnoredByMask(ITerrainNodeObject objectOnNode)
        {
            if (objectOnNode == null || !objectOnNode.IsNodeBlocking())
                return true;
            return _ignoreObjects.Contains(objectOnNode) || _ignoreLayers.Contains(objectOnNode.Layer);
        }
    }

    public class RuntimeNodeData
    {
        public TerrainGrid.TerrainNode TerrainNode;
        public ITerrainNodeObject ObjectOnNode;
        public bool IsOccupied => ObjectOnNode?.IsNodeBlocking() ?? false;
        public bool IsWalkable => TerrainNode != null && TerrainNode.TerrainNodeType.IsWalkable && !IsOccupied;
        public bool IsInteractable => ObjectOnNode?.IsInteractable() ?? false;

        public bool IsOccupiedByMask(ObstaclesMask mask)
        {
            if (mask != null)
                return mask.IsNodeOccupied(this);
            return IsOccupied;
        }
    }

    public class PathNode
    {
        public RuntimeNodeData RuntimeNodeData;
        public float WalkCost;
        public PathNode NearNode;
        public float DistanceForEndNode;
        public float FullDistanceToEndNode => WalkCost + DistanceForEndNode;
    }

    private const float DiagonalMovementPenalty = 1F;

    private const int MaxNodeViewCountOnScene = 1000;

    public bool IsShowGrid = false;
    public bool IsInitialized => _isInizialized;
    public Vector2 NodeSize => _currentTerrainGrid.NodeSize;
    public event Action<HashSet<RuntimeNodeData>> UpdateRuntimeNodeData;
    public event Action Initialized;
    [SerializeField] private NodeView _nodeViewPrefab;
    [SerializeField] private List<NodeView> _nodeViewPool = new();
    [SerializeField] private TerrainGrid _currentTerrainGrid;
    [SerializeField] private Material _defaultNodeMaterial;
    [SerializeField] private Material _occupiedNodeMaterial;
    [SerializeField] private Material _interactNodeMaterial;
    [SerializeField] private Material _interactAndOcupationNodeMaterial;
    private Dictionary<Vector2Int, RuntimeNodeData> _runtimeNodes = new();
    private static bool _isInizialized = false;
    private List<Vector2Int> _possibleDirectionsForWorldWalking => _currentTerrainGrid.PossibleDirectionsForWorldWalking;
    private bool IsViewPrefabsEqualMaxCount() => _nodeViewPool.Count >= MaxNodeViewCountOnScene;
    private LoadSceneManager _loadSceneManager;

    private readonly Dictionary<Vector2Int, NodeView> _shownTiles = new();

    [Inject]
    public void Construct(LoadSceneManager loadSceneManager)
    {
        _loadSceneManager = loadSceneManager;
        Awake();
    }

    private void SetNotInizialized()
    {
        FileLogger.Log($"ManagerTerrainGrid set not inizialized", this.gameObject);
        _isInizialized = false;
    }

    public NodeView GetNodeViewFromPool()
    {
        foreach (NodeView nodeView in _nodeViewPool)
        {
            if (!nodeView.gameObject.activeSelf)
                return nodeView;
        }

        if (IsViewPrefabsEqualMaxCount())
            return null;

        NodeView newNodeView = Instantiate(_nodeViewPrefab, transform);
        _nodeViewPool.Add(newNodeView);
        return newNodeView;
    }

    public void ClearNodeViewPool()
    {
        while (_nodeViewPool.Count > 0)
        {
            NodeView nodeView = _nodeViewPool[0];
            _nodeViewPool.Remove(nodeView);
            DestroyImmediate(nodeView.gameObject);
        }

        while (transform.childCount > 0)
        {
            DestroyImmediate(transform.GetChild(0).gameObject);
        }
        _shownTiles.Clear();
        IsShowGrid = false;
    }

    public static List<CustomOccupieNode> FindAllCustomOccupieNodes()
    {
        CustomOccupieNode[] allNodes = FindObjectsByType<CustomOccupieNode>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );
        return new List<CustomOccupieNode>(allNodes);
    }

    public void ShowGrid(Bounds bound, bool showOccupieGrid = false)
    {
#if UNITY_EDITOR
        if (!_currentTerrainGrid) return;
        SerializedDictionary<Vector2Int, TerrainGrid.TerrainNode> grid = _currentTerrainGrid.GetTerrainNode();
        if (grid == null || grid.Count == 0)
        {
            FileLogger.LogError("Missing current grid!");
            return;
        }

        HideGrid();
        Vector2Int minVector = Vector3ToGridPos(bound.min);
        Vector2Int maxVector = Vector3ToGridPos(bound.max);
        int activeNodeCount = 0;

        if (Application.isPlaying)
        {
            for (int x = minVector.x; x <= maxVector.x; x++)
            {
                for (int y = minVector.y; y < maxVector.y; y++)
                {
                    if (_shownTiles.Count >= MaxNodeViewCountOnScene)
                    {
                        FileLogger.LogError("Too many nodes on the grid! The remaining nodes will not be displayed.");
                        IsShowGrid = true;
                        return;
                    }

                    Vector2Int gridPos = new Vector2Int(x, y);
                    if (_runtimeNodes.TryGetValue(gridPos, out RuntimeNodeData runtimeNode))
                    {
                        NodeView nodeView = GetNodeViewFromPool();
                        nodeView.Initialize(_currentTerrainGrid, runtimeNode.TerrainNode);
                        _shownTiles.Add(gridPos, nodeView);
                        if (!runtimeNode.IsWalkable && runtimeNode.IsInteractable)
                            nodeView.ColorBorder(_interactAndOcupationNodeMaterial);
                        else if (runtimeNode.IsInteractable)
                            nodeView.ColorBorder(_interactNodeMaterial);
                        else if (!runtimeNode.IsWalkable)
                            nodeView.ColorBorder(_occupiedNodeMaterial);
                        else
                            nodeView.ColorBorder(_defaultNodeMaterial);

                        activeNodeCount++;
                    }
                }
            }
        }
        else
        {
            for (int x = minVector.x; x <= maxVector.x; x++)
            {
                for (int y = minVector.y; y < maxVector.y; y++)
                {
                    if (_shownTiles.Count >= MaxNodeViewCountOnScene)
                    {
                        FileLogger.LogError("Too many nodes on the grid! The remaining nodes will not be displayed.");
                        IsShowGrid = true;
                        ShowOccipieGridInBound(bound);
                        return;
                    }

                    Vector2Int gridPos = new Vector2Int(x, y);
                    if (grid.TryGetValue(gridPos, out TerrainGrid.TerrainNode terrainNode))
                    {
                        NodeView nodeView = GetNodeViewFromPool();
                        nodeView.Initialize(_currentTerrainGrid, terrainNode);
                        _shownTiles.Add(gridPos, nodeView);

                        nodeView.ColorBorder(terrainNode.TerrainNodeType.IsWalkable ? _defaultNodeMaterial : _occupiedNodeMaterial);
                        activeNodeCount++;
                    }
                }
            }
        }
        IsShowGrid = true;

        if (showOccupieGrid)
            ShowOccipieGridInBound(bound);
#endif
    }

    public void ShowOccipieGridInBound(Bounds bound)
    {
        List<CustomOccupieNode> allCustomOccupieNodes = FindAllCustomOccupieNodes();
        foreach (CustomOccupieNode customOccupieNodes in allCustomOccupieNodes)
        {
            Vector3 position = customOccupieNodes.GetParentPosition();
            Vector3 positionWithOutHight = new Vector3(position.x, bound.center.y, position.z);
            if (bound.Contains(positionWithOutHight))
                SetActiveOccupiedNodeObject(customOccupieNodes, true);
        }
    }

    public void SetActiveOccupiedNodeObject(IOccupiedNodeObject occupiedNodeObject, bool active)
    {
        if (!IsShowGrid && !_isInizialized)
            FileLogger.LogError($"Can't set OccupiedNodeObject {occupiedNodeObject} on grid because here is not any Show tile or grid is not inizialized!");

        List<Vector2Int> occupiePositions = new();
        Vector2Int parentGridPos = Vector3ToGridPos(occupiedNodeObject.GetParentPosition());
        foreach (Vector2Int LocalOccupiedPosition in occupiedNodeObject.GetLocalOccupiedGridPositios())
        {
            occupiePositions.Add(LocalOccupiedPosition + parentGridPos);
        }

        HashSet<RuntimeNodeData> runtimeOccupiedNodesData = new();
        foreach (Vector2Int occupiePosition in occupiePositions)
        {
            if (_isInizialized)
            {
                RuntimeNodeData runtimeNodeData = TryGetNodeAtPosition(occupiePosition);
                if (runtimeNodeData != null)
                {
                    if (active)
                    {
                        runtimeOccupiedNodesData.Add(runtimeNodeData);
                        runtimeNodeData.ObjectOnNode = occupiedNodeObject;
                    }
                    else
                    {
                        runtimeNodeData.ObjectOnNode = null;
                    }
                }
            }

            if (IsShowGrid)
            {
                if (_shownTiles.TryGetValue(occupiePosition, out NodeView nodeView))
                    nodeView.ColorBorder(active ? GetMaterial(occupiedNodeObject) : _defaultNodeMaterial);
            }
        }

        if (active && runtimeOccupiedNodesData.Count > 0)
            UpdateRuntimeNodeData?.Invoke(runtimeOccupiedNodesData);
    }

    private Material GetMaterial(IOccupiedNodeObject occupiedNodeObject)
    {
        if (occupiedNodeObject.IsNodeBlocking() && occupiedNodeObject.IsInteractable())
            return _interactAndOcupationNodeMaterial;
        if (occupiedNodeObject.IsNodeBlocking())
            return _occupiedNodeMaterial;
        if (occupiedNodeObject.IsInteractable())
            return _interactNodeMaterial;
        return _defaultNodeMaterial;
    }

    public void HideGrid()
    {
        foreach (KeyValuePair<Vector2Int, NodeView> nodeView in _shownTiles)
            nodeView.Value.SetActive(false);

        _shownTiles.Clear();
        IsShowGrid = false;
    }

    private void Awake()
    {
        SetNotInizialized();

        HideGrid();

        // if (!_currentTerrainGrid)
        //     LoadRuntimeNodes(GetActiveTerrainGrid());
        // else
        //     LoadRuntimeNodes(_currentTerrainGrid);
    }

    private TerrainGrid GetActiveTerrainGrid()
    {
        //string sceneName = gameObject.scene.name;
        string sceneName = _loadSceneManager.CurrentSceneName;
        TerrainGrid terrainGrid = Resources.Load<TerrainGrid>($"{TerrainGrid.PathToResources}/{sceneName}");

        if (!terrainGrid)
        {
            FileLogger.LogError($"not found TerrainGrid with name {sceneName}");
            return null;
        }

        return terrainGrid;
    }

    public async UniTask LoadRuntimeNodes(string name, bool addInCurrentRuntimeNodes)
    {
        if (string.IsNullOrEmpty(name))
            name = _loadSceneManager.CurrentSceneName;

        // if (_currentTerrainGrid != null && _currentTerrainGrid.name == name)
        //     return;   -- if set in editor when not to load runtimenodes!!

        FileLogger.Log($"TerrainManager: Start loading {name} grid");
        TerrainGrid terrainGrid = Resources.Load<TerrainGrid>($"{TerrainGrid.PathToResources}/{name}");
        if (!terrainGrid)
        {
            FileLogger.LogError($"not found TerrainGrid with name {name}");
            _isInizialized = true;
            return;
        }
        if (_currentTerrainGrid == terrainGrid && _isInizialized)
            return;

        SetNotInizialized();

        LoadRuntimeNodes(terrainGrid, addInCurrentRuntimeNodes);
        await UniTask.WaitWhile(() => !_isInizialized);
        Initialized?.Invoke();
    }

    private void LoadRuntimeNodes(TerrainGrid terrainGrid, bool addInCurrentRuntimeNodes = true)
    {
        _isInizialized = false;
        if (addInCurrentRuntimeNodes == false)
            _runtimeNodes.Clear();

        if (_currentTerrainGrid == terrainGrid)
            return;

        SetTerrainGrid(terrainGrid);

        if (!terrainGrid)
            return;

        SerializedDictionary<Vector2Int, TerrainGrid.TerrainNode> grid = terrainGrid.GetTerrainNode();
        foreach (TerrainGrid.TerrainNode node in grid.Values)
        {
            if (!_runtimeNodes.ContainsKey(node.GridPosition))
            {
                RuntimeNodeData runtimeNodeData = new RuntimeNodeData()
                {
                    TerrainNode = node
                };
                _runtimeNodes.Add(node.GridPosition, runtimeNodeData);
            }
            else if (addInCurrentRuntimeNodes)
            {
                _runtimeNodes[node.GridPosition].TerrainNode = node;
            }

            // RuntimeNodeData runtimeNodeData = new RuntimeNodeData()
            // {
            //     TerrainNode = node
            // };

            // if (!_runtimeNodes.ContainsKey(node.GridPosition))
            //     _runtimeNodes.Add(node.GridPosition, runtimeNodeData);
        }

        _isInizialized = true;
        FileLogger.Log($"Manager Terrain Grid is Initialized with tarrain {terrainGrid.name}", this.gameObject);
    }

    public TerrainGrid.TerrainNode GetTerrainNode(Vector2Int gridPosition)
    {
        return _currentTerrainGrid.GetTerrainNode(gridPosition);
    }

    public Vector2Int Vector3ToGridPos(Vector3 position)
    {
        if (_currentTerrainGrid == null)
            return Vector2Int.zero;

        Vector2 positionInNodeSize = new Vector2(position.x / _currentTerrainGrid.NodeSize.x, position.z / _currentTerrainGrid.NodeSize.y);
        return new Vector2Int(Mathf.RoundToInt(positionInNodeSize.x), Mathf.RoundToInt(positionInNodeSize.y));
    }

    public Vector3 Vector3ToTerrainPos(Vector3 position)
    {
        RuntimeNodeData gridPos = GetNearestEmptyNode(position);
        if (gridPos == null)
        {
            Debug.LogError("Not found nearestEmptyNode", this.gameObject);
            return position;
        }

        return gridPos.TerrainNode.WorldPosition;
    }

    public RuntimeNodeData GetRuntimeNodeDataByVector3(Vector3 position)
    {
        Vector2Int gridPos = Vector3ToGridPos(position);
        return TryGetNodeAtPosition(gridPos);
    }

    public RuntimeNodeData GetNearestEmptyNode(Vector3 targetPosition, ObstaclesMask mask = null)
    {
        Vector2Int gridPos = Vector3ToGridPos(targetPosition);
        _runtimeNodes.TryGetValue(gridPos, out RuntimeNodeData currentNode);
        if (currentNode == null)
            return null;

        HashSet<Vector2Int> visitedNodes = new();
        List<RuntimeNodeData> nodesToVisit = new();
        nodesToVisit.Add(currentNode);

        List<Vector2Int> possibleDirections = _possibleDirectionsForWorldWalking;

        int maxIters = 100;
        for (int i = 0; i < maxIters && nodesToVisit.Count > 0; i++)
        {
            currentNode = nodesToVisit[0];
            nodesToVisit.RemoveAt(0);
            if (!currentNode.IsOccupiedByMask(mask))
                return currentNode;

            Vector2Int currentNodeCoordinates = currentNode.TerrainNode.GridPosition;
            visitedNodes.Add(currentNodeCoordinates);
            for (int j = 0; j < possibleDirections.Count; j++)
            {
                Vector2Int neighbourNodeCoordinates = currentNodeCoordinates + possibleDirections[j];
                if (visitedNodes.Contains(neighbourNodeCoordinates))
                    continue;
                RuntimeNodeData neighbourNode = TryGetNodeAtPosition(neighbourNodeCoordinates);
                if (neighbourNode == null)
                    continue;
                if (!neighbourNode.IsWalkable)
                    continue;
                if (nodesToVisit.Contains(neighbourNode))
                    continue;
                nodesToVisit.Add(neighbourNode);
            }
        }
        return null;
    }

    public RuntimeNodeData TryGetNodeAtPosition(Vector2Int position)
    {
        if (!_runtimeNodes.ContainsKey(position))
            return null;
        return _runtimeNodes[position];
    }

    public List<RuntimeNodeData> GetPathOnNodes(Vector3 fromPosition, Vector3 toPosition, float maxHeightMoving = 0)
    {
        if (!_isInizialized)
        {
            FileLogger.LogError($"Try to get path when ManagerTerrainGrid is not initialized!");
            return null;
        }
        Vector2Int fromGridPos = Vector3ToGridPos(fromPosition);
        Vector2Int toGridPos = Vector3ToGridPos(toPosition);

        if (!_runtimeNodes.ContainsKey(toGridPos) || !_runtimeNodes.ContainsKey(fromGridPos))
            return null;

        RuntimeNodeData fromNode = _runtimeNodes[fromGridPos];
        RuntimeNodeData toNode = _runtimeNodes[toGridPos];

        if (fromNode == toNode)
            return new List<RuntimeNodeData> { toNode };

        return GetPathOnNodes(fromNode, toNode, maxHeightMoving: maxHeightMoving);
    }

    public List<Vector3> GetPathOnVectors(Vector3 fromPosition, Vector3 toPosition, bool toUnitOneDirection, float maxHeightMoving = 0)
    {
        List<Vector3> path = new List<Vector3>();
        if (!IsInitialized)
        {
            Debug.LogError($"ManagerTerrainGrid is not initialized!");
            return path;
        }

        List<RuntimeNodeData> pathToPosition = GetPathOnNodes(fromPosition, toPosition, maxHeightMoving);
        if (pathToPosition == null)
        {
            Debug.LogError($"Not found the path from {fromPosition} to {toPosition}");
            return path;
        }

        return GetPathOnVectors(pathToPosition, toPosition, toUnitOneDirection);
    }

    public List<Vector3> GetPathOnVectors(List<RuntimeNodeData> pathToPosition, Vector3 toPosition, bool toUnitOneDirection)
    {
        List<Vector3> path = RuntimeNodeDataListToWorldPosList(pathToPosition, false);

        path[path.Count - 1] = new Vector3(toPosition.x, pathToPosition[path.Count - 1].TerrainNode.WorldPosition.y, toPosition.z);

        if (!toUnitOneDirection)
            return path;

        return ToUniteVectorInOneDirection(path);
    }

    public List<Vector3> RuntimeNodeDataListToWorldPosList(List<RuntimeNodeData> pathToPosition, bool toUnitOneDirection)
    {
        List<Vector3> path = new List<Vector3>();
        for (int i = 0; i < pathToPosition.Count; i++)
        {
            path.Add(pathToPosition[i].TerrainNode.WorldPosition);
        }

        if (!toUnitOneDirection)
            return path;

        return ToUniteVectorInOneDirection(path);
    }

    public static List<Vector3> ToUniteVectorInOneDirection(List<Vector3> path)
    {
        if (path == null || path.Count < 2)
            return path;

        List<Vector3> result = new List<Vector3> { path[0] };

        if (path.Count == 2)
        {
            result.Add(path[1]);
            return result;
        }

        Vector3? previousDirection = null;

        for (int i = 1; i < path.Count; i++)
        {
            Vector3 currentDirection = (path[i] - path[i - 1]).normalized;

            if (!previousDirection.HasValue ||
                Vector3.Dot(previousDirection.Value, currentDirection) < 0.999f)
            {

                if (i > 1)
                {
                    result.Add(path[i - 1]);
                }

                previousDirection = currentDirection;
            }
        }

        result.Add(path[path.Count - 1]);

        return result;
    }

    public static float CalculatePathDistance(List<Vector3> path)
    {
        if (path == null || path.Count < 2)
            return 0f;

        float totalDistance = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            totalDistance += Vector3.Distance(path[i - 1], path[i]);
        }

        return totalDistance;
    }

    public List<RuntimeNodeData> GetPathOnNodes(RuntimeNodeData fromNode, RuntimeNodeData toNode, float maxHeightMoving = 0, ObstaclesMask mask = null)
    {
        if (fromNode == null || toNode == null)
            return null;

        List<Vector2Int> possibleDirections = _possibleDirectionsForWorldWalking;
        HashSet<Vector2Int> showedNodes = new();
        Dictionary<Vector2Int, PathNode> positionsReferenceToNode = new Dictionary<Vector2Int, PathNode>();
        List<PathNode> forShowingNodesSortByFullDistToEndNode = new List<PathNode>
        {
            new PathNode()
            {
                RuntimeNodeData = fromNode,
                WalkCost = 0,
                DistanceForEndNode = 0
            }
        };

        while (forShowingNodesSortByFullDistToEndNode.Count > 0)
        {
            PathNode currentShowingNode = forShowingNodesSortByFullDistToEndNode[0];

            Vector2Int gridPosition = currentShowingNode.RuntimeNodeData.TerrainNode.GridPosition;
            Vector3 worldPosition = currentShowingNode.RuntimeNodeData.TerrainNode.WorldPosition;

            showedNodes.Add(gridPosition);
            positionsReferenceToNode.Remove(gridPosition);
            forShowingNodesSortByFullDistToEndNode.Remove(currentShowingNode);
            foreach (Vector2Int direction in possibleDirections)
            {
                Vector2Int nearNodeGridPosition = gridPosition + direction;
                if (!_runtimeNodes.ContainsKey(nearNodeGridPosition) || showedNodes.Contains(nearNodeGridPosition))
                    continue;

                RuntimeNodeData nearNode = _runtimeNodes[nearNodeGridPosition];
                if (!nearNode.IsWalkable)
                    continue;
                if (nearNode.IsOccupiedByMask(mask))
                    continue;

                if (maxHeightMoving != 0)
                {
                    float heightDifference = Math.Abs(worldPosition.y - nearNode.TerrainNode.WorldPosition.y);
                    Vector3.Angle(worldPosition, nearNode.TerrainNode.WorldPosition);
                    if (heightDifference > maxHeightMoving)
                        continue;
                }

                float movementCost = currentShowingNode.WalkCost;
                if (direction.x != 0 && direction.y != 0)
                    movementCost *= DiagonalMovementPenalty;
                float walkCost = nearNode.TerrainNode.TerrainNodeType.cost + movementCost;

                if (positionsReferenceToNode.TryGetValue(nearNodeGridPosition, out PathNode pathNode))
                {
                    if (pathNode.WalkCost > walkCost)
                    {
                        pathNode.WalkCost = walkCost;
                        pathNode.NearNode = currentShowingNode;
                        forShowingNodesSortByFullDistToEndNode.Remove(pathNode);
                        AddWithSortInShowingNodesList(pathNode);
                    }
                }
                else
                {
                    float distance = Vector3.Distance(nearNode.TerrainNode.WorldPosition,
                        toNode.TerrainNode.WorldPosition);
                    PathNode nearPathNode = new PathNode()
                    {
                        RuntimeNodeData = nearNode,
                        WalkCost = walkCost,
                        DistanceForEndNode = distance,
                        NearNode = currentShowingNode
                    };

                    AddWithSortInShowingNodesList(nearPathNode);
                    positionsReferenceToNode.Add(nearNodeGridPosition, nearPathNode);

                    if (nearPathNode.RuntimeNodeData == toNode)
                    {
                        List<RuntimeNodeData> path = new List<RuntimeNodeData>();
                        path.Add(nearPathNode.RuntimeNodeData);
                        while (nearPathNode.RuntimeNodeData != fromNode)
                        {
                            path.Insert(0, nearPathNode.NearNode.RuntimeNodeData);
                            nearPathNode = nearPathNode.NearNode;
                        }

                        return path;
                    }
                }
            }
        }

        return null;

        void AddWithSortInShowingNodesList(PathNode nearPathNode)
        {
            if (forShowingNodesSortByFullDistToEndNode.Count == 0)
            {
                forShowingNodesSortByFullDistToEndNode.Add(nearPathNode);
                return;
            }

            List<PathNode> listForFindingIndex = new List<PathNode>();
            listForFindingIndex.AddRange(forShowingNodesSortByFullDistToEndNode);

            float currentFullDistance = nearPathNode.FullDistanceToEndNode;
            while (listForFindingIndex.Count > 1)
            {
                int countHalf = listForFindingIndex.Count / 2;
                float midNodeFullDistance = listForFindingIndex[countHalf].FullDistanceToEndNode;
                if (midNodeFullDistance > currentFullDistance)
                    listForFindingIndex = listForFindingIndex.GetRange(0, countHalf);
                else
                    listForFindingIndex =
                        listForFindingIndex.GetRange(countHalf, listForFindingIndex.Count - countHalf);
            }

            int indexPrevNodeByExpectedCost = forShowingNodesSortByFullDistToEndNode.IndexOf(listForFindingIndex[0]);
            if (listForFindingIndex[0].FullDistanceToEndNode > currentFullDistance)
                forShowingNodesSortByFullDistToEndNode.Insert(indexPrevNodeByExpectedCost, nearPathNode);
            else
                forShowingNodesSortByFullDistToEndNode.Insert(indexPrevNodeByExpectedCost + 1, nearPathNode);
        }
    }

    public void ShowBattleGrid(Bounds bounds)
    {
        HideGrid();

        if (_runtimeNodes == null || _runtimeNodes.Count == 0) return;

        Vector2Int minPos = Vector3ToGridPos(bounds.min);
        Vector2Int maxPos = Vector3ToGridPos(bounds.max);

        ObstaclesMask mask = new ObstaclesMask(); // ObstacleLayer.Unit

        for (int y = minPos.y; y < maxPos.y; y++)
        {
            for (int x = minPos.x; x < maxPos.x; x++)
            {
                Vector2Int gridPos = new Vector2Int(x, y);
                if (_runtimeNodes.TryGetValue(gridPos, out var node))
                {
                    if (!node.IsWalkable || node.IsOccupiedByMask(mask))
                        continue;

                    ColorNodeBorder(gridPos);
                }
            }
        }
    }

    public void ShowNode(Vector2Int gridPosition)
    {
        NodeView nodeView;
        if (_shownTiles.ContainsKey(gridPosition))
            return;

        TerrainGrid.TerrainNode terrainNode = _currentTerrainGrid.GetTerrainNode(gridPosition);
        if (terrainNode == null)
        {
            FileLogger.LogError($"Not found node with position: {gridPosition}");
            return;
        }

        nodeView = GetNodeViewFromPool();
        nodeView.Initialize(_currentTerrainGrid, terrainNode);
        _shownTiles.Add(gridPosition, nodeView);
    }

    public void HideNode(Vector2Int gridPosition)
    {
        if (!_shownTiles.ContainsKey(gridPosition))
            return;

        _shownTiles[gridPosition].SetActive(false);
        _shownTiles.Remove(gridPosition);
    }

    public void ColorNodeBorders(List<Vector2Int> gridPositions, Material mat = null)
    {
        for (int i = 0; i < gridPositions.Count; i++)
            ColorNodeBorder(gridPositions[i], mat);
    }

    public void ColorNodeBorder(Vector2Int gridPosition, Material mat = null)
    {
        if (!_shownTiles.ContainsKey(gridPosition))
            ShowNode(gridPosition);
        NodeView nodeView = _shownTiles[gridPosition];

        if (mat)
            nodeView.ColorBorder(mat);
        else
            nodeView.ColorBorder(_defaultNodeMaterial);
    }

    public void SetTerrainGrid(TerrainGrid terrainGrid)
    {
        _currentTerrainGrid = terrainGrid;
    }

    public void DeleteTerainNode(Vector2Int vector2Int)
    {
        if (_currentTerrainGrid)
            _currentTerrainGrid.DeleteNode(vector2Int);
    }

    public Material GetOccupiedMaterial()
    {
        return _occupiedNodeMaterial;
    }
}
