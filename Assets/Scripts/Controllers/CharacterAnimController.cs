using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;

public class CharacterAnimController : MonoBehaviour
{
    [SerializeField] private Animator _currentAnimator;
    public ActionType GetCurrentAnimation => _showingAction;
    private Vector3 _previousPosition;
    private bool _isMoving;
    private ActionType _showingAction = ActionType.None;
    private ICharacterModel _characterModel;
    private CharacterAnimControllerPool _characterPool;
    private string _currentViewName;
    private IEnumerator _movingCoroutine;
    public bool IsHaveMovingCoroutine => _movingCoroutine != null;

    private void OnDisable()
    {
        SetAction(ActionType.None);
    }

    public void Hide()
    {
        SetAction(ActionType.None);
        _characterModel = null;
        if (_characterPool)
            _characterPool.DisableCharacterAnimController(this);
    }

    private void OnEnable()
    {
        if (_characterModel == null)
        {
            gameObject.SetActive(false);
            return;
        }
    }

    public void Initialize(ICharacterModel characterModel, CharacterAnimControllerPool characterPool)
    {
        _characterPool = characterPool;
        _characterModel = characterModel;
        if (!_currentAnimator)
            _currentAnimator = GetComponent<Animator>();
        SetView();
        gameObject.SetActive(true);
    }

    private void SetView()
    {
        if (_currentViewName == _characterModel.UID)
            return;
        foreach (Transform child in transform)
        {
            if (child.name == "Armature")
                continue;

            if (child.name == _characterModel.UID)
            {
                child.gameObject.SetActive(true);
                _currentViewName = _characterModel.UID;
            }
            else
            {
                child.gameObject.SetActive(false);
            }
        }
        if (_currentViewName != _characterModel.UID)
            FileLogger.LogError($"Missing characteerView for {_characterModel.UID} in CharacterAnimController {this}");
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
    }

    public void SetAction(ActionType actionType)
    {
        if (_showingAction == actionType)
            return;
        if (_showingAction != ActionType.None)
            _currentAnimator.SetBool(_showingAction.ToString(), false);

        _showingAction = actionType;
        if (actionType != ActionType.None)
            _currentAnimator.SetBool(actionType.ToString(), true);
    }

    public void LookTo(Vector3 direction)
    {
        transform.rotation = Quaternion.LookRotation(direction);
    }

    public void TeleportToPosition(Vector3 position)
    {
        Vector3 teleportPos = ManagerTerrainGrid.Instance.Vector3ToTerrainPos(position);
        gameObject.transform.position = teleportPos;
    }

    public IEnumerator SetPath(List<Vector3> path, bool loop = false, bool pauseBetween = false)
    {
        StopMoving();

        _movingCoroutine = PathAnimation(path, loop, pauseBetween);
        StartCoroutine(_movingCoroutine);
        return _movingCoroutine;
    }

    public void StopMoving()
    {
        if (_movingCoroutine == null)
            return;

        StopCoroutine(_movingCoroutine);
        _movingCoroutine = null;
    }

    private IEnumerator PathAnimation(List<Vector3> path, bool loop = false, bool pauseBetween = false)
    {
        bool isPathCompleted = false;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 startPosition = transform.position;
            Vector3 targetPosition = path[i];

            Vector3 direction = (targetPosition - startPosition).normalized;
            LookTo(direction);

            float journeyLength = Vector3.Distance(startPosition, targetPosition);
            float startTime = 0f;

            while (Vector3.Distance(transform.position, targetPosition) > 0.1f)
            {
                startTime += Time.fixedDeltaTime;
                float distanceCovered = startTime * GameSettings.CharacterSpeed;
                float fractionOfJourney = distanceCovered / journeyLength;

                transform.position = Vector3.Lerp(startPosition, targetPosition, fractionOfJourney);
                yield return null;
            }
            transform.position = targetPosition;

            if (!isPathCompleted && pauseBetween)
                yield return new WaitForSeconds(1f);

            if (i == path.Count - 1 && loop)
                i = -1;
        }
        _movingCoroutine = null;
    }
}
