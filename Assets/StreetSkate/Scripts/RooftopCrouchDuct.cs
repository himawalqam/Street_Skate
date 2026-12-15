using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed class RooftopCrouchDuct : RooftopMechanism
    {
        [SerializeField, Min(1f)] private float length = 8f;
        [SerializeField] private SpriteRenderer indicator;
        [SerializeField, Min(0f), Tooltip("通道视觉下沿之外允许的额外余量，用于校准受击范围与画面")]
        private float clearanceTolerance = 0.06f;
        private bool occupied;
        private bool clear;
        protected override SpriteRenderer EffectAnchor => indicator;
        internal float Length => length;

#if UNITY_EDITOR
        public float DebugSafeHeight => indicator != null
            ? indicator.bounds.min.y - transform.position.y + clearanceTolerance : 0f;
        public float DebugLength => length;
#endif

        public override void ResetCycle()
        {
            occupied = clear = false;
            indicator.color = Color.white;
        }

        protected override void Step(float step)
        {
            Vector2 position = Rider.TrackPosition;
            float distance = position.x - transform.position.x;
            if (distance < 0f || distance > length)
            {
                occupied = clear = false;
                indicator.color = Color.white;
                return;
            }

            // 统一低姿态（主动下蹲 / 蓄力 / 压低 / 释放缓冲）只是前提；
            // 真正能否通过由 Hurtbox 与通道开口的几何关系决定，避免"布尔值即免伤"。
            float ceiling = indicator.bounds.min.y + clearanceTolerance;
            bool crouched = Rider.IsOnDeck && Rider.IsLowPose && position.y < ceiling &&
                Rider.Hurtbox.yMax <= ceiling;
            occupied = true;
            clear = crouched;
            indicator.color = crouched ? new Color(0.73f, 1f, 0.87f) : new Color(1f, 0.54f, 0.36f);
            if (crouched) Rider.StabilizeJumpCharge();
            else Rider.TripHazard();
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            Vector2 left = new Vector2(transform.position.x, indicator.bounds.min.y + 0.03f);
            Vector2 right = left + Vector2.right * length;
            Color status = occupied ? (clear ? Mint : Coral) : Amber;
            layer.Stroke(left, right, 0.145f, Steel);
            for (int i = 0; i < 14; i++)
            {
                float fraction = (i + 0.08f) / 14f;
                float scan = Mathf.Repeat(fraction - EffectTime * (clear ? 0.95f : 0.34f), 1f);
                float alpha = scan < 0.23f ? 0.94f - scan * 2.2f : 0.36f;
                Vector2 start = Vector2.Lerp(left, right, fraction);
                Vector2 end = start + new Vector2(0.065f, 0.052f);
                layer.Stroke(start - Vector2.up * 0.052f, end, Mathf.Min(0.14f, length / 28f), Opacity(status, alpha));
            }

            layer.Chevron(left + new Vector2(0.35f, -0.34f), Vector2.down, 0.25f, 0.057f, status);
            layer.Chevron(right + new Vector2(-0.35f, -0.34f), Vector2.down, 0.25f, 0.057f, status);
        }
    }
}
