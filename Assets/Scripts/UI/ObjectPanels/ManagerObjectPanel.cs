using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zenject;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [SerializeField] private ObjectInvisibleButtonPanel _objectInvisibleButtonPanelPrefab;
    [SerializeField] private ObjectTimerPanel _objectTimerPanelPrefab;
    [SerializeField] private ObjectButtonLabelPanel _objectButtonLabelPanelPrefab;
    [SerializeField] private ObjectButtonPanel _objectButtonPanelPrefab;

    private bool _isInitialized;
    private Stack<ObjectButtonPanel> _objectButtonPanelPool;
    private Stack<ObjectButtonLabelPanel> _objectButtonLabelPanelPool;
    private Stack<ObjectTimerPanel> _objectTimerPanelPool;
    private Stack<ObjectInvisibleButtonPanel> _objectInvisibleButtonPanelPool;

    private List<IPanelObject> _panelObjects = new();
    private List<IInvisibleUpdatingPosButton> _updatePositionPanels = new();
    private Dictionary<IPanelObject, ObjectPanel> _currentActivePanel = new();
    private Dictionary<PanelType, Stack<Component>> _pools = new();
    private Dictionary<PanelType, Component> _prefabs = new();
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(CameraManager cameraManager)
    {
        _cameraManager = cameraManager;

        _prefabs[PanelType.InvisibleButtonPanel] = _objectInvisibleButtonPanelPrefab;
        _prefabs[PanelType.TimerPanel] = _objectTimerPanelPrefab;
        _prefabs[PanelType.ButtonLabelPanel] = _objectButtonLabelPanelPrefab;
        _prefabs[PanelType.ButtonPanel] = _objectButtonPanelPrefab;


        foreach (var type in Enum.GetValues(typeof(PanelType)).Cast<PanelType>())
            _pools[type] = new Stack<Component>();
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
        foreach (ObjectButtonPanel panel in _objectButtonPanelPool)
            panel.gameObject.SetActive(false);
        foreach (ObjectButtonLabelPanel panel in _objectButtonLabelPanelPool)
            panel.gameObject.SetActive(false);
        foreach (ObjectTimerPanel panel in _objectTimerPanelPool)
            panel.gameObject.SetActive(false);
        foreach (ObjectInvisibleButtonPanel panel in _objectInvisibleButtonPanelPool)
            panel.gameObject.SetActive(false);
        _isInitialized = true;
    }

    private void AddListeners()
    {
        _cameraManager.MovedCamera += UpdateAllPanels;
    }

    private void RemoveListeners()
    {
        _cameraManager.MovedCamera -= UpdateAllPanels;
    }

    // public void AddPanelObject(IInvisibleUpdatingPosButton panelObject)
    // {
    //     if (!_updatePositionPanels.Contains(panelObject))
    //         _updatePositionPanels.Add(panelObject);

    //     AddPanelObject(panelObject as IPanelObject);
    // }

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
                RemovePanelObject(kvp.Key);
                ///todo here
                ///      ///todo here
                ///      ///todo here
                sdfsdf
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
            ObjectPanel panel = GetPooledPanel(panelObject.GetPanelType);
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

    private Component GetPanel(PanelType panelType)
    {
        return panelType switch
        {
            PanelType.InvisibleButtonPanel => GetFromStack(_objectInvisibleButtonPanelPool, _objectInvisibleButtonPanelPrefab),
            PanelType.TimerPanel => GetFromStack(_objectTimerPanelPool, _objectTimerPanelPrefab),
            PanelType.ButtonLabelPanel => GetFromStack(_objectButtonLabelPanelPool, _objectButtonLabelPanelPrefab),
            PanelType.ButtonPanel => GetFromStack(_objectButtonPanelPool, _objectButtonPanelPrefab),
            _ => throw new ArgumentException($"Unknown panel type: {panelType}")
        };
    }

    private T GetFromStack<T>(Stack<T> pool, T prefab) where T : Component
    {
        if (pool.Count > 0)
        {
            var panel = pool.Pop();
            panel.gameObject.SetActive(true);
            return panel;
        }

        return Instantiate(prefab, transform);
    }

    private void ReturnPanel(Component panel)
    {
        if (panel == null) return;

        panel.gameObject.SetActive(false);
        panel.transform.SetParent(transform);
        panel.transform.localPosition = Vector3.zero;

        switch (panel)
        {
            case ObjectInvisibleButtonPanel invisibleButton:
                _objectInvisibleButtonPanelPool.Push(invisibleButton);
                break;
            case ObjectTimerPanel timerPanel:
                _objectTimerPanelPool.Push(timerPanel);
                break;
            case ObjectButtonLabelPanel buttonLabel:
                _objectButtonLabelPanelPool.Push(buttonLabel);
                break;
            case ObjectButtonPanel buttonPanel:
                _objectButtonPanelPool.Push(buttonPanel);
                break;
            default:
                Destroy(panel.gameObject);
                break;
        }
    }

    private void RemovePanelObject(IPanelObject panelObject)
    {
        if (_panelObjects.Contains(panelObject))
        {
            _panelObjects.Remove(panelObject);

            if (_currentActivePanel.ContainsKey(panelObject))
            {
                ObjectPanel panel = _currentActivePanel[panelObject];
                ReturnPanel(panel);
                _currentActivePanel.Remove(panelObject);
            }
        }
    }

    private void RemovePanelObject(IInvisibleUpdatingPosButton panelObject)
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
