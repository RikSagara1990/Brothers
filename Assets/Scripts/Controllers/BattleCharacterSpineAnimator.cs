using Spine.Unity;
using UnityEngine;

public class BattleCharacterSpineAnimator : CharacterSpineAnimation
{
    [SerializeField] private SkeletonRenderer _skeletonRenderer;

    public void SetFade(bool active)
    {
        if (_skeletonRenderer.Skeleton == null)
            return;

        Color color = _skeletonRenderer.Skeleton.GetColor();
        color.a = active? 1f : 0.8f;

        _skeletonRenderer.Skeleton.SetColor(color);
    }
}
