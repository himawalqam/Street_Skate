using UnityEngine;

namespace StreetSkate
{
    public sealed class SkateboardHazard : ProjectileHazard
    {
        [SerializeField] private Sprite board;
        [SerializeField, Min(1f)] private float distance = 18f;
        [SerializeField, Min(0.1f)] private float diameter = 0.92f;
        [SerializeField] private bool flyLeft = true;

        protected override string HitLabel => "被飞袭滑板击中";
        protected override Vector2 LaunchPoint => Origin + Vector2.right * (flyLeft ? distance * 0.5f : -distance * 0.5f);
        protected override Vector2 TargetPoint => Origin * 2f - LaunchPoint;
        protected override Vector2 HitSize => Vector2.one * diameter;
        protected override Vector2 VisualSize => new Vector2(diameter * 0.92f, diameter * 0.34f);
        protected override Sprite ProjectileSprite => board;
    }
}
