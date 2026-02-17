using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.Events;
using Zenject;

public class CharacterAnimController : MonoBehaviour
{
    [SerializeField] private Animator _currentAnimator;
    [SerializeField] private Transform _panelPosition;
    public ActionType GetCurrentAnimation => _showingAction;
    private Vector3 _previousPosition;
    private bool _isMoving;
    private ActionType _showingAction = ActionType.None;
    private CharacterModel _characterModel;
    private MainAnimControllerPool _mainAnimControllerPool;
    private string _currentViewName;
    private Coroutine _movingCoroutine;
    public bool IsHaveMovingCoroutine => _movingCoroutine != null;
    private Dictionary<string, float> _animationDurations = new Dictionary<string, float>();
    private CharacterBaseController _currentCharacterController;

    [Inject]
    public void Construct(MainAnimControllerPool mainAnimControllerPool)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
    }

    private void OnDisable()
    {
        SetAction(ActionType.None);
        StopMoving();
        _characterModel = null;
        if (_currentCharacterController != null)
        {
            CharacterBaseController character = _currentCharacterController;
            _currentCharacterController = null;
            character.DisableCharacterViewController();
        }

        _mainAnimControllerPool.DisableCharacterAnimController(this);
    }

    private void Awake()
    {
        CacheAnimationDurations();
    }

    private void CacheAnimationDurations()
    {
        if (_currentAnimator.runtimeAnimatorController == null) return;

        AnimationClip[] clips = _currentAnimator.runtimeAnimatorController.animationClips;

        foreach (AnimationClip clip in clips)
        {
            _animationDurations[clip.name] = clip.length;
        }
    }

    public float GetCachedAnimationDuration(string clipName)
    {
        if (_animationDurations.TryGetValue(clipName, out float duration))
            return duration;

        return 0f;
    }

    // public void Hide()
    // {

    //     SetAction(ActionType.None);
    //     StopMoving();
    //     _characterModel = null;
    //     if (_currentCharacterController != null)
    //     {
    //         _currentCharacterController.GiveCharacterViewController();
    //         _currentCharacterController = null;
    //     }

    //     if (_characterPool)
    //         _characterPool.DisableCharacterAnimController(this);
    //     gameObject.SetActive(false);
    // }

    public void Initialize(CharacterModel characterModel, CharacterBaseController character = null)
    {
        _characterModel = characterModel;
        if (!_currentAnimator)
            _currentAnimator = GetComponent<Animator>();
        if (character != null)
            _currentCharacterController = character;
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
        // if (actionType == ActionType.Attack)
        // {
        //     _currentAnimator.SetTrigger(_characterModel.GetAttackType.ToString() + actionType.ToString());
        //     return;
        // }

        if (_showingAction == actionType)
            return;

        if (_showingAction != ActionType.None)
        {
            if (_showingAction == ActionType.Attack)
                _currentAnimator.SetBool(_characterModel.GetAttackType().ToString() + _showingAction.ToString(), false);
            else
                _currentAnimator.SetBool(_showingAction.ToString(), false);
        }


        _showingAction = actionType;
        if (actionType != ActionType.None)
        {
            if (actionType == ActionType.Attack)
                _currentAnimator.SetBool(_characterModel.GetAttackType().ToString() + actionType.ToString(), true);
            else
                _currentAnimator.SetBool(actionType.ToString(), true);
        }
    }

    public void LookTo(Vector3 direction)
    {
        direction.y = 0;

        if (direction == Vector3.zero)
            return;

        if (direction.sqrMagnitude < 0.001f)
            return;

        transform.rotation = Quaternion.LookRotation(direction);
    }

    public void TeleportToPosition(Vector3 position, bool setOnCenterGrid = true)
    {
        if (setOnCenterGrid)
            position = ManagerTerrainGrid.Instance.Vector3ToTerrainPos(position);
        gameObject.transform.position = position;
    }

    public void SetPath(List<List<Vector3>> path, bool loop = false, bool pauseBetween = false, UnityAction afterAction = null)
    {
        StopMoving();

        _movingCoroutine = StartCoroutine(PathAnimation(path, loop, pauseBetween, afterAction));
    }

    public void SetPath(List<Vector3> path, bool loop = false, UnityAction afterAction = null)
    {
        StopMoving();

        _movingCoroutine = StartCoroutine(PathAnimation(new() { path }, loop, false, afterAction));
    }

    public void StopMoving()
    {
        if (_movingCoroutine == null)
            return;

        StopCoroutine(_movingCoroutine);
        _movingCoroutine = null;
    }

    private IEnumerator PathAnimation(List<List<Vector3>> path, bool loop = false, bool pauseBetween = false, UnityAction afterAction = null)
    {
        for (int x = 0; x < path.Count; x++)
        {
            yield return MoveToPath(path[x], true);

            if (pauseBetween)
                yield return new WaitForSeconds(1f);

            if (x == path.Count - 1 && loop)
            {
                for (int i = x; i > -1; i--)
                {
                    yield return MoveToPath(path[i], false);

                    if (pauseBetween)
                        yield return new WaitForSeconds(1f);
                }
                x = -1;
            }
        }
        _movingCoroutine = null;
        afterAction?.Invoke();
    }

    private IEnumerator MoveToPath(List<Vector3> path, bool moveForvard)
    {
        if (moveForvard)
            for (int i = 0; i < path.Count; i++)
                yield return MoveToPosition(path[i]);
        else
            for (int i = path.Count - 1; i >= 0; i--)
                yield return MoveToPosition(path[i]);
    }

    private IEnumerator MoveToPosition(Vector3 targetPosition)
    {
        Vector3 startPosition = transform.position;
        Vector3 direction = (targetPosition - startPosition).normalized;
        LookTo(direction);

        float journeyLength = Vector3.Distance(startPosition, targetPosition);
        float journeyTime = journeyLength / GameSettings.CharacterSpeed;
        float elapsedTime = 0f;

        while (elapsedTime < journeyTime)
        {
            elapsedTime += Time.deltaTime;
            float fractionOfJourney = elapsedTime / journeyTime;
            transform.position = Vector3.Lerp(startPosition, targetPosition, fractionOfJourney);
            yield return null;
        }
        transform.position = targetPosition;
    }

    public Vector3 GetPanelPosition()
    {
        return _panelPosition.position;
    }
}
