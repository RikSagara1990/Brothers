using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Events;
using Zenject;

public class CharacterSpineAnimation : MonoBehaviour
{
    public const string PathToResources = "Spine/Characters";
    [SerializeField] private SkeletonAnimation _skeletonAnimation;
    [SerializeField] private Transform _panelPosition;
    public ActionType GetCurrentAnimation => _showingAction;
    private Vector3 _previousPosition;
    private bool _isMoving;
    protected ActionType _showingAction = ActionType.None;
    protected CharacterModel _characterModel;
    private MainControllerPool _mainAnimControllerPool;
    protected string _currentViewName;
    private UniTask _movingTask;
    private CancellationTokenSource _movingCTS;
    public bool IsHaveMovingTask => _movingTask.Status == UniTaskStatus.Pending;
    private Dictionary<string, float> _animationDurations = new Dictionary<string, float>();
    private IAnimControllerRunner _currentControllerRunner;
    private ManagerTerrainGrid _managerTerrainGrid;
    private GameObject _runnerGO;

    [Inject]
    public void Construct(MainControllerPool mainAnimControllerPool, ManagerTerrainGrid managerTerrainGrid)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _managerTerrainGrid = managerTerrainGrid;
    }

    private void OnDisable()
    {
        if (_currentControllerRunner != null || _characterModel != null)
            FileLogger.LogWarning("Error disabling characterAnimController", gameObject);
    }

    private void UnSubscribeRunner()
    {
        SetAction(ActionType.None);
        StopMoving();
        _characterModel = null;
        if (_currentControllerRunner != null)
        {
            //_currentControllerRunner.ClearAnimController(this);
            _currentControllerRunner = null;
        }

        //_mainAnimControllerPool.SetInFreeCharacterAnimControllers(this);
    }

    public void Disable()
    {
        UnSubscribeRunner();
        gameObject.SetActive(false);
    }

    private void Awake()
    {
        CacheAnimationDurations();
    }

    private void CacheAnimationDurations()
    {
        if (_skeletonAnimation == null) return;

        ExposedList<Spine.Animation> animations = _skeletonAnimation.Skeleton.Data.Animations;

        foreach (Spine.Animation animation in animations)
        {
            _animationDurations[animation.Name] = animation.Duration;
        }
    }

    public float GetCachedAnimationDuration(string clipName)
    {
        if (_animationDurations.TryGetValue(clipName, out float duration))
            return duration;

        return 0f;
    }

    public void Initialize(CharacterModel characterModel, IAnimControllerRunner runner)
    {
        _characterModel = characterModel;
        if (!_skeletonAnimation)
            _skeletonAnimation = GetComponent<SkeletonAnimation>();
        // if (_currentControllerRunner != null)
        //     _currentControllerRunner.ClearAnimController(this);
        if (runner != null)
        {
            _currentControllerRunner = runner;
            if (runner is MonoBehaviour monoBehaviour)
                _runnerGO = monoBehaviour.gameObject;
        }

        SetView();
        gameObject.SetActive(true);
    }

    protected virtual void SetView()
    {
        if (_currentViewName == _characterModel.UID)
            return;

        if (_skeletonAnimation.skeletonDataAsset.name == _characterModel.UID)
        {
            _currentViewName = _characterModel.UID;
            return;
        }

        SkeletonDataAsset skeletonData = Resources.Load<SkeletonDataAsset>($"{PathToResources}/{_characterModel.UID}/{_characterModel.UID}_SkeletonData");
        if (skeletonData == null)
        {
            FileLogger.Log($"Missing characteerView for {_characterModel.UID} in CharacterSpineAnimation {this}", gameObject);

            string differentUid = Regex.Replace(_characterModel.UID, @"\d+$", "1"); ;
            skeletonData = Resources.Load<SkeletonDataAsset>($"{PathToResources}/{differentUid}/{differentUid}_SkeletonData");
        }

        if (skeletonData == null)
            skeletonData = Resources.Load<SkeletonDataAsset>($"{PathToResources}/Warrior1/Warrior1_SkeletonData");

        if (skeletonData == null)
        {
            _currentViewName = "";
            FileLogger.LogError($"Critical: SkeletonData is NULL for {_characterModel.UID}", gameObject);
            return;
        }

        _skeletonAnimation.AnimationState?.ClearTracks();
        _skeletonAnimation.skeletonDataAsset = skeletonData;
        _skeletonAnimation.Initialize(true);

        _currentViewName = _characterModel.UID;
    }

    private void FixedUpdate()
    {
        UpdateMove();
        if (gameObject.name != "BattleAnimController")
            UpdateMovingParameters();
    }

    private void UpdateMove()
    {
        Vector3 currentPosition = transform.position;
        _isMoving = currentPosition != _previousPosition;
        _previousPosition = currentPosition;
    }

    private void UpdateMovingParameters()
    {
        if (!_skeletonAnimation || !gameObject.activeInHierarchy)
            return;

        SetAction(_isMoving ? ActionType.Move : ActionType.Idle);
    }


    public void SetAction(ActionType actionType)
    {
        if (_showingAction == actionType || _skeletonAnimation == null || !gameObject.activeSelf || _currentViewName == null)
            return;

        if (actionType != ActionType.None)
        {
            bool loop = actionType is ActionType.Move or ActionType.Idle;
            _skeletonAnimation.AnimationState.SetAnimation(1, actionType.ToString(), loop);
        }
    }

    public void LookTo(Vector3 direction)
    {
        // direction.y = 0;

        // if (direction == Vector3.zero)
        //     return;

        // if (direction.sqrMagnitude < 0.001f)
        //     return;

        // transform.rotation = Quaternion.LookRotation(direction);
    }

    public void TeleportToPosition(Vector3 position, bool setOnCenterGrid = true)
    {
        if (setOnCenterGrid)
            position = _managerTerrainGrid.Vector3ToTerrainPos(position);
        gameObject.transform.position = position;
    }

    public void SetPath(List<List<Vector3>> path, bool loop = false, bool pauseBetween = false, UnityAction afterAction = null)
    {
        StopMoving();

        _movingCTS?.Dispose();
        _movingCTS = new CancellationTokenSource();
        _movingTask = PathAnimation(path, loop, pauseBetween, afterAction, cancellationToken: _movingCTS.Token);
    }

    public void SetPath(List<Vector3> path, bool loop = false, UnityAction afterAction = null)
    {
        StopMoving();

        _movingCTS?.Dispose();
        _movingCTS = new CancellationTokenSource();
        _movingTask = PathAnimation(new() { path }, loop, false, afterAction, cancellationToken: _movingCTS.Token);
    }

    public void StopMoving()
    {
        if (!IsHaveMovingTask)
            return;

        _movingCTS?.Cancel();
    }

    private async UniTask PathAnimation(List<List<Vector3>> path, bool loop = false, bool pauseBetween = false, UnityAction afterAction = null, CancellationToken cancellationToken = default)
    {
        try
        {
            if (path != null)
            {
                for (int x = 0; x < path.Count; x++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await MoveToPath(path[x], true, cancellationToken);

                    if (pauseBetween)
                        await UniTask.WaitForSeconds(1, cancellationToken: cancellationToken);

                    if (x == path.Count - 1 && loop)
                    {
                        for (int i = x; i > -1; i--)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            await MoveToPath(path[i], false, cancellationToken);

                            if (pauseBetween)
                                await UniTask.WaitForSeconds(1, cancellationToken: cancellationToken);
                        }
                        x = -1;
                    }
                }
            }

            afterAction?.Invoke();
        }
        catch (OperationCanceledException)
        {
            // Движение отменили — ничего не делаем
        }
        finally
        {
            _movingTask = default;
        }
    }

    private async UniTask MoveToPath(List<Vector3> path, bool moveForvard, CancellationToken cancellationToken = default)
    {
        if (moveForvard)
            for (int i = 0; i < path.Count; i++)
                await MoveToPosition(path[i], cancellationToken: cancellationToken);
        else
            for (int i = path.Count - 1; i >= 0; i--)
                await MoveToPosition(path[i], cancellationToken: cancellationToken);
    }

    private async UniTask MoveToPosition(Vector3 targetPosition, CancellationToken cancellationToken = default)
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
            await UniTask.NextFrame(cancellationToken);
        }
        transform.position = targetPosition;
    }

    public Vector3 GetPanelPosition()
    {
        return _panelPosition.position;
    }
}
