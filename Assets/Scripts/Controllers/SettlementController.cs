using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using static ManagerTerrainGrid;

public class SettlementController : MonoInitialize
{
    public TownComponent towmComponent;
    [SerializeField] public CharacterBridgehead characterBridgehead;
    [SerializeField] private List<BuildingController> _buildingControllers = new();
    [SerializeField] private BuildingController _resourceBuilding;

    [Header("Settlement Bounds")]
    [SerializeField] private Bounds _settlementBounds = new Bounds(Vector3.zero, new Vector3(10f, 0f, 10f));
    [SerializeField] private Color _boundsColor = Color.green;

    public Vector3 GetResourcesBuildingExit => _resourceBuilding && _resourceBuilding.GetCurrentLevel > 0 ? _resourceBuilding.GetExitPosition : towmComponent.GetBuildingController.GetExitPosition;
    private HashSet<CharacterBaseController> _settlementViewResidents = new();
    private Dictionary<CharacterBaseController, HashSet<RuntimeNodeData>> _charactersPaths = new();
    private List<CharacterBaseController> _characterMoveToSettlement = new();
    private List<CharacterBaseController> _characterMoveToBridgehead = new();
    private IEnumerator _waitCoroutine;
    private ManagerTerrainGrid _managerTerrainGrid;
    private PlayerData _playerData;
    private ServiceRegistry _serviceRegistry;
    private bool _initialized;

    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid, PlayerData playerData, ServiceRegistry serviceRegistry)
    {
        _managerTerrainGrid = managerTerrainGrid;
        _playerData = playerData;
        _serviceRegistry = serviceRegistry;
        _serviceRegistry.Register(this);
    }

    private void OnDestroy()
    {
        _serviceRegistry.Unregister<SettlementController>();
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

    public BuildingController GetBuildingController(string buildingUid)
    {
        foreach (BuildingController buildingController in _buildingControllers)
        {
            if (buildingController.UID == buildingUid)
                return buildingController;
        }

        return null;
    }

    public override async UniTask Initialize()
    {
        if (_initialized)
            return;

        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);

        _managerTerrainGrid.UpdateRuntimeNodeData += UpdateResidentsPaths;
        if (_waitCoroutine != null)
        {
            if (_characterMoveToSettlement.Count > 0 || _characterMoveToBridgehead.Count > 0)
            {
                StartCoroutine(_waitCoroutine);
            }
            else
            {
                _waitCoroutine = null;
            }
        }

        await LoadPlayerData();
        _initialized = true;
    }

    private async UniTask LoadPlayerData()
    {
        FileLogger.Log("Load player data for SettlementController", gameObject);
        foreach (BuildingController buildingController in _buildingControllers)
        {
            if (buildingController.IsInitialized)
                continue;

            await buildingController.Initialize();
        }

        FileLogger.Log($"Set character as settlement", gameObject);
        foreach (PlayerCharacterController character in _playerData.GetCharacters)
        {
            if (character.CurrentBuilding != null || (character.SquadController && character.SquadController.IsActive))
                continue;
            CharacterAnimController characterAnimController = character.EnableView();
            characterAnimController.TeleportToPosition(GetRandomPositionInBounds());
            SetCharacterAsSettlement(character);
        }
    }

    private void OnDisable()
    {
        _managerTerrainGrid.UpdateRuntimeNodeData -= UpdateResidentsPaths;
    }

    private void UpdateResidentsPaths(HashSet<RuntimeNodeData> runtimeNodeDatas)
    {
        List<CharacterBaseController> charactersForUpdate = new();

        foreach (KeyValuePair<CharacterBaseController, HashSet<RuntimeNodeData>> characterPaths in _charactersPaths)
        {
            if (characterPaths.Value.Overlaps(runtimeNodeDatas))
                charactersForUpdate.Add(characterPaths.Key);
        }

        for (int i = 0; i < charactersForUpdate.Count; i++)
            StartCoroutine(WaitAvailablePosition(charactersForUpdate[i]));
    }

    public void SetCharacterAsSettlement(CharacterBaseController character, bool silent = false)
    {
        if (character.TypeBySquadTurn == TypeBySquadTurn.Hero && characterBridgehead.CanSetCharacter())
        {
            SetCharacterInBridgehead(character, silent);
            return;
        }

        if (character.TypeBySquadTurn != TypeBySquadTurn.Worker && character.TypeBySquadTurn != TypeBySquadTurn.Hero)
        {
            SetCharacterInBridgehead(character, silent);
            return;
        }

        SetCharacterAsPedestrian(character, silent);
    }

    private void SetCharacterInBridgehead(CharacterBaseController character, bool silent)
    {
        CharacterAnimController characterAnimController = character.EnableView();
        if (silent)
        {
            characterAnimController.transform.position = _managerTerrainGrid.Vector3ToTerrainPos(characterBridgehead.transform.position);
            characterAnimController.gameObject.SetActive(false);
            characterBridgehead.SetCharacter(character);
            return;
        }

        List<Vector3> pathToBridgehead = _managerTerrainGrid.GetPathOnVectors(characterAnimController.transform.position, characterBridgehead.transform.position, true);

        characterAnimController.SetPath(pathToBridgehead);
        _characterMoveToBridgehead.Add(character);
        if (_waitCoroutine == null)
        {
            _waitCoroutine = WaitMoving();
            StartCoroutine(_waitCoroutine);
        }
    }

    private void SetCharacterAsPedestrian(CharacterBaseController character, bool silent)
    {
        if (_settlementViewResidents.Contains(character))
            return;

        _settlementViewResidents.Add(character);
        character.SetSettlement(this);
        CharacterAnimController characterAnimController = character.EnableView();

        if (silent)
            characterAnimController.transform.position = GetRandomPositionInBounds();

        if (!silent && !IsPointInBounds(characterAnimController.transform.position))
        {
            GetPathToSettlement(character);
        }
        else
        {
            GetRandomPathInBound(character);
        }
    }

    private IEnumerator WaitMoving()
    {
        while (_characterMoveToSettlement.Count > 0 || _characterMoveToBridgehead.Count > 0)
        {
            for (int i = 0; i < _characterMoveToSettlement.Count; i++)
            {
                CharacterBaseController character = _characterMoveToSettlement[i];
                CharacterAnimController characterAnimController = _characterMoveToSettlement[i].EnableView();
                if (!characterAnimController.gameObject.activeSelf)
                {
                    _characterMoveToSettlement.RemoveAt(i);
                    i--;
                    continue;
                }
                else if (!characterAnimController.IsHaveMovingCoroutine)
                {
                    _characterMoveToSettlement.RemoveAt(i);
                    i--;
                    if (_settlementViewResidents.Contains(character))
                        GetRandomPathInBound(character);
                }
            }
            for (int i = 0; i < _characterMoveToBridgehead.Count; i++)
            {
                CharacterBaseController character = _characterMoveToBridgehead[i];
                CharacterAnimController characterAnimController = _characterMoveToBridgehead[i].EnableView();
                if (!characterAnimController.gameObject.activeSelf)
                {
                    _characterMoveToBridgehead.RemoveAt(i);
                    i--;
                    continue;
                }
                else if (!characterAnimController.IsHaveMovingCoroutine)
                {
                    _characterMoveToBridgehead.RemoveAt(i);
                    characterBridgehead.SetCharacter(character);
                    i--;
                }
            }
            yield return new WaitForSeconds(0.1f);
        }
        _waitCoroutine = null;
    }

    public void RemoveCharacterAsSettlement(CharacterBaseController character)
    {
        if (character == null)
            return;

        _settlementViewResidents.Remove(character);
        CharacterAnimController characterAnimController = character.EnableView();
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

    public Vector3 GetRandomPositionInBounds()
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

    public bool IsPointInBounds(Vector3 worldPoint)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
        Vector3 localPointIgnoredY = new Vector3(localPoint.x, _settlementBounds.center.y, localPoint.z);
        return _settlementBounds.Contains(localPointIgnoredY);
    }

    public Vector3 GetMainBuildingExitPos()
    {
        return towmComponent.GetBuildingController.GetExitPosition;
    }

    public void GetRandomPathInBound(CharacterBaseController character, int findPathCount = 0)
    {
        findPathCount++;
        Debug.Log("GetRandomPathInBound");
        List<Vector3> path = new();
        int pathLenght = Random.Range(3, 5);
        for (int i = 0; i < pathLenght; i++)
            path.Add(GetRandomPositionInBounds());

        List<List<Vector3>> gridPath = new();
        CharacterAnimController characterAnimController = character.EnableView();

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
                if (i > 1)
                {
                    path.RemoveRange(i + 1, path.Count - (i + 1));
                }
                else
                {
                    if (findPathCount > 10)
                    {
                        string pathLog = "";
                        foreach (Vector3 point in path)
                        {
                            pathLog += $", {point}";
                        }
                        FileLogger.LogError($"Not found path to {pathLog} in Settlement bound", character.CharacterAnimController.gameObject);
                        return;
                    }

                    GetRandomPathInBound(character, findPathCount);
                    return;
                }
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
        FileLogger.Log($"Set settlement path to Character {character.CharacterModel.GetUidName}", characterAnimController.gameObject);
    }

    private void GetPathToSettlement(CharacterBaseController character)
    {
        CharacterAnimController characterAnimController = character.EnableView();
        List<Vector3> pathToSettlement = _managerTerrainGrid.GetPathOnVectors(characterAnimController.transform.position, GetRandomPositionInBounds(), true);
        characterAnimController.SetPath(pathToSettlement);
        _characterMoveToSettlement.Add(character);
        if (_waitCoroutine == null)
        {
            _waitCoroutine = WaitMoving();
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

    private IEnumerator WaitAvailablePosition(CharacterBaseController character)
    {
        CharacterAnimController characterAnimController = character.EnableView();
        RuntimeNodeData runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(characterAnimController.transform.position);
        while (runtimeNode == null || !runtimeNode.IsWalkable)
        {
            yield return new WaitForSeconds(1f);
            runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(characterAnimController.transform.position);
        }

        GetRandomPathInBound(character);
    }
}
