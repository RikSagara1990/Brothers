using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Zenject;
using System.Linq;
using System.Collections.Generic;
using System.Collections;
using GoldenBoy.FileLogger;
using System;

public class InputManager : MonoBehaviour
{
    public Action<GameState> ChangeStateEvent;
    [SerializeField] private float _zoomSpeed = 2f;
    [SerializeField] private float _pinchZoomSpeed = 0.1f;
    [SerializeField] private Camera _camera;
    [SerializeField] private LayerMask _terrainLayer;
    [SerializeField] private float _dragSpeed = 10f;
    [SerializeField] private float _clickMaxTime = 0.1f;

    private GameState _gameState = GameState.Game;
    private GameState _lastState;
    private Vector2 _pressStartPosition;
    private float _pressStartTime;
    private ManagerTerrainGrid _managerTerrainGrid;
    private CameraManager _cameraManager;
    private UIManager _uiManager;
    private ServiceRegistry _serviceRegistry;
    private LoadSceneManager _loadSceneManager;
    private float _lastTouchDistance;
    private bool _isZooming;

    [Inject]
    public void Construct(
        ManagerTerrainGrid managerTerrainGrid,
        CameraManager cameraManager,
        UIManager uiManager,
        ServiceRegistry serviceRegistry,
        LoadSceneManager loadSceneManager)
    {
        _managerTerrainGrid = managerTerrainGrid;
        _cameraManager = cameraManager;
        _uiManager = uiManager;
        _serviceRegistry = serviceRegistry;
        _loadSceneManager = loadSceneManager;
    }

    void Awake()
    {
        Cursor.visible = true;
        if (!_camera)
            _camera = Camera.main;
    }

    private void Update()
    {
        if (_gameState == GameState.Game && !_loadSceneManager.IsLoading)
        {
            HandleInput();
        }
    }

    private bool IsDragInput()
    {
        return _pressStartTime > _clickMaxTime && IsInputPressed();
    }

    private bool IsClickInput()
    {
        return _pressStartTime > 0 && _pressStartTime <= _clickMaxTime && !IsInputPressed();
    }

    private bool IsMoveComera()
    {
        return !IsInputPressed() && !IsPointerOverUI() && _cameraManager.IsPointOnScreenMoveOffset(GetInputPosition());
    }


    private void HandleInput()
    {
        if (HandleZoomInput())
            return;

        if (IsDragInput())
        {
            HandleDrag();
        }
        else if (IsClickInput())
        {
            HandingClick();
        }
        else if (IsMoveComera())
        {
            _cameraManager.HandleEdgeScrolling(GetInputPosition());
        }

        UpdateInputValue();
    }

    private void UpdateInputValue()
    {
        if (IsInputPressed())
        {
            if (_pressStartTime == 0f)
                _pressStartPosition = GetInputPosition();

            _pressStartTime += Time.deltaTime;

        }
        else
        {
            _pressStartTime = 0;
        }
    }

    private void HandleDrag()
    {
        Vector2 currentInputPos = GetInputPosition();
        Vector2 delta = _pressStartPosition - currentInputPos;
        Vector3 movement = new Vector3(delta.x, 0, delta.y) * _dragSpeed * Time.deltaTime;

        _cameraManager.HandleDragScrolling(movement);
        _pressStartPosition = currentInputPos;
    }

    private bool HandleZoomInput()
    {
        bool isZooming = false;

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _cameraManager.HandleZoom(-scroll * _zoomSpeed);
                isZooming = true;
            }
        }

        if (IsMultiTouchActive())
        {
            HandlePinchZoom();
            isZooming = true;
        }

        return isZooming;
    }

    private void HandingClick()
    {
        if (IsPointerOverUI())
            return;

        if (_managerTerrainGrid.IsInitialized)
        {
            Ray ray = _camera.ScreenPointToRay(_pressStartPosition);
            RaycastHit[] hits = new RaycastHit[1];
            int hitCount = Physics.RaycastNonAlloc(ray, hits, Mathf.Infinity, _terrainLayer);
            if (hitCount > 0)
            {
                if (_uiManager.ObjectSelectedPanel.IsOpen())
                    _uiManager.ObjectSelectedPanel.Hide();

                ManagerTerrainGrid.RuntimeNodeData runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(hits[0].point);
                if (runtimeNode == null)
                    return;

                if (runtimeNode.IsInteractable && runtimeNode.ObjectOnNode is IInteractableObject interactableObject)
                {
                    interactableObject.Interact();
                    return;
                }

                if (runtimeNode.IsWalkable || _serviceRegistry.Has<SettlementController>())
                {
                    SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
                    if (!_serviceRegistry.Get<SettlementController>().IsPointInBounds(runtimeNode.TerrainNode.WorldPosition))
                    {
                        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(settlementController.characterBridgehead.transform.position, runtimeNode.TerrainNode.WorldPosition, false);
                        if (path != null && path.Count > 0)
                            _uiManager.ActionPanel.Show(runtimeNode.TerrainNode.WorldPosition);
                    }
                }
            }
        }
    }

    private void HandlePinchZoom()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null) return;

        var activeTouches = touchscreen.touches.Where(t => t.press.isPressed).Take(2).ToList();
        if (activeTouches.Count < 2) return;

        Vector2 touch1 = activeTouches[0].position.ReadValue();
        Vector2 touch2 = activeTouches[1].position.ReadValue();

        float currentDistance = Vector2.Distance(touch1, touch2);

        if (!_isZooming)
        {
            _lastTouchDistance = currentDistance;
            _isZooming = true;
            return;
        }

        float pinchAmount = (currentDistance - _lastTouchDistance) * _pinchZoomSpeed;
        _cameraManager.HandleZoom(pinchAmount);

        _lastTouchDistance = currentDistance;
    }

    private bool IsUsingTouch => Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
    private bool IsUsingMouse => Mouse.current != null;

    private Vector2 GetInputPosition()
    {
        if (IsUsingTouch)
            return Touchscreen.current.primaryTouch.position.ReadValue();
        else if (IsUsingMouse)
            return Mouse.current.position.ReadValue();

        return Vector2.zero;
    }

    private bool IsInputPressed()
    {
        if (IsUsingTouch)
            return true;
        else if (IsUsingMouse && Mouse.current.leftButton.isPressed)
            return true;

        return false;
    }

    private bool IsMultiTouchActive()
    {
        if (Touchscreen.current == null) return false;

        int activeTouches = 0;
        foreach (var touch in Touchscreen.current.touches)
        {
            if (touch.press.isPressed)
                activeTouches++;
        }

        return activeTouches >= 2;
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = GetInputPosition();

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        return results.Count > 0;
    }

    public void SetState(GameState state)
    {
        StartCoroutine(ChangeState(state));
    }

    private IEnumerator ChangeState(GameState state)
    {
        yield return new WaitForSeconds(0.1f);
        if (state == _gameState)
            yield break;
        _lastState = _gameState;
        _gameState = state;
        ChangeStateEvent?.Invoke(state);
        FileLogger.Log($"Set state {_gameState}", gameObject);
    }

    public void SetLastState()
    {
        _gameState = _lastState;
    }
}