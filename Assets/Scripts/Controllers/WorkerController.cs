using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class WorkerController : TaskRunner, ICharacter, IInteractPanelObject
{
    [SerializeField] private CharacterAnimController _characterAnimController;
    [SerializeField] private WorkerModel _workerModel;
    [SerializeField] private List<CharacterTalk> _dialog;
    private BuildingController _currentBuilding;
    private CharacterAnimControllerPool _mainAnimControllerPool;
    private SettlementController _settlementController;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private bool _isHavePlayerThis => _playerData == null;


    public bool IsFree => !_currentBuilding && _task == null;

    #region TaskRunner
    public override void SetAction(ActionType actionType)
    {
        if (_characterAnimController.GetCurrentAnimation != actionType)
            _characterAnimController.SetAction(actionType);
    }

    protected override void LookTo(Vector3 direction)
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

    protected override bool IsLookToVector(Vector3 vector3)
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
        return _characterAnimController.transform.position;
    }
    #endregion IInteractPanelObject

    [Inject]
    public void Construct(MainAnimControllerPool mainAnimControllerPool, PlayerData playerData, UIManager uiManager)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _uiManager = uiManager;
        _playerData = playerData;
        if (!_workerModel || !_characterAnimController)
        {
            FileLogger.LogError($"Can't Initialize CharacterAnimController on {this} because missing WorkerModel or CharacterAnimController");
            gameObject.SetActive(false);
            return;
        }
        if (playerData.IsHaveCharacterModel(_workerModel))
        {
            gameObject.SetActive(false);
            return;
        }

        InitializeNotPlayerCharacterController();
    }

    private void InitializeNotPlayerCharacterController()
    {
        _characterAnimController.Initialize(_workerModel, _mainAnimControllerPool);
        _characterAnimController.TeleportToPosition(transform.position);
        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    public WorkerController(MainAnimControllerPool mainAnimControllerPool, WorkerModel workerModel, SettlementController settlementController)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _workerModel = workerModel;
        _settlementController = settlementController;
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
}