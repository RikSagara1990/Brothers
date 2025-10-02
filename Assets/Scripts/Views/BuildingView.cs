using System.Collections.Generic;
using UnityEngine;

public class BuildingView : MonoBehaviour
{
    #region CustomClass
    [System.Serializable]
    public class PrefabForLv
    {
        public SpriteRenderer SpriteRenderer;
        public int Level;
        public bool MainPrefab;
        public bool MeshForDust;
    }
    #endregion

    [SerializeField]
    private List<PrefabForLv> _viewsForLevel = new List<PrefabForLv>();
    [SerializeField]
    private ParticleSystem _dustEffect, _buildEffect;

    private SpriteRenderer _currentSpriteForDust;

    public void SetView(int Level, bool PlayAnimation)
    {
        StopDust();
        bool showAnotherViews = true;
        _currentSpriteForDust = null;
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            if (_viewsForLevel[i].Level > Level)
            {
                if (_viewsForLevel[i].SpriteRenderer.gameObject.activeSelf)
                    _viewsForLevel[i].SpriteRenderer.gameObject.SetActive(false);
            }
            else
            {
                if (!_currentSpriteForDust && _viewsForLevel[i].MeshForDust)
                    _currentSpriteForDust = _viewsForLevel[i].SpriteRenderer;

                if (_viewsForLevel[i].SpriteRenderer.gameObject.activeSelf != showAnotherViews)

                    _viewsForLevel[i].SpriteRenderer.gameObject.SetActive(showAnotherViews);


                if (showAnotherViews == true)
                    showAnotherViews = !_viewsForLevel[i].MainPrefab;
            }
        }

        if (!PlayAnimation)
            return;

        _buildEffect.transform.position = _currentSpriteForDust.transform.position;
        _buildEffect.Play();
    }

    public Sprite GetMainSpriteForLv(int level)
    {
        for (int i = _viewsForLevel.Count - 1; i > -1; i--)
        {
            if (_viewsForLevel[i].Level > level || !_viewsForLevel[i].MainPrefab)
                continue;
            else
                return _viewsForLevel[i].SpriteRenderer.sprite;
        }

        return null;
    }

    public void HideView()
    {
        SetView(-1, false);
    }

    public void ShowDust()
    {
        var shapeModule = _dustEffect.shape;
        // /shapeModule.meshRenderer = _currentSpriteForDust;
        _dustEffect.Play();
    }

    public void StopDust()
    {
        Debug.Log("StopDust");
        _dustEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        _dustEffect.Clear();
    }
}
