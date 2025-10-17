using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ManagerPanelPool : MonoBehaviour
{
    [SerializeField] private ObjectPanel _objectPanelPrefab;
    [SerializeField] List<ObjectPanel> _objectPanelPool = new();
    [SerializeField] private Vector3 _offsetPos;
    private bool _isInitialized;
    private List<IPanelObject> _panelObjects = new();
    private Dictionary<IPanelObject, ObjectPanel> _currentActivePanel = new();
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(CameraManager cameraManager)
    {
        _cameraManager = cameraManager;
    }

    private void OnEnable()
    {
        if (!_isInitialized)
            Initialize();

        AddListeners();
    }

    private void OnDisable()
    {
        RemoveListeners();
    }

    private void Initialize()
    {
        foreach (ObjectPanel timerWindow in _objectPanelPool)
        {
            timerWindow.gameObject.SetActive(false);
        }
        _isInitialized = true;
    }

    public void AddPanelObject(IPanelObject panelObject)
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (!_panelObjects.Contains(panelObject))
        {
            _panelObjects.Add(panelObject);
            UpdatePanel(panelObject);
        }
    }

    private void UpdatePanel(IPanelObject panelObject)
    {
        if (panelObject.IsNeedShowPanel() && IsPanelInCameraView(panelObject))
           SetActivePanel(panelObject);
    }

    private void UpdateAllPanels()
    {
        List<IPanelObject> objectsToShow = GetObjectsToShow();

        List<IPanelObject> objectsToRemove = new List<IPanelObject>();
        foreach (var kvp in _currentActivePanel)
        {
            if (!objectsToShow.Contains(kvp.Key))
            {
                kvp.Value.gameObject.SetActive(false);
                _objectPanelPool.Add(kvp.Value);
                objectsToRemove.Add(kvp.Key);
            }
        }

        foreach (IPanelObject objectToRemove in objectsToRemove)
        {
            _currentActivePanel.Remove(objectToRemove);
        }

        foreach (IPanelObject panelObject in objectsToShow)
        {
            SetActivePanel(panelObject);
        }
    }

    private void SetActivePanel(IPanelObject panelObject)
    {
        if (!_currentActivePanel.ContainsKey(panelObject))
        {
            ObjectPanel panel = GetPooledPanel();
            if (panel != null)
            {
                _currentActivePanel[panelObject] = panel;
                panel.gameObject.SetActive(true);

                SetPanelPosition(panel, panelObject.GetPanelPosition());
                panel.Initialize(panelObject);
            }
        }
        else
        {
            SetPanelPosition(_currentActivePanel[panelObject], panelObject.GetPanelPosition());
        }
    }

    private bool IsPanelInCameraView(IPanelObject panelObject)
    {
        Vector3 viewportPos = Camera.main.WorldToViewportPoint(panelObject.GetPanelPosition());
        return viewportPos.x >= 0 && viewportPos.x <= 1 &&
                             viewportPos.y >= 0 && viewportPos.y <= 1 &&
                             viewportPos.z > 0;
    }

    private List<IPanelObject> GetObjectsToShow()
    {
        List<IPanelObject> objectsToShow = new List<IPanelObject>();
        foreach (IPanelObject panelObject in _panelObjects)
        {
            if (panelObject.IsNeedShowPanel())
            {
                if (IsPanelInCameraView(panelObject))
                    objectsToShow.Add(panelObject);
            }
        }
        return objectsToShow;
    }

    private ObjectPanel GetPooledPanel()
    {
        if (_objectPanelPool.Count > 0)
        {
            ObjectPanel panel = _objectPanelPool[0];
            _objectPanelPool.RemoveAt(0);
            return panel;
        }

        ObjectPanel newPanel = Instantiate(_objectPanelPrefab, transform);
        return newPanel;
    }

    public void RemovePanelObject(IPanelObject panelObject)
    {
        if (_panelObjects.Contains(panelObject))
        {
            _panelObjects.Remove(panelObject);

            if (_currentActivePanel.ContainsKey(panelObject))
            {
                ObjectPanel panel = _currentActivePanel[panelObject];
                panel.gameObject.SetActive(false);
                _objectPanelPool.Add(panel);
                _currentActivePanel.Remove(panelObject);
            }
        }
    }

    private void SetPanelPosition(ObjectPanel panel, Vector3 worldPosition)
    {
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.position = screenPosition + _offsetPos;
    }

    private void AddListeners()
    {
        _cameraManager.MovedCamera += UpdateAllPanels;
    }

    private void RemoveListeners()
    {
        _cameraManager.MovedCamera -= UpdateAllPanels;
    }
}
