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

        // 可见实体是扁平矩形；伤害盒取可见实体的 80%，不再使用近似正方形。
        private const float HitScale = 0.8f;
        // 高位需下蹲通过、低位需跳跃通过。旧的 3.05 高于站立受击范围，永远打不到人。
        private const float HighFlightHeight = 1.78f;
        private const float LowFlightHeight = 0.58f;
        // 旋转时只把部分包络计入判定，避免竖直瞬间又变回"高判定盒"。
        private const float RotationEnvelopeWeight = 0.35f;

        private bool hasRoute;
        private Vector2 launch;
        private Vector2 target;

        protected override string HitLabel => "被飞袭滑板击中";
        protected override Vector2 LaunchPoint => hasRoute ? launch :
            Origin + Vector2.right * (flyLeft ? distance * 0.5f : -distance * 0.5f);
        protected override Vector2 TargetPoint => hasRoute ? target : Origin * 2f - LaunchPoint;
        protected override Vector2 HitSize => VisualSize * HitScale;
        protected override Vector2 VisualSize => new Vector2(diameter * 0.92f, diameter * 0.34f) * AttackScale;

        protected override Vector2 HitSizeAt(float elapsed)
        {
            float angle = RotationSpeed * elapsed * Mathf.Deg2Rad;
            float cos = Mathf.Abs(Mathf.Cos(angle));
            float sin = Mathf.Abs(Mathf.Sin(angle));
            Vector2 visual = VisualSize;
            // 旋转后的可见实体 AABB，再乘同一 80% 伤害系数。
            Vector2 rotated = new Vector2(visual.x * cos + visual.y * sin,
                visual.x * sin + visual.y * cos) * HitScale;
            Vector2 flat = base.HitSizeAt(elapsed);
            return Vector2.Lerp(flat, rotated, RotationEnvelopeWeight);
        }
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
            float height = roof.y + (high ? HighFlightHeight : LowFlightHeight);
            float margin = VisualSize.x + 1f;
            launch = new Vector2(Mathf.Max(view.xMax + projectedShift, roof.x + view.width * 0.45f) + margin, height);
            target = new Vector2(Mathf.Min(view.xMin, launch.x - view.width) - margin, height);
            hasRoute = true;
            return true;
        }
    }
}
