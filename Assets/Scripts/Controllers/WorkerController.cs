using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.Events;
using Zenject;

public class WorkerController : ITaskRunner, ICharacter//, IInteractPanelObject
{
    private CharacterAnimController _characterAnimController;
    private WorkerModel _workerModel;
    private BuildingController _currentBuilding;
    private CharacterAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private ManagerTerrainGrid _managerTerrainGrid;
    private Dictionary<Profession, int> _professionLevels = new Dictionary<Profession, int>();
    private Dictionary<Profession, int> _professionExperience = new Dictionary<Profession, int>();
    public bool IsFree => _currentBuilding == null && _task == null;
    public BuildingController CurrentBuilding => _currentBuilding;
    protected ITask _task;

    [Inject]
    public void Construct(
        WorkerModel workerModel,
        CharacterAnimController characterAnimController,
        MainAnimControllerPool mainAnimControllerPool,
        PlayerData playerData,
        UIManager uiManager,
        GameSettings gameSettings,
        WorldObjectRegistrationManager worldObjectRegistrationManager,
        SettlementController settlementController,
        ManagerTerrainGrid managerTerrainGrid)
    {
        if (!workerModel)
        {
            FileLogger.LogError($"Can't Initialize workerController because missing WorkerModel");
            return;
        }

        _workerModel = workerModel;
        _mainAnimControllerPool = mainAnimControllerPool;
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
        _settlementController = settlementController;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _managerTerrainGrid = managerTerrainGrid;
        if (characterAnimController != null)
        {
            _characterAnimController = characterAnimController;
            _characterAnimController.Initialize(_workerModel, _mainAnimControllerPool);
        }
        else
        {
            GetCharacterViewController();
        }



        //GetCharacterViewController().Initialize(_workerModel, _mainAnimControllerPool);

        // worldObjectRegistrationManager.StartCoroutine(InitializationWithWait());
    }

    public string GetCurrentTaskUid()
    {
        if (_currentBuilding)
            return _currentBuilding.GetName;

        if (_task != null)
            return _task.GetNameUid();

        return "";
    }

    public int GetProfessionLevel(Profession profession)
    {
        if (_professionLevels != null && _professionLevels.ContainsKey(profession))
            return _professionLevels[profession];

        return _workerModel.GetProfessionLevel(profession);
    }
    public float GetProfessionProgress(Profession profession)
    {
        if (_professionExperience == null || !_professionExperience.ContainsKey(profession))
            return 0;

        int currentLevel = GetProfessionLevel(profession);
        int maxExperience = _gameSettings.GetMaxProfessionExperience(currentLevel, _workerModel.GetRareType);
        return _professionExperience[profession] / maxExperience;
    }

    public void SetProfessionExperience(Profession profession, int experience)
    {
        _professionExperience.TryAdd(profession, experience);
        int currentLevel = GetProfessionLevel(profession);
        int maxExperience = _gameSettings.GetMaxProfessionExperience(currentLevel, _workerModel.GetRareType);
        if (_professionExperience[profession] > maxExperience)
        {
            if (_professionLevels.ContainsKey(profession))
                _professionLevels[profession] = currentLevel + 1;
            else
                _professionLevels.Add(profession, currentLevel + 1);
            _professionExperience[profession] = 0;
        }
    }

    public void SetWorkerInBuilding(BuildingController buildingController = null)
    {
        if (_currentBuilding != null)
        {
            CharacterAnimController animController = GetCharacterViewController();
            animController.TeleportToPosition(GetPosition());
            _settlementController.GetRandomPathInBound(this);
        }

        _currentBuilding = buildingController;

        if (buildingController == null)
            return;


        if (buildingController.GetCurrentWorker != this)
            buildingController.SetWorker(this);

        List<Vector3> pathPoints = _managerTerrainGrid.GetPathOnVectors(_characterAnimController.transform.position, buildingController.GetExitPosition, true);
        CharacterAnimController characterAnimController = GetCharacterViewController();
        characterAnimController.SetPath(pathPoints, false, HideView);
    }

    #region ITaskRunner
    public void SetAction(ActionType actionType)
    {
        if (_characterAnimController.GetCurrentAnimation != actionType)
            _characterAnimController.SetAction(actionType);
    }

    public void LookTo(Vector3 direction)
    {
        _characterAnimController.LookTo(direction);
    }
    public void SetPositionWithRotation(Vector3 vector3)
    {
        Transform viewTr = GetCharacterViewController().transform;
        if (!IsLookToVector(vector3))
        {
            Vector3 direction = (vector3 - viewTr.position).normalized;
            LookTo(direction);
        }
        _characterAnimController.TeleportToPosition(vector3, false);
    }

    public bool IsLookToVector(Vector3 vector3)
    {
        Transform viewTr = GetCharacterViewController().transform;
        Vector3 viewPosition = viewTr.position;
        Vector3 currentForward = viewTr.forward;
        Vector3 directionToNext = (vector3 - viewPosition).normalized;
        float angle = Vector3.Angle(currentForward, directionToNext);
        return angle == 0;
    }

    public Vector3 GetPosition()
    {
        if (_currentBuilding && (_characterAnimController == null || !_characterAnimController.gameObject.activeSelf))
            return _currentBuilding.GetExitPosition;

        return GetCharacterViewController().transform.position;
    }

    public void SetTask(ITask task)
    {
        if (_settlementController)
            _settlementController.RemoveCharacterAsSettlement(this);

        if (task == null)
            return;

        _task = task;
    }

    public void RemoveTask(ITask task)
    {
        if (_task != task)
            return;

        _task = null;

        if (_currentBuilding)
        {
            SetWorkerInBuilding(_currentBuilding);
        }
        else
        {
            if (_settlementController)
                _settlementController.SetCharacterAsSettlement(this);
        }
    }

    public string GetUID() => UID;

    public bool IsHaveTask(ITask task = null)
    {
        if (task == null)
            return _task != null;

        return _task == task;
    }

    public void HideView()
    {
        _characterAnimController.Hide();
        _characterAnimController = null;
    }

    public void SetPath(List<Vector3> pathPoints)
    {
        CharacterAnimController characterAnimController = GetCharacterViewController();
        characterAnimController.SetPath(pathPoints);
    }
    #endregion ITaskRunner

    #region ICharacter
    public TypeBySquadTurn TypeBySquadTurn => _workerModel.GetTypeBySquadTurn();
    public string UID => _workerModel.UID;
    public CharacterModel CharacterModel => _workerModel;
    public void SetSettlement(SettlementController settlementController)
    {
        if (_settlementController != settlementController)
            _settlementController = settlementController;
    }

    public CharacterAnimController GetCharacterViewController()
    {
        if (_characterAnimController != null)
            return _characterAnimController;

        _characterAnimController = _mainAnimControllerPool.GetCharacterAnimController(_workerModel);
        return _characterAnimController;
    }
    #endregion ICharacter
}