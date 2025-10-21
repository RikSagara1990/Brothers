using System;
using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Zenject;

public class InputManager : MonoBehaviour
{
    enum ControllerType { Mouse, Touch }
    [SerializeField] private float _ScreenMoveOffset = 100f;
    [SerializeField] private float _cameraScrollSpeed = 10f;

    [SerializeField] private Camera _camera;
    [SerializeField] private LayerMask _terrainLayer;

    private Vector2 _lastTouchPosition;
    private bool _isDragging;
    private GameState _gameState = GameState.Game;
    private GameState _lastState;
    private bool _wasPressedLastFrame;
    private Vector2 _pressStartPosition;
    private SquadController _selectedSquad;
    private ManagerTerrainGrid _managerTerrainGrid;
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid, CameraManager cameraManager)
    {
        _managerTerrainGrid = managerTerrainGrid;
        _cameraManager = cameraManager;
    }

    void Awake()
    {
        Cursor.visible = true;

        if (!_camera)
            _camera = Camera.main;
    }

    private void Update()
    {
        if (_gameState == GameState.Game)
            UpdateScreenPosition();
    }

    private Vector2 GetInputPosition()
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return Touchscreen.current.primaryTouch.position.ReadValue();
        else if (Mouse.current != null)
            return Mouse.current.position.ReadValue();

        return Vector2.zero;
    }

    private bool IsInputPressed()
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return true;
        else if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            return true;

        return false;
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

    private void HandingClick(Vector2 clickPos)
    {
        if (IsPointerOverUI())
            return;

        Ray ray = _camera.ScreenPointToRay(clickPos);
        RaycastHit[] hits = new RaycastHit[1];
        int hitCount = Physics.RaycastNonAlloc(ray, hits, Mathf.Infinity, _terrainLayer);
        if (hitCount > 0)
        {
            ManagerTerrainGrid.RuntimeNodeData runtimeNode = _managerTerrainGrid.GetRuntimeNodeDataByVector3(hits[0].point);
            if (runtimeNode == null)
                return;

            FileLogger.Log($"Hit on node {runtimeNode.TerrainNode.WorldPosition}");

            if (runtimeNode.IsInteractable && runtimeNode.ObjectOnNode is IInteractableObject interactableObject)
                interactableObject.Interact();
        }
    }

    private void UpdateScreenPosition()
    {
        Vector2 inputPos = GetInputPosition();
        bool isPressed = IsInputPressed();

        if (_wasPressedLastFrame && !isPressed)
        {
            if (Vector2.Distance(_pressStartPosition, inputPos) < 10f) //if isDragging
                HandingClick(inputPos);
        }

        if (!_wasPressedLastFrame && isPressed)
            _pressStartPosition = inputPos;

        if (!isPressed)
            _cameraManager.HandleEdgeScrolling(inputPos);

        if (!isPressed)
        {
            _isDragging = false;
            _wasPressedLastFrame = false;
            return;
        }

        HandleDragScrolling(inputPos);
        _wasPressedLastFrame = isPressed;
    }

    private void HandleDragScrolling(Vector2 currentInputPos)
    {
        if (IsInputPressed())
        {
            if (!_isDragging)
            {
                _lastTouchPosition = currentInputPos;
                _isDragging = true;
            }
            else
            {
                Vector2 delta = currentInputPos - _lastTouchPosition;
                _cameraManager.HandleDragScrolling(delta);
                _lastTouchPosition = currentInputPos;
            }
        }
        else
        {
            _isDragging = false;
        }
    }

    public void SetState(GameState state)
    {
        if (_gameState == state)
            return;

        _lastState = _gameState;
        _gameState = state;
        FileLogger.Log($"Set state {_gameState}");
    }

    public void SetLastState()
    {
        _gameState = _lastState;
        FileLogger.Log($"Set state {_gameState}");
    }
}
