using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class WorkerController : CharacterTaskRunner, ICharacter, IInteractPanelObject
{
    [SerializeField] private CharacterAnimController _characterAnimController;
    [SerializeField] private WorkerModel _workerModel;
    [SerializeField] private List<CharacterTalk> _dialog;
    private BuildingController _currentBuilding;
    private CharacterAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;
    private Dictionary<Profession, int> _professionLevels = new Dictionary<Profession, int>();
    private Dictionary<Profession, int> _professionExperience = new Dictionary<Profession, int>();
    private bool _isHavePlayerThis => _playerData == null;
    public bool IsFree => !_currentBuilding && _task == null;
    public BuildingController CurrentBuilding => _currentBuilding;

    [Inject]
    public void Construct(MainAnimControllerPool mainAnimControllerPool, PlayerData playerData, UIManager uiManager, GameSettings gameSettings, WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        if (!_workerModel || !_characterAnimController)
        {
            FileLogger.LogError($"Can't Initialize CharacterAnimController on {this} because missing WorkerModel or CharacterAnimController");
            gameObject.SetActive(false);
            return;
        }

        worldObjectRegistrationManager.StartCoroutine(InitializeNotPlayerCharacterController());
    }

    private IEnumerator InitializeNotPlayerCharacterController()
    {
        yield return new WaitWhile(() => !_playerData.IsInitialized());

        if (_playerData.IsHaveCharacterModel(_workerModel))
        {
            gameObject.SetActive(false);
            yield break;
        }

        _characterAnimController.Initialize(_workerModel, _mainAnimControllerPool);
        _characterAnimController.TeleportToPosition(transform.position);
        _uiManager.ObjectPanelPool.AddPanelObject(this);
        _worldObjectRegistrationManager.RegisterWordObject(this, this);

    }

    public WorkerController(MainAnimControllerPool mainAnimControllerPool, WorkerModel workerModel, SettlementController settlementController, GameSettings gameSettings, WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _workerModel = workerModel;
        _settlementController = settlementController;
        _gameSettings = gameSettings;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        _worldObjectRegistrationManager.RegisterWordObject(this, this);
        GetCharacterViewController();
        _characterAnimController.Initialize(_workerModel, mainAnimControllerPool);
    }

    public IEnumerator Interaction()
    {
        if (_dialog != null)
            yield return StartCoroutine(_uiManager.DialogPanel.ShowDialog(_dialog));

        if (!_isHavePlayerThis)
        {
            _playerData.AddWorker(this);
            _uiManager.ObjectPanelPool.RemovePanelObject(this);
        }
    }

    public string GetCurrentTaskUid()
    {
        if (_currentBuilding)
            return _currentBuilding.UID;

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

    #region TaskRunner
    public override void SetAction(ActionType actionType)
    {
        if (_characterAnimController.GetCurrentAnimation != actionType)
            _characterAnimController.SetAction(actionType);
    }

    public override void LookTo(Vector3 direction)
    {
        _characterAnimController.LookTo(direction);
    }
    public override void SetPositionWithRotation(Vector3 vector3)
    {
        Transform viewTr = _characterAnimController.transform;
        if (!IsLookToVector(vector3))
        {
            Vector3 direction = (vector3 - viewTr.position).normalized;
            LookTo(direction);
        }
        _characterAnimController.TeleportToPosition(vector3, false);
    }

    public override bool IsLookToVector(Vector3 vector3)
    {
        Transform viewTr = _characterAnimController.transform;
        Vector3 viewPosition = viewTr.position;
        Vector3 currentForward = viewTr.forward;
        Vector3 directionToNext = (vector3 - viewPosition).normalized;
        float angle = Vector3.Angle(currentForward, directionToNext);
        return angle == 0;
    }

    public override Vector3 GetPosition()
    {
        if (_currentBuilding)
            return _currentBuilding.GetExitPosition;

        return _characterAnimController.transform.position;
    }

    public override void SetTask(ITask task)
    {
        if (_settlementController)
            _settlementController.RemoveCharacterAsSettlement(this);
        base.SetTask(task);
    }

    public override void RemoveTask(ITask task)
    {
        base.RemoveTask(task);
        if (_settlementController)
            _settlementController.SetCharacterAsSettlement(this);
    }

    public override string GetUID() { return UID; }

    #endregion TaskRunner

    #region ICharacter
    public TypeBySquadTurn TypeBySquadTurn => _workerModel.TypeBySquadTurn;
    public string UID => _workerModel.UID;
    public ICharacterModel CharacterModel => _workerModel;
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

    #region IInteractPanelObject
    public void Interact()
    {
        StartCoroutine(Interaction());
    }

    public bool IsNeedShowPanel()
    {
        return !_isHavePlayerThis || _dialog != null;
    }

    public Vector3 GetPanelPosition()
    {
        return _characterAnimController.GetPanelPosition();
    }

    public Sprite GetPanelIcon()
    {
        return _gameSettings.addCharacterIcon;
    }
    #endregion IInteractPanelObject
}