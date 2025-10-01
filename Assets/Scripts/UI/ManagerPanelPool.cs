using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ManagerPanelPool : MonoBehaviour
{
    [SerializeField] private TimerWindow _timerWindowPrefab;
    [SerializeField] List<TimerWindow> ResourcePanelPool = new();
    [SerializeField] private Vector3 _offsetPos;
    private bool _isInitialized;
    private List<IPanelObject> _panelObjects = new();
    private Dictionary<IPanelObject, TimerWindow> _currentActivePanel = new();
    private InputManager _inputManager;

    [Inject]
    public void Construct(InputManager inputManager)
    {
        _inputManager = inputManager;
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
        foreach (TimerWindow timerWindow in ResourcePanelPool)
        {
            timerWindow.gameObject.SetActive(false);
        }
        _isInitialized = true;
    }

    public void AddPanelObject(IPanelObject panelObject)
    {
        if (!_panelObjects.Contains(panelObject))
        {
            _panelObjects.Add(panelObject);
            UpdatePanel(panelObject);
        }
    }

    private void UpdatePanel(IPanelObject panelObject)
    {
        if (!panelObject.IsNeedShowPanel() || !IsPanelInCameraView(panelObject))
            RemovePanelObject(panelObject);
        else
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
                ResourcePanelPool.Add(kvp.Value);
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
            TimerWindow panel = GetPooledPanel();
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

    private TimerWindow GetPooledPanel()
    {
        if (ResourcePanelPool.Count > 0)
        {
            TimerWindow panel = ResourcePanelPool[0];
            ResourcePanelPool.RemoveAt(0);
            return panel;
        }

        TimerWindow newPanel = Instantiate(_timerWindowPrefab, transform);
        return newPanel;
    }

    public void RemovePanelObject(IPanelObject panelObject)
    {
        if (_panelObjects.Contains(panelObject))
        {
            _panelObjects.Remove(panelObject);

            if (_currentActivePanel.ContainsKey(panelObject))
            {
                TimerWindow panel = _currentActivePanel[panelObject];
                panel.gameObject.SetActive(false);
                ResourcePanelPool.Add(panel);
                _currentActivePanel.Remove(panelObject);
            }
        }
    }

    private void SetPanelPosition(TimerWindow panel, Vector3 worldPosition)
    {
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.position = screenPosition + _offsetPos;
    }

    private void AddListeners()
    {
        _inputManager.MovedCamera += UpdateAllPanels;
    }

    private void RemoveListeners()
    {
        _inputManager.MovedCamera -= UpdateAllPanels;
    }
}
