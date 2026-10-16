using System.Text.RegularExpressions;
using Spine.Unity;
using UnityEngine;

public class BattleCharacterSpineAnimator : CharacterSpineAnimation
{
    [SerializeField] private SkeletonRenderer _skeletonRenderer;
    private Material _originalMaterial, _outlineMaterial, _selectMaterial, _currentMaterial;

    protected override void SetView()
    {
        base.SetView();

        _originalMaterial = _skeletonAnimation.skeletonDataAsset.atlasAssets[0].PrimaryMaterial;
        string viewName = _originalMaterial.name.Replace("_Material", "");
        _outlineMaterial = Resources.Load<Material>($"{PathToResources}/{viewName}/{viewName}_Material_Outline");
        _selectMaterial = Resources.Load<Material>($"{PathToResources}/{viewName}/{viewName}_Material_OutlineSelect");
        _currentMaterial = Resources.Load<Material>($"{PathToResources}/{viewName}/{viewName}_Material_OutlineCurrent");
    }

    public void SetSide(Side side)
    {
        _skeletonAnimation.Skeleton.ScaleX  = side == Side.Left ? 1f : -1f;
    }

    public void SetOutline(OutlineType type)
    {
        if (_originalMaterial == null || _outlineMaterial == null)
            return;

        switch (type)
        {
            case OutlineType.Simple:
                _skeletonRenderer.CustomMaterialOverride[_originalMaterial] = _outlineMaterial;
                break;
            case OutlineType.Select:
                _skeletonRenderer.CustomMaterialOverride[_originalMaterial] = _selectMaterial;
                break;
            case OutlineType.Current:
                _skeletonRenderer.CustomMaterialOverride[_originalMaterial] = _currentMaterial;
                break;

            default:
                _skeletonRenderer.CustomMaterialOverride.Remove(_originalMaterial);
                break;
        }
    }
}
