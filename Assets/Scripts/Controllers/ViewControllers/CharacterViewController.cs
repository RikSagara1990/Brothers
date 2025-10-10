using UnityEngine;

public class CharacterViewController : MovingViewController
{
    public enum TypeBySquadTurn
    {
        Hero = 0, Warrior = 1, Fighter = 3, Archer = 4, Worker = 5
    }

    [SerializeField] private TypeBySquadTurn _type;
    [SerializeField] private SquadViewController _squadVC;
    [SerializeField] private float _squadSpeedMultiplier = 1f;

    public TypeBySquadTurn CharacterType => _type;
    private WorkerController _currentController;
    private ActionType _currentAction = ActionType.None;
    public ActionType GetCurrentAction => _currentAction;


    public void SetController(WorkerController model)
    {
        _currentController = model;
        SetView();
    }

    private void SetView()
    {
        foreach (Transform child in transform)
        {
            if (child.name == "Armature")
                continue;
            child.gameObject.SetActive(child.name == _currentController.UID);
        }
    }

    private void OnEnable()
    {
        if (_testPath && !_squadVC)
            StartCoroutine(SetPathFromLineRender(_testPath));
    }

    public void SetSquad(SquadViewController squadViewController)
    {
        _squadVC = squadViewController;
        TeleportToPosition(_squadVC.GetCharacterPosition(this));
    }

    private void FixedUpdate()
    {
        if (_squadVC)
            UpdateSquadPosition();
    }

    public void SetAction(ActionType actionType)
    {
        _currentAction = actionType;
    }

    private void UpdateSquadPosition()
    {
        Vector3 startPosition = transform.position;
        Vector3 targetPosition = _squadVC.GetCharacterPosition(this);

        float distance = Vector3.Distance(transform.position, targetPosition);
        if (distance <= 0.1f)
            return;

        Vector3 direction = (targetPosition - startPosition).normalized;
        base.LookTo(direction);
        if (distance > 0.5)
        {
            float acceleration = Mathf.Clamp(distance * _squadSpeedMultiplier, 1f, 10f);
            float effectiveSpeed = Speed * acceleration;

            float t = effectiveSpeed * Time.fixedDeltaTime / Mathf.Max(distance, 0.1f);
            transform.position = Vector3.Lerp(transform.position, targetPosition, t);
        }
        else
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, Speed * Time.fixedDeltaTime);
        }
    }
}
