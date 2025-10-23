using GoldenBoy.FileLogger;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Zenject;

public class InputManager : MonoBehaviour
{
    enum ControllerType { Mouse, Touch }

    [SerializeField] private float _zoomSpeed = 2f;
    [SerializeField] private float _pinchZoomSpeed = 0.1f;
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
    private Vector2 _lastTouchPosition1;
    private Vector2 _lastTouchPosition2;
    private float _lastTouchDistance;
    private bool _isZooming;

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
        {
            UpdateScreenPosition();
            HandleZoomInput();
        }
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

        bool isPointerOverUI = IsPointerOverUI();

        if (!isPressed && !isPointerOverUI)
            _cameraManager.HandleEdgeScrolling(inputPos);

        if (!isPressed)
        {
            _isDragging = false;
            _wasPressedLastFrame = false;
            return;
        }

        HandleDragScrolling(inputPos, isPointerOverUI);
        _wasPressedLastFrame = isPressed;
    }

    private void HandleDragScrolling(Vector2 currentInputPos, bool isPointerOverUI)
    {
        if (isPointerOverUI)
        {
            _isDragging = false;
            return;
        }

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

    private void HandleZoomInput()
    {
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _cameraManager.HandleZoom(-scroll * _zoomSpeed);
            }
        }

        if (Touchscreen.current != null && Touchscreen.current.touches.Count >= 2)
        {
            HandlePinchZoom();
        }
        else
        {
            _isZooming = false;
            _lastTouchDistance = 0f;
        }
    }

    private void HandlePinchZoom()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null) return;

        var touches = touchscreen.touches;
        if (touches.Count < 2) return;

        Vector2 touch1 = touches[0].position.ReadValue();
        Vector2 touch2 = touches[1].position.ReadValue();

        float currentDistance = Vector2.Distance(touch1, touch2);

        if (!_isZooming)
        {
            _lastTouchDistance = currentDistance;
            _lastTouchPosition1 = touch1;
            _lastTouchPosition2 = touch2;
            _isZooming = true;
            return;
        }

        float pinchAmount = (currentDistance - _lastTouchDistance) * _pinchZoomSpeed;
        _cameraManager.HandleZoom(pinchAmount);

        _lastTouchDistance = currentDistance;
        _lastTouchPosition1 = touch1;
        _lastTouchPosition2 = touch2;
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
