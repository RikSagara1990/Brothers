using System.Text.RegularExpressions;
using Spine.Unity;
using UnityEngine;

public class BattleCharacterSpineAnimator : CharacterSpineAnimation
{
    [SerializeField] private SkeletonRenderer _skeletonRenderer;
    [SerializeField] private SkeletonRendererCustomMaterials _customMaterials;
    private Material _originalMaterial, _outlineMaterial;

    protected override void SetView()
    {
        base.SetView();

        _originalMaterial = _skeletonAnimation.skeletonDataAsset.atlasAssets[0].PrimaryMaterial;
        string viewName = _originalMaterial.name.Replace("_Material", "");
        _outlineMaterial = Resources.Load<Material>($"{PathToResources}/{viewName}/{viewName}_Material_Outline");
    }

    public void SetOutline(bool active)
    {
        if (_originalMaterial == null || _outlineMaterial == null)
            return;

        if (active)
            _skeletonRenderer.CustomMaterialOverride[_originalMaterial] = _outlineMaterial;
        else
            _skeletonRenderer.CustomMaterialOverride.Remove(_originalMaterial);
    }
}
