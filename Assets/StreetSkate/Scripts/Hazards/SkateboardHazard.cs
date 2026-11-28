using UnityEngine;

namespace StreetSkate
{
    public sealed class SkateboardHazard : ProjectileHazard
    {
        [SerializeField] private Sprite board;
        [SerializeField, Min(1f)] private float distance = 18f;
        [SerializeField, Min(0.1f)] private float diameter = 0.92f;
        [SerializeField] private bool flyLeft = true;
        [SerializeField] private bool startsHigh;
        [SerializeField] private bool alternateHeights = true;

        private bool hasRoute;
        private Vector2 launch;
        private Vector2 target;

        protected override string HitLabel => "被飞袭滑板击中";
        protected override Vector2 LaunchPoint => hasRoute ? launch :
            Origin + Vector2.right * (flyLeft ? distance * 0.5f : -distance * 0.5f);
        protected override Vector2 TargetPoint => hasRoute ? target : Origin * 2f - LaunchPoint;
        protected override Vector2 HitSize => Vector2.one * (diameter * AttackScale * 0.83f);
        protected override Vector2 VisualSize => new Vector2(diameter * 0.92f, diameter * 0.34f) * AttackScale;
        protected override Sprite ProjectileSprite => board;
        protected override float ActiveTime => hasRoute ? Mathf.Max(base.ActiveTime,
            Vector2.Distance(launch, target) / ProjectileSpeed) : base.ActiveTime;

        protected override bool PrepareAttack(HazardTrigger owner, int index)
        {
            hasRoute = false;
            RooftopRun run = owner.Run;
            float forwardSpeed = Mathf.Max(0f, run.HazardHorizontalSpeed);
            Rect view = run.HazardView;
            float projectedShift = forwardSpeed * WarningTime;
            float encounter = run.HazardPosition.x + projectedShift + forwardSpeed * 0.26f;
            if (!owner.TryFindProjectileRoof(encounter, out Vector2 roof)) return false;

            bool high = startsHigh ^ (alternateHeights && (index & 1) != 0);
            float height = roof.y + (high ? 3.05f : 0.58f);
            float margin = VisualSize.x + 1f;
            launch = new Vector2(Mathf.Max(view.xMax + projectedShift, roof.x + view.width * 0.45f) + margin, height);
            target = new Vector2(Mathf.Min(view.xMin, launch.x - view.width) - margin, height);
            hasRoute = true;
            return true;
        }
    }
}
