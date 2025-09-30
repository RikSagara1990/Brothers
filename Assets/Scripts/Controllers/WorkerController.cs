using UnityEngine;

public class WorkerController
{
    private WorkerModel _workerModel;
    private BuildingController _currentBuilding;
    private ResourceTask _resourceTask;
    private LocalPlayerViewCharacterPool _characterPool;
    private CharacterViewController _characterViewController => GetCharacterViewController();

    public bool IsFree => !(_currentBuilding || _resourceTask != null);
    public string UID => _workerModel.UID;
    public bool IsViewActive => _characterPool.IsActiveViewController(this);

    public WorkerController(LocalPlayerViewCharacterPool characterPool, WorkerModel workerModel)
    {
        _characterPool = characterPool;
        _workerModel = workerModel;
    }

    public void RemoveTask()
    {
        _characterPool.DisableCharacter(this);
        _resourceTask = null;
    }

    public void SetTask(ResourceTask ResourceTask)
    {
        if (ResourceTask == null)
            return;

        _resourceTask = ResourceTask;
    }

    public void Do(ActionType actionType)
    {
        if (_characterViewController.GetCurrentAction != actionType)
            _characterViewController.SetAction(actionType);
    }

    private CharacterViewController GetCharacterViewController()
    {
        CharacterViewController characterViewController;

        if (!_characterPool.TryGetCharacterViewController(this, out characterViewController))
        {
            _characterPool.EnableCharacter(this, trPosition: _currentBuilding ? _currentBuilding.transform : null);
            _characterPool.TryGetCharacterViewController(this, out characterViewController);
        }

        return characterViewController;
    }

    public void SetPositionWithRotation(Vector3 vector3)
    {
        Transform viewTr = _characterViewController.transform;
        if (!IsLookToVector(vector3))
        {
            Vector3 direction = (vector3 - viewTr.position).normalized;
            LookTo(direction);
        }
        viewTr.position = vector3;
    }

    private bool IsLookToVector(Vector3 vector3)
    {
        Transform viewTr = _characterViewController.transform;
        Vector3 viewPosition = viewTr.position;
        Vector3 currentForward = viewTr.forward;
        Vector3 directionToNext = (vector3 - viewPosition).normalized;
        float angle = Vector3.Angle(currentForward, directionToNext);
        return angle == 0;
    }

    public Vector3 GetPosition()
    {
        if (_characterViewController)
            return _characterViewController.transform.position;
        else
            return _characterPool.GetStartPosition();
    }

    private void LookTo(Vector3 direction)
    {
        _characterViewController.transform.rotation = Quaternion.LookRotation(direction);
    }
}
