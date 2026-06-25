using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ManagerPanelPool : MonoBehaviour
{
    [SerializeField] private ObjectPanel _objectPanelPrefab;
    [SerializeField] List<ObjectPanel> _objectPanelPool = new();
    [SerializeField] private SquadWorldPanel _squadWorldPanelPrefab;
    [SerializeField] List<SquadWorldPanel> _squadPanelPool = new();
    private bool _isInitialized;
    private List<IPanelObject> _panelObjects = new();
    private List<IInvisibleUpdatingPosButton> _updatePositionPanels = new();
    private Dictionary<IPanelObject, WorldPanel> _currentActivePanel = new();
    private CameraManager _cameraManager;
    private LoadSceneManager _loadSceneManager;
    private DiContainer _container;

    [Inject]
    public void Construct(DiContainer container, CameraManager cameraManager, LoadSceneManager loadSceneManager)
    {
        _cameraManager = cameraManager;
        _loadSceneManager = loadSceneManager;
        _container = container;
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

    private void DisableAllPanels()
    {
        while (_updatePositionPanels.Count > 0)
        {
            IInvisibleUpdatingPosButton panelObject = _updatePositionPanels[0];
            RemovePanelObject(panelObject);
        }
        while (_panelObjects.Count > 0)
        {
            IPanelObject panelObject = _panelObjects[0];
            RemovePanelObject(panelObject);
        }

        foreach (ObjectPanel objectPanel in _objectPanelPool)
        {
            objectPanel.gameObject.SetActive(false);
        }
    }

    private void Initialize()
    {
        DisableAllPanels();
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

        HashSet<IPanelObject> objectsToRemove = new HashSet<IPanelObject>(_currentActivePanel.Keys);
        foreach (IPanelObject panelObject in objectsToShow)
        {
            if (objectsToRemove.Contains(panelObject))
                objectsToRemove.Remove(panelObject);
        }
        foreach (IPanelObject panelObject in objectsToRemove)
        {
            _currentActivePanel[panelObject].OnDisable();
            SetPanelInPool(_currentActivePanel[panelObject]);
            _currentActivePanel.Remove(panelObject);
        }

        foreach (IPanelObject panelObject in objectsToShow)
        {
            SetActivePanel(panelObject);
        }
    }

    private void SetPanelInPool(WorldPanel worldPanel)
    {

        if (worldPanel.GetTypePanel() == WorldPanelType.Universal)
            _objectPanelPool.Add((ObjectPanel)worldPanel);
        else if (worldPanel.GetTypePanel() == WorldPanelType.Squad)
            _squadPanelPool.Add((SquadWorldPanel)worldPanel);
    }

    private void SetActivePanel(IPanelObject panelObject)
    {
        if (!_currentActivePanel.ContainsKey(panelObject))
        {
            WorldPanel panel = GetPooledPanel(panelObject.Type);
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
        Vector3 viewportPos = _cameraManager.Camera.WorldToViewportPoint(panelObject.GetPanelPosition());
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

    private WorldPanel GetPooledPanel(WorldPanelType worldPanelType)
    {
        if (worldPanelType == WorldPanelType.Universal)
            return TakeFromPool(_objectPanelPool, _objectPanelPrefab);
        else if (worldPanelType == WorldPanelType.Squad)
            return TakeFromPool(_squadPanelPool, _squadWorldPanelPrefab);

        return null;
    }

    public T TakeFromPool<T>(List<T> pool, T prefab) where T : Component
    {
        if (pool.Count > 0)
        {
            T panel = pool[0];
            pool.RemoveAt(0);
            return panel;
        }

        T newObject = _container.InstantiatePrefabForComponent<T>(prefab, transform);
        if (typeof(T) == typeof(SquadWorldPanel))
            newObject.transform.SetAsFirstSibling();
        return newObject;
    }

    public void RemovePanelObject(IPanelObject panelObject)
    {
        if (_panelObjects.Contains(panelObject))
        {
            _panelObjects.Remove(panelObject);

            if (_currentActivePanel.ContainsKey(panelObject))
            {
                _currentActivePanel[panelObject].gameObject.SetActive(false);
                SetPanelInPool(_currentActivePanel[panelObject]);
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

    private void SetPanelPosition(WorldPanel panel, Vector3 worldPosition)
    {
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

        RectTransform rectTransform = panel.GetRectTransform();
        rectTransform.position = screenPosition;
    }

    private void AddListeners()
    {
        _cameraManager.MovedCamera += UpdateAllPanels;
        _loadSceneManager.StartedUnloadScene += (sceneName) => DisableAllPanels();
    }

    private void RemoveListeners()
    {
        _cameraManager.MovedCamera -= UpdateAllPanels;
        _loadSceneManager.StartedUnloadScene -= (sceneName) => DisableAllPanels();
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
                else if (IsPanelInCameraView(panelObject))
                    SetActivePanel(panelObject);
            }
        }
    }
}
