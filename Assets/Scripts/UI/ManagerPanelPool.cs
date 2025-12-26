using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ManagerPanelPool : MonoBehaviour
{
    [SerializeField] private ObjectInvisibleButtonPanel _objectInvisibleButtonPanelPrefab;
    [SerializeField] private ObjectTimerPanel _objectTimerPanelPrefab;
    [SerializeField] private ObjectButtonLabelPanel _objectButtonLabelPanelPrefab;
    [SerializeField] private ObjectButtonPanel _objectButtonPanelPrefab;

    private List<ObjectButtonPanel> _objectButtonPanelPool;
    private List<ObjectButtonLabelPanel> _objectButtonLabelPanelPool;
    private List<ObjectTimerPanel> _objectTimerPanelPool;
    private List<ObjectInvisibleButtonPanel> _objectInvisibleButtonPanelPool;


    [SerializeField] private ObjectPanel _objectPanelPrefab;
    [SerializeField] List<ObjectPanel> _objectPanelPool = new();
    private bool _isInitialized;
    private List<IPanelObject> _panelObjects = new();
    private List<IInvisibleUpdatingPosButton> _updatePositionPanels = new();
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

    public void AddPanelObject(IInvisibleUpdatingPosButton panelObject)
    {
        if (!_updatePositionPanels.Contains(panelObject))
            _updatePositionPanels.Add(panelObject);

        AddPanelObject(panelObject as IPanelObject);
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

    public void RemovePanelObject(IInvisibleUpdatingPosButton panelObject)
    {
        if (_updatePositionPanels.Contains(panelObject))
            _updatePositionPanels.Remove(panelObject);

        RemovePanelObject(panelObject as IPanelObject);
    }

    private void SetPanelPosition(ObjectPanel panel, Vector3 worldPosition)
    {
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.position = screenPosition;
    }

    private void AddListeners()
    {
        _cameraManager.MovedCamera += UpdateAllPanels;
    }

    private void RemoveListeners()
    {
        _cameraManager.MovedCamera -= UpdateAllPanels;
    }

    private void FixedUpdate()
    {
        for (int i = 0; i < _updatePositionPanels.Count; i++)
        {
            IInvisibleUpdatingPosButton panelObject = _updatePositionPanels[i];
            if (panelObject.IsNeedToUpdatePosition())
            {
                if (_currentActivePanel.ContainsKey(panelObject))
                    SetPanelPosition(_currentActivePanel[panelObject], panelObject.GetPanelPosition());
            }

        }
    }
}
