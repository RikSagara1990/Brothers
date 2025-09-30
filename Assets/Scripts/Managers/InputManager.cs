using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Zenject;

public class InputManager : MonoBehaviour
{
    enum ControllerType { Mouse, Touch }
    public event Action MovedCamera;

    [SerializeField] private float _ScreenMoveOffset = 100f;
    [SerializeField] private float _cameraScrollSpeed = 10f;

    [SerializeField] private Camera _camera;
    [SerializeField] private LayerMask _terrainLayer;

    private Vector2 _lastTouchPosition;
    private bool _isDragging;
    private GameState _gameState = GameState.Game;
    private bool _wasPressedLastFrame;
    private Vector2 _pressStartPosition;
    private SquadViewController _selectedSquad;
    private ManagerTerrainGrid _managerTerrainGrid;

    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid)
    {
        _managerTerrainGrid = managerTerrainGrid;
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

            Debug.Log($"Hit on node {runtimeNode.TerrainNode.WorldPosition}");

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
            HandleEdgeScrolling(inputPos);

        if (!isPressed)
        {
            _isDragging = false;
            _wasPressedLastFrame = false;
            return;
        }
        HandleDragScrolling(inputPos);
        _wasPressedLastFrame = isPressed;
    }

    private void HandleEdgeScrolling(Vector2 inputPos)
    {
        Vector3 cameraPos = _camera.transform.position;

        if (inputPos.x < _ScreenMoveOffset && inputPos.x > 0)
            cameraPos.x -= _cameraScrollSpeed * Time.deltaTime;
        else if (inputPos.x > Screen.width - _ScreenMoveOffset && inputPos.x < Screen.width)
            cameraPos.x += _cameraScrollSpeed * Time.deltaTime;

        if (inputPos.y < _ScreenMoveOffset && inputPos.y > 0)
            cameraPos.z -= _cameraScrollSpeed * Time.deltaTime;
        else if (inputPos.y > Screen.height - _ScreenMoveOffset && inputPos.y < Screen.height)
            cameraPos.z += _cameraScrollSpeed * Time.deltaTime;

        if (cameraPos != _camera.transform.position)
        {
            _camera.transform.position = cameraPos;
            MovedCamera?.Invoke();
        }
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
                MoveCamera(delta);
                _lastTouchPosition = currentInputPos;
            }
        }
        else
        {
            _isDragging = false;
        }
    }

    private void MoveCamera(Vector2 delta)
    {
        Vector3 movement = new Vector3(-delta.x, 0, -delta.y) * _cameraScrollSpeed * Time.deltaTime;
        _camera.transform.position += movement;
        MovedCamera?.Invoke();
    }

    private Bounds GetCameraVisibleBounds()
    {
        Vector3 cameraCenter = _camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, _camera.nearClipPlane));
        float height = 2f * _camera.orthographicSize;
        Vector3 cameraWorldSize = new Vector3(height * _camera.aspect, height);
        return new Bounds(cameraCenter, cameraWorldSize);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!_camera)
            return;

        Vector3 cameraCenter = _camera.transform.position;
        float height = 2f * _camera.orthographicSize;
        float width = height * _camera.aspect;
        Vector3 cameraWorldSize = new Vector3(width, height, 0);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(cameraCenter, cameraWorldSize);

        Gizmos.color = Color.red;

        Gizmos.DrawLine(new Vector3(_ScreenMoveOffset, 0, 0), new Vector3(_ScreenMoveOffset, Screen.height, 0));
        Gizmos.DrawLine(new Vector3(Screen.width - _ScreenMoveOffset, 0, 0), new Vector3(Screen.width - _ScreenMoveOffset, Screen.height, 0));

        Gizmos.DrawLine(new Vector3(0, _ScreenMoveOffset, 0), new Vector3(Screen.width, _ScreenMoveOffset, 0));
        Gizmos.DrawLine(new Vector3(0, Screen.height - _ScreenMoveOffset, 0), new Vector3(Screen.width, Screen.height - _ScreenMoveOffset, 0));

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(new Vector3(_ScreenMoveOffset, _ScreenMoveOffset, 0), 5f);
        Gizmos.DrawSphere(new Vector3(Screen.width - _ScreenMoveOffset, _ScreenMoveOffset, 0), 5f);
        Gizmos.DrawSphere(new Vector3(_ScreenMoveOffset, Screen.height - _ScreenMoveOffset, 0), 5f);
        Gizmos.DrawSphere(new Vector3(Screen.width - _ScreenMoveOffset, Screen.height - _ScreenMoveOffset, 0), 5f);
    }
#endif
}
