using System;
using UnityEngine;

namespace StreetSkate
{
    internal enum AirTrick
    {
        None,
        // 保留现有 Inspector 数据中其余动作的枚举值。
        Ollie360 = 3,
        Frontflip,
        Backflip,
        Kickflip
    }

    [Serializable]
    internal struct AirTrickDefinition
    {
        [SerializeField] private AirTrick kind;
        [SerializeField, Min(0.1f), Tooltip("动作入选所需的最短预计滞空时间（秒）。实际播放速度由 Animator 决定。")]
        private float duration;
        [SerializeField, Min(0f)] private float minimumHorizontalSpeed;
        [SerializeField, Min(0f), Tooltip("离地时所需的最小向上速度。")]
        private float minimumTakeoffSpeed;
        [SerializeField, Min(0f), Tooltip("触发动作时允许的最大下落速度。")]
        private float maximumFallSpeed;
        [SerializeField, Min(0f), Tooltip("设为 0 可禁用这个手动动作。")]
        private float weight;

        internal AirTrick Kind => kind;
        internal float Weight => weight;
        internal float Duration => duration;

        internal AirTrickDefinition(AirTrick kind, float duration, float minimumHorizontalSpeed,
            float minimumTakeoffSpeed, float maximumFallSpeed, float weight)
        {
            this.kind = kind;
            this.duration = duration;
            this.minimumHorizontalSpeed = minimumHorizontalSpeed;
            this.minimumTakeoffSpeed = minimumTakeoffSpeed;
            this.maximumFallSpeed = maximumFallSpeed;
            this.weight = weight;
        }

        internal bool Fits(float speed, float verticalSpeed, float takeoffSpeed, float timeAvailable, bool hasBoardRig)
        {
            return kind != AirTrick.None && duration > 0f && timeAvailable >= duration &&
                speed >= minimumHorizontalSpeed && takeoffSpeed >= minimumTakeoffSpeed &&
                verticalSpeed >= -maximumFallSpeed && (kind != AirTrick.Kickflip || hasBoardRig);
        }
    }

    internal static class AirTrickSelector
    {
        internal static float TimeToTakeoffHeight(float heightAboveTakeoff, float verticalSpeed, float gravity)
        {
            if (gravity <= 0f || heightAboveTakeoff < -0.04f) return 0f;

            float discriminant = verticalSpeed * verticalSpeed + 2f * gravity * Mathf.Max(0f, heightAboveTakeoff);
            return (verticalSpeed + Mathf.Sqrt(discriminant)) / gravity;
        }
    }
}
