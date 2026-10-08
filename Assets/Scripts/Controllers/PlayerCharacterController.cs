using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class PlayerCharacterController : CharacterBaseController, ITaskRunner, IDisposable, ILoadingDataObject
{
    public override bool IsPlayerCharacter => true;
    public override string UID => _uid;
    private BuildingController _currentBuilding;
    private Dictionary<Profession, int> _professionLevels = new Dictionary<Profession, int>();
    //todo need remove and take it from experience for replication's optimization
    private Dictionary<Profession, int> _professionExperience = new Dictionary<Profession, int>();
    private PlayerData _playerData;
    private LoadSceneManager _loadSceneManager;
    public bool IsFree => _currentBuilding == null && _task == null && SquadController == null;
    public BuildingController CurrentBuilding => _currentBuilding;
    protected DataManager _dataManager;
    protected WorldObjectRegistrationManager _worldObjectRegistrationManager;
    protected ITask _task;
    private bool _isDisposed = false;
    private ServiceRegistry _serviceRegistry;

    [Inject]
    public void Construct(
        PlayerData playerData,
        LoadSceneManager loadSceneManager,
        DataManager dataManager,
        WorldObjectRegistrationManager worldObjectRegistrationManager,
        ServiceRegistry serviceRegistry
        //for CharacterBaseController
        // CharacterModel model,
        // CharacterAnimController characterAnimController,
        // string uid,
        // MainControllerPool mainAnimControllerPool,
        // ManagerTerrainGrid managerTerrainGrid,
        // GameSettings gameSettings)
    )
    {
        //base.Construct(model, characterAnimController, uid, mainAnimControllerPool, managerTerrainGrid, gameSettings);
        _loadSceneManager = loadSceneManager;
        _playerData = playerData;
        _dataManager = dataManager;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _serviceRegistry = serviceRegistry;
        _loadSceneManager.StartedUnloadScene += (sceneName) => HideView();
        _worldObjectRegistrationManager.RegistrationObject(this);
    }

    public void Dispose()
    {
        if (_isDisposed) return;

        _loadSceneManager.StartedUnloadScene -= (sceneName) => HideView();
        _dataManager.UnsubscribeSerializeObject(this);
        _worldObjectRegistrationManager.UnregistrationObject(this);

        _isDisposed = true;
    }

    public string GetCurrentTaskUid()
    {
        if (_currentBuilding)
            return _currentBuilding.GetName;

        if (SquadController != null)
            return $"#SquadChoosePanelPlayerSquad {_playerData.Squads.IndexOf((PlayerSquadController)SquadController) + 1}";

        if (_task != null)
            return _task.GetTaskType.ToString() + "Task";

        return "";
    }

    public ITask GetCurrentTask()
    {
        return _task;
    }

    public int GetProfessionLevel(Profession profession)
    {
        if (_professionLevels != null && _professionLevels.ContainsKey(profession))
            return _professionLevels[profession];

        return _model.GetProfessionLevel(profession);
    }
    public float GetProfessionProgress(Profession profession)
    {
        if (_professionExperience == null || !_professionExperience.ContainsKey(profession))
            return 0;

        int currentLevel = GetProfessionLevel(profession);
        int maxExperience = _gameSettings.GetMaxProfessionExperience(currentLevel, _model.GetRareType);
        return _professionExperience[profession] / maxExperience;
    }

    public void SetProfessionExperience(Profession profession, int experience)
    {
        _professionExperience.TryAdd(profession, experience);
        int currentLevel = GetProfessionLevel(profession);
        int maxExperience = _gameSettings.GetMaxProfessionExperience(currentLevel, _model.GetRareType);
        if (_professionExperience[profession] > maxExperience)
        {
            if (_professionLevels.ContainsKey(profession))
                _professionLevels[profession] = currentLevel + 1;
            else
                _professionLevels.Add(profession, currentLevel + 1);
            _professionExperience[profession] = 0;
        }
    }

    private bool TryToGetSettlementController()
    {
        _settlementController = _serviceRegistry.Get<SettlementController>();
        return _settlementController != null;
    }

    public void SetWorkerInBuilding(BuildingController buildingController = null)
    {
        if (_currentBuilding != null)
        {
            CharacterSpineAnimation animController = EnableView();
            animController.TeleportToPosition(GetPosition());
            if (TryToGetSettlementController())
                _settlementController.GetRandomPathInBound(this);

            _currentBuilding = buildingController;

            if (buildingController == null)
                return;


            if (buildingController.GetCurrentWorker != this)
                buildingController.SetWorker(this);

            List<Vector3> pathPoints = _managerTerrainGrid.GetPathOnVectors(base.GetPosition(), buildingController.GetExitPosition, true);
            CharacterSpineAnimation characterAnimController = EnableView();
            characterAnimController.SetPath(pathPoints, false, () => DisableView());
        }
    }

    #region ITaskRunner
    public void SetAction(ActionType actionType)
    {
        if (CharacterAnimController.GetCurrentAnimation() != actionType.ToString())
            CharacterAnimController.SetAction(actionType);
    }

    public void LookTo(Vector3 direction)
    {
        CharacterAnimController.LookTo(direction);
    }
    public void SetPositionWithRotation(Vector3 vector3)
    {
        Transform viewTr = EnableView().transform;
        if (!IsLookToVector(vector3))
        {
            Vector3 direction = (vector3 - viewTr.position).normalized;
            LookTo(direction);
        }
        CharacterAnimController.TeleportToPosition(vector3, false);
    }

    public bool IsLookToVector(Vector3 vector3)
    {
        Transform viewTr = EnableView().transform;
        Vector3 viewPosition = viewTr.position;
        Vector3 currentForward = viewTr.forward;
        Vector3 directionToNext = (vector3 - viewPosition).normalized;
        float angle = Vector3.Angle(currentForward, directionToNext);
        return angle == 0;
    }

    public override Vector3 GetPosition()
    {
        if (_currentBuilding && (CharacterAnimController == null || !CharacterAnimController.gameObject.activeSelf))
            return _currentBuilding.GetExitPosition;

        return base.GetPosition();
    }

    public void SetTask(ITask task)
    {
        if (TryToGetSettlementController())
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
            if (TryToGetSettlementController())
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
        DisableView();
    }

    public void SetPath(List<Vector3> pathPoints)
    {
        CharacterSpineAnimation characterAnimController = EnableView();
        characterAnimController.SetPath(pathPoints);
    }
    #endregion ITaskRunner

    #region ILoadingDataObject
    public void LoadData(JObject data)
    {
        if (data == null)
            return;

        int level = data["level"]?.Value<int>() ?? 1;
        if (level != Level)
            SetLevel(level);

        if (data["hp"] != null)
        {
            int hp = data["hp"]?.Value<int>() ?? 1;
            SetHealth(hp);
        }

        if (data["professions"] != null)
        {
            var professionsToken = data["professions"];
            {
                foreach (Profession type in Enum.GetValues(typeof(Profession)))
                {
                    if (type == Profession.None)
                        continue;

                    int value = professionsToken[type.ToString()]?.Value<int>() ?? 0;
                    if (value != 0)
                    {
                        if (!_professionExperience.ContainsKey(type))
                            _professionExperience.Add(type, value);
                        else if (_professionExperience[type] != value)
                            _professionExperience[type] = value;

                    }
                }
            }
        }
    }
    #endregion ILoadingDataObject
}