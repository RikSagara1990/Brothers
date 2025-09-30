using System.Collections.Generic;
using UnityEngine;

public class BuildingView : MonoBehaviour
{
    #region customClass
    [System.Serializable]
    public class PrefabForLv
    {
        public MeshRenderer meshRenderer;
        public int Level;
        public bool onlySetCurrentPrefab;
        public bool meshForDust;
    }
    #endregion

    [SerializeField]
    private List<PrefabForLv> _viewsForLevel = new List<PrefabForLv>();
    [SerializeField]
    private ParticleSystem _dustEffect, _buildEffect;

    private MeshRenderer _currentMeshForDust;

    public void SetView(int Level, bool PlayAnimation)
    {
        StopDust();
        bool showAnotherViews = true;
        _currentMeshForDust = null;
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            if (_viewsForLevel[i].Level > Level)
            {
                if (_viewsForLevel[i].meshRenderer.gameObject.activeSelf)
                    _viewsForLevel[i].meshRenderer.gameObject.SetActive(false);
            }
            else
            {
                if (!_currentMeshForDust && _viewsForLevel[i].meshForDust)
                    _currentMeshForDust = _viewsForLevel[i].meshRenderer;

                if (_viewsForLevel[i].meshRenderer.gameObject.activeSelf != showAnotherViews)

                    _viewsForLevel[i].meshRenderer.gameObject.SetActive(showAnotherViews);


                if (showAnotherViews == true)
                    showAnotherViews = !_viewsForLevel[i].onlySetCurrentPrefab;
            }
        }

        if (!PlayAnimation)
            return;

        _buildEffect.transform.position = _currentMeshForDust.transform.position;
        _buildEffect.Play();
    }

    public void HideView()
    {
        SetView(-1, false);
    }

    public void ShowDust()
    {
        var shapeModule = _dustEffect.shape;
        shapeModule.meshRenderer = _currentMeshForDust;
        _dustEffect.Play();
    }

    public void StopDust()
    {
        Debug.Log("StopDust");
        _dustEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        _dustEffect.Clear();
    }
}
