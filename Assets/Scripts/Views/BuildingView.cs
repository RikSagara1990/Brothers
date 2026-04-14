using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class BuildingView : MonoBehaviour, IOccupiedNodeObject, IInteractableObject
{
    #region CustomClass
    [System.Serializable]
    public class PrefabForLv
    {
        public GameObject ParentGO;
        public int Level;
        public List<Vector2Int> LocalOccupiedGridPositions;
        public SpriteRenderer MainSpriteRendere;
        public Transform ExitPosition;
    }
    #endregion CustomClass

    [SerializeField]
    private List<PrefabForLv> _viewsForLevel = new List<PrefabForLv>();
    [SerializeField]
    private ParticleSystem _dustEffect, _buildEffect;
    private PrefabForLv _currentPrefab;
    private ManagerTerrainGrid _managerTerrainGrid;
    private UIManager _uiManager;
    private BuildingController _buildingController;
    public Vector3 GetExitPosition => _currentPrefab != null ? _currentPrefab.ExitPosition.position : _viewsForLevel[0].ExitPosition.position;
    public Vector3 GetSelectEffectPosition => _buildEffect.transform.position;


    [Inject]
    public void Construct(ManagerTerrainGrid managerTerrainGrid, UIManager uiManager)
    {
        _managerTerrainGrid = managerTerrainGrid;
        _uiManager = uiManager;
    }

    public void SetView(int Level, bool PlayAnimation)
    {
        FileLogger.Log($"BuildingView {gameObject.name} set level {Level} with PlayAnimation {PlayAnimation}", gameObject);
        StopDust();
        _currentPrefab = null;
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            if (_viewsForLevel[i].Level > Level || _currentPrefab != null)
            {
                if (_viewsForLevel[i].ParentGO.activeSelf)
                    _viewsForLevel[i].ParentGO.SetActive(false);
            }
            else
            {
                _currentPrefab = _viewsForLevel[i];
                _viewsForLevel[i].ParentGO.SetActive(true);
            }
        }

        if (!PlayAnimation)
            return;

        _buildEffect.Play();
    }

    public PrefabForLv GetPrefabForLv(int level)
    {
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            if (_viewsForLevel[i].Level > level)
                continue;
            else
                return _viewsForLevel[i];
        }

        return null;
    }

    public Vector3 GetViewPosition()
    {
        return GetCurrentPrefab().ParentGO.transform.position;
    }

    private PrefabForLv GetCurrentPrefab()
    {
        if (_currentPrefab != null)
            return _currentPrefab;

        foreach (PrefabForLv prefabForLv in _viewsForLevel)
        {
            if (prefabForLv.ParentGO.activeInHierarchy)
                _currentPrefab = prefabForLv;
        }
        return _currentPrefab;
    }

    public void HideView()
    {
        SetView(-1, false);
    }

    public void ShowDust()
    {
        if (_dustEffect.isPlaying)
            return;

        var shapeModule = _dustEffect.shape;
        shapeModule.spriteRenderer = _currentPrefab != null ? _currentPrefab.MainSpriteRendere : _viewsForLevel[0].MainSpriteRendere;
        _dustEffect.gameObject.SetActive(true);
        _dustEffect.Play();
    }

    public void StopDust()
    {
        if (_dustEffect == null)
            return;

        _dustEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        _dustEffect.Clear();
        _dustEffect.gameObject.SetActive(false);
    }

    public void SetMaterial(Material material)
    {
        _currentPrefab.MainSpriteRendere.material = material;
    }

    public void SetBuildingController(BuildingController buildingController)
    {
        _buildingController = buildingController;
    }

    #region IOccupiedNodeObject
    public List<Vector2Int> GetLocalOccupiedGridPositios()
    {
        return GetCurrentPrefab().LocalOccupiedGridPositions;
    }

    public void SetLocalOccupiedGridPositios(List<Vector2Int> positions)
    {
        GetCurrentPrefab().LocalOccupiedGridPositions = positions;
    }

    public void SetActiveOccupiedNode(bool active)
    {
        _managerTerrainGrid.SetActiveOccupiedNodeObject(this, active);
    }

    public bool IsNodeBlocking()
    {
        return true;
    }

    public bool IsInteractable()
    {
        return true;
    }

    public Vector3 GetParentPosition()
    {
        return GetCurrentPrefab().ParentGO.transform.position;
    }
    #endregion IOccupiedNodeObject
    #region IInteractableObject
    public void Interact()
    {
        if (_buildingController && _buildingController.GetCurrentLevel > 0)
            _uiManager.ObjectSelectedPanel.Show(_buildingController);
    }
    #endregion IInteractableObject
}
