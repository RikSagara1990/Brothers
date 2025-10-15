using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;

public class BuildingView : MonoBehaviour, IOccupiedNodeObject
{
    #region CustomClass
    [System.Serializable]
    public class PrefabForLv
    {
        public GameObject ParentGO;
        public int Level;
        public List<Vector2Int> LocalOccupiedGridPositions;
        public Sprite SpriteForButton;
        public Transform ExitPosition;
    }
    #endregion

    [SerializeField]
    private List<PrefabForLv> _viewsForLevel = new List<PrefabForLv>();
    [SerializeField]
    private ParticleSystem _dustEffect, _buildEffect;
    private PrefabForLv _currentPrefab;
    public Vector3 GetExitPosition => _currentPrefab.ExitPosition.position;

    public void SetView(int Level, bool PlayAnimation)
    {
        FileLogger.Log($"BuildingView {gameObject.name} set level {Level} with PlayAnimation {PlayAnimation}");
        StopDust();
        _currentPrefab = null;
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            _viewsForLevel[i].ParentGO.SetActive(false);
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

        _buildEffect.transform.position = _currentPrefab.ParentGO.transform.position;
        _buildEffect.Play();
    }

    public Sprite GetMainSpriteForLv(int level)
    {
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            if (_viewsForLevel[i].Level > level)
                continue;
            else
                return _viewsForLevel[i].SpriteForButton;
        }

        return null;
    }

#if UNITY_EDITOR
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
#endif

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
        var shapeModule = _dustEffect.shape;
        //shapeModule.meshRenderer = _currentSpriteForDust;
        _dustEffect.Play();
    }

    public void StopDust()
    {
        if (_dustEffect == null)
            return;
        Debug.Log("StopDust");
        _dustEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        _dustEffect.Clear();
    }

    public List<Vector2Int> GetLocalOccupiedGridPositios()
    {
        return GetCurrentPrefab().LocalOccupiedGridPositions;
    }

    public void SetLocalOccupiedGridPositios(List<Vector2Int> positions)
    {
        GetCurrentPrefab().LocalOccupiedGridPositions = positions;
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
}
