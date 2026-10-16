using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class CameraManager : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private float _cameraScrollSpeed = 10f;
    [SerializeField] private float _screenMoveOffset = 100f;
    [SerializeField] private float _screenEdgeMoveSpeed = 100f;
    [SerializeField] private float _minOrthographicSize = 2f;
    [SerializeField] private float _maxOrthographicSize = 20f;

    public event Action MovedCamera;
    public event Action ZoomChanged;
    private float _standartOrthographicSize;
    private InputManager _inputManager;

    public Camera Camera => _camera;

    [Inject]
    public void Construct(InputManager inputManager)
    {
        _inputManager = inputManager;
    }

    void Awake()
    {
        if (!_camera)
            _camera = Camera.main;
        _standartOrthographicSize = _camera.orthographicSize;
    }

    public void HandleEdgeScrolling(Vector2 inputPos)
    {
        Vector3 cameraPos = _camera.transform.position;

        if (inputPos.x < _screenMoveOffset && inputPos.x > 0)
            cameraPos.x -= _screenEdgeMoveSpeed * Time.deltaTime;
        else if (inputPos.x > Screen.width - _screenMoveOffset && inputPos.x < Screen.width)
            cameraPos.x += _screenEdgeMoveSpeed * Time.deltaTime;

        if (inputPos.y < _screenMoveOffset && inputPos.y > 0)
            cameraPos.z -= _screenEdgeMoveSpeed * Time.deltaTime;
        else if (inputPos.y > Screen.height - _screenMoveOffset && inputPos.y < Screen.height)
            cameraPos.z += _screenEdgeMoveSpeed * Time.deltaTime;

        if (cameraPos != _camera.transform.position)
        {
            _camera.transform.position = cameraPos;
            MovedCamera?.Invoke();
        }
    }

    public bool IsPointOnScreenMoveOffset(Vector2 point)
    {
        if (point.x < 0 || point.x > Screen.width ||
            point.y < 0 || point.y > Screen.height)
            return false;

        if (point.x < _screenMoveOffset)
            return true;
        else if (point.x > Screen.width - _screenMoveOffset)
            return true;
        else if (point.y < _screenMoveOffset)
            return true;
        else if (point.y > Screen.height - _screenMoveOffset)
            return true;

        return false;
    }

    public void HandleDragScrolling(Vector3 movement)
    {
        _camera.transform.position += movement;
        MovedCamera?.Invoke();
    }

    public void HandleZoom(float zoomDelta)
    {
        if (_camera.orthographic)
        {
            float newSize = _camera.orthographicSize + zoomDelta * Time.deltaTime;
            _camera.orthographicSize = Mathf.Clamp(newSize, _minOrthographicSize, _maxOrthographicSize);
            MovedCamera?.Invoke();
            ZoomChanged?.Invoke();
        }
    }

    public float GetCurrentZoonFactor()
    {
        return _standartOrthographicSize / _camera.orthographicSize;
    }

    public Bounds GetCameraVisibleBounds()
    {
        Vector3 cameraCenter = _camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, _camera.nearClipPlane));
        float height = 2f * _camera.orthographicSize;
        Vector3 cameraWorldSize = new Vector3(height * _camera.aspect, height);
        return new Bounds(cameraCenter, cameraWorldSize);
    }

    public void ShowPosition(Vector3 worldPosition, float time = 0f)
    {
        if (_camera == null)
            return;

        if (time != 0)
        {
            StartCoroutine(MovingCoroutine(worldPosition, time));
            return;
        }
        Vector3 cameraPos = _camera.transform.position;

        cameraPos.x = worldPosition.x;
        cameraPos.z = worldPosition.z;

        _camera.transform.position = cameraPos;
        MovedCamera?.Invoke();
    }

    public bool IsShowPosition(Vector3 worldPosition)
    {
        Vector3 cameraPos = _camera.transform.position;
        return cameraPos.x == worldPosition.x && cameraPos.z == worldPosition.z;
    }

    private IEnumerator MovingCoroutine(Vector3 worldPosition, float time)
    {

        _inputManager.SetState(GameState.CutScene);
        Vector3 startPosition = _camera.transform.position;
        Vector3 targetCameraPosition = new Vector3(worldPosition.x, startPosition.y, worldPosition.z);
        float elapsedTime = 0f;

        while (elapsedTime < time)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / time);

            _camera.transform.position = Vector3.Lerp(startPosition, targetCameraPosition, t);

            yield return null;
        }

        _camera.transform.position = targetCameraPosition;
        MovedCamera?.Invoke();
        _inputManager.SetLastState();
    }

    private void UpdateCameraActive(Scene scene, LoadSceneMode mode)
    {
        Camera newCamera = Camera.main;
        if (newCamera != null)
        {
            _camera.enabled = false;
            newCamera.enabled = true;
        }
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
        Gizmos.DrawLine(new Vector3(_screenMoveOffset, 0, 0), new Vector3(_screenMoveOffset, Screen.height, 0));
        Gizmos.DrawLine(new Vector3(Screen.width - _screenMoveOffset, 0, 0), new Vector3(Screen.width - _screenMoveOffset, Screen.height, 0));
        Gizmos.DrawLine(new Vector3(0, _screenMoveOffset, 0), new Vector3(Screen.width, _screenMoveOffset, 0));
        Gizmos.DrawLine(new Vector3(0, Screen.height - _screenMoveOffset, 0), new Vector3(Screen.width, Screen.height - _screenMoveOffset, 0));

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(new Vector3(_screenMoveOffset, _screenMoveOffset, 0), 5f);
        Gizmos.DrawSphere(new Vector3(Screen.width - _screenMoveOffset, _screenMoveOffset, 0), 5f);
        Gizmos.DrawSphere(new Vector3(_screenMoveOffset, Screen.height - _screenMoveOffset, 0), 5f);
        Gizmos.DrawSphere(new Vector3(Screen.width - _screenMoveOffset, Screen.height - _screenMoveOffset, 0), 5f);
    }
#endif
}
