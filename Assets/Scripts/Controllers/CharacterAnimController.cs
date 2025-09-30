using UnityEngine;

public class CharacterAnimController : MonoBehaviour
{
    [SerializeField] private Animator _currentAnimator;
    [SerializeField] private CharacterViewController _characterViewController;

    private Vector3 _previousPosition;
    private bool _isMoving;
    private ActionType _showingAction = ActionType.None;

    private void OnDisable()
    {
        ShowAction(ActionType.None);
    }

    public void Onable()
    {
        if (!_currentAnimator)
            _currentAnimator = GetComponent<Animator>();
    }

    private void FixedUpdate()
    {
        UpdateMove();
        UpdateAnimatorParameters();
    }

    private void UpdateMove()
    {
        Vector3 currentPosition = transform.position;
        _isMoving = currentPosition != _previousPosition;
        _previousPosition = currentPosition;
    }

    private void UpdateAnimatorParameters()
    {
        if (!_currentAnimator || !_currentAnimator.isActiveAndEnabled)
            return;

        _currentAnimator.SetBool("Move", _isMoving);

        if (_characterViewController)
            ShowAction(_characterViewController.GetCurrentAction);
    }

    public void ShowAction(ActionType actionType)
    {
        if (_showingAction == actionType)
            return;
        if (_showingAction != ActionType.None)
            _currentAnimator.SetBool(_showingAction.ToString(), false);

        _showingAction = actionType;
        if (actionType != ActionType.None)
            _currentAnimator.SetBool(actionType.ToString(), true);
    }
}
