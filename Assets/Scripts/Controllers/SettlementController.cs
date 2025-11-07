using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using static ManagerTerrainGrid;

public class SettlementController : MonoBehaviour
{
    [SerializeField] private List<BuildingController> _buildingControllers = new();
    [SerializeField] private BuildingController mainBuilding;
    [SerializeField] private BuildingController resourceBuilding;

    [Header("Settlement Bounds")]
    [SerializeField] private Bounds _settlementBounds = new Bounds(Vector3.zero, new Vector3(10f, 0f, 10f));
    [SerializeField] private Color _boundsColor = Color.green;

    public Vector3 GetResourcesBuildingExit => resourceBuilding && resourceBuilding.GetCurrentLevel > 0 ? resourceBuilding.GetExitPosition : mainBuilding.GetExitPosition;
    private HashSet<ICharacter> _settlementViewResidents = new();
    private Dictionary<ICharacter, HashSet<RuntimeNodeData>> _charactersPaths = new();
    private List<ICharacter> _characterMoveToSettlement = new();
    private IEnumerator _waitCoroutine;
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid)
    {
        _managerTerrainGrid = managerTerrainGrid;
    }

    public BuildingController GetBuildingController(BuildingModel buildingModel)
    {
        foreach (BuildingController buildingController in _buildingControllers)
        {
            if (buildingController.UID == buildingModel.UID)
                return buildingController;
        }

        return null;
    }

    private void OnEnable()
    {
        _managerTerrainGrid.UpdateRuntimeNodeData += UpdateResidentsPaths;
        if (_waitCoroutine != null)
            StartCoroutine(_waitCoroutine);
    }

    private void OnDisable()
    {
        _managerTerrainGrid.UpdateRuntimeNodeData -= UpdateResidentsPaths;
    }

    private void UpdateResidentsPaths(HashSet<RuntimeNodeData> runtimeNodeDatas)
    {
        List<ICharacter> charactersForUpdate = new();

        foreach (KeyValuePair<ICharacter, HashSet<RuntimeNodeData>> characterPaths in _charactersPaths)
        {
            if (characterPaths.Value.Overlaps(runtimeNodeDatas))
                charactersForUpdate.Add(characterPaths.Key);
        }

        for (int i = 0; i < charactersForUpdate.Count; i++)
            StartCoroutine(WaitAvailablePosition(charactersForUpdate[i]));
    }

    public void SetCharacterAsSettlement(ICharacter character)
    {
        if (_settlementViewResidents.Contains(character))
            return;

        _settlementViewResidents.Add(character);
        character.SetSettlement(this);
        CharacterAnimController characterAnimController = character.GetCharacterViewController();
        if (!IsPointInBounds(characterAnimController.transform.position))
        {
            GetPathToSettlement(character);
        }
        else
        {
            GetRandomPathInBound(character);
        }
    }

    private IEnumerator WaitGetRandomePath()
    {
        while (_characterMoveToSettlement.Count > 0)
        {
            for (int i = 0; i < _characterMoveToSettlement.Count; i++)
            {
                ICharacter character = _characterMoveToSettlement[i];
                CharacterAnimController characterAnimController = _characterMoveToSettlement[i].GetCharacterViewController();
                if (!characterAnimController.IsHaveMovingCoroutine)
                {
                    _characterMoveToSettlement.RemoveAt(i);
                    i--;
                    if (_settlementViewResidents.Contains(character))
                        GetRandomPathInBound(character);
                }
            }
            yield return new WaitForSeconds(5f);
        }
    }

    public void RemoveCharacterAsSettlement(ICharacter character)
    {
        _settlementViewResidents.Remove(character);
        CharacterAnimController characterAnimController = character.GetCharacterViewController();
        if (_characterMoveToSettlement.Contains(character))
            _characterMoveToSettlement.Remove(character);
        if (characterAnimController.IsHaveMovingCoroutine)
            characterAnimController.StopMoving();

        if (_charactersPaths.ContainsKey(character))
            _charactersPaths.Remove(character);
    }

    public List<BuildingController> GetUnbuiltBuildings(BuildingType type)
    {
        List<BuildingController> _buildings = new();

        foreach (BuildingController buildingController in _buildingControllers)
        {
            if (!buildingController.IsMaxLevel && buildingController.BuildingType == type && !buildingController.IsUpdate())
                _buildings.Add(buildingController);
        }
        return _buildings;
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(_boundsColor.r, _boundsColor.g, _boundsColor.b, 0.3f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(_settlementBounds.center, _settlementBounds.size);
    }

    private Vector3 GetRandomPositionInBounds()
    {
        ManagerTerrainGrid.RuntimeNodeData runtimeNode = null;
        while (runtimeNode == null || !runtimeNode.IsWalkable)
        {
            Vector3 min = transform.position + _settlementBounds.min;
            Vector3 max = transform.position + _settlementBounds.max;
            Vector3 randomPoint = new Vector3(
           Random.Range(min.x, max.x),
           transform.position.y,
           Random.Range(min.z, max.z)
       );
            runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(randomPoint);
        }

        return runtimeNode.TerrainNode.WorldPosition;
    }

    private bool IsPointInBounds(Vector3 worldPoint)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
        Vector3 localPointIgnoredY = new Vector3(localPoint.x, _settlementBounds.center.y, localPoint.z);
        return _settlementBounds.Contains(localPointIgnoredY);
    }

    public Vector3 GetMainBuildingExitPos()
    {
        return mainBuilding.GetExitPosition;
    }

    private void GetRandomPathInBound(ICharacter character)
    {
        List<Vector3> path = new();
        int pathLenght = Random.Range(3, 5);
        for (int i = 0; i < pathLenght; i++)
            path.Add(GetRandomPositionInBounds());

        List<List<Vector3>> gridPath = new();
        CharacterAnimController characterAnimController = character.GetCharacterViewController();

        if (_charactersPaths.ContainsKey(character))
            _charactersPaths.Remove(character);

        for (int i = 0; i < path.Count - 1; i++)
        {
            List<RuntimeNodeData> newPath;
            if (i == 0)
                newPath = _managerTerrainGrid.GetPathOnNodes(characterAnimController.transform.position, path[i + 1]);
            else
                newPath = _managerTerrainGrid.GetPathOnNodes(path[i], path[i + 1]);

            if (newPath == null || newPath.Count == 0)
            {
                GetRandomPathInBound(character);
                return;
            }


            gridPath.Add(new());
            for (int y = 0; y < newPath.Count; y++)
            {
                if (y != newPath.Count - 1)
                    gridPath[i].Add(newPath[y].TerrainNode.WorldPosition);
                else
                    gridPath[i].Add(new Vector3(path[path.Count - 1].x, newPath[y].TerrainNode.WorldPosition.y, path[path.Count - 1].z));

                if (!_charactersPaths.ContainsKey(character))
                    _charactersPaths.Add(character, new() { newPath[y] });
                else if (!_charactersPaths[character].Contains(newPath[y]))
                    _charactersPaths[character].Add(newPath[y]);
            }
        }
        characterAnimController.SetPath(gridPath, true, true);
        FileLogger.Log($"Set settlement path to Character {character.CharacterModel.GetUidName}");
    }

    private void GetPathToSettlement(ICharacter character)
    {
        Debug.Log("GetPathToSettlement");

        CharacterAnimController characterAnimController = character.GetCharacterViewController();
        List<Vector3> pathToSettlement = ManagerTerrainGrid.Instance.GetPathOnVectors(characterAnimController.transform.position, GetRandomPositionInBounds(), true);
        characterAnimController.SetPath(pathToSettlement);
        _characterMoveToSettlement.Add(character);
        if (_waitCoroutine == null)
        {
            _waitCoroutine = WaitGetRandomePath();
            StartCoroutine(_waitCoroutine);
        }
    }

    public bool IsInitialized()
    {
        foreach (BuildingController buildingController in _buildingControllers)
        {
            if (!buildingController.IsInitialized)
                return false;
        }
        return true;
    }

    private IEnumerator WaitAvailablePosition(ICharacter character)
    {
        CharacterAnimController characterAnimController = character.GetCharacterViewController();
        RuntimeNodeData runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(characterAnimController.transform.position);
        while (runtimeNode == null || !runtimeNode.IsWalkable)
        {
            yield return new WaitForSeconds(1f);
            runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(characterAnimController.transform.position);
        }

        GetRandomPathInBound(character);
    }
}
