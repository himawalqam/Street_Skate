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
        Kickflip,
        Heelflip,
        PopShoveIt,
        VarialKickflip,
        TreFlip
    }

    [Serializable]
    internal struct AirTrickDefinition
    {
        [SerializeField] private AirTrick kind;
        [SerializeField, Min(0.1f), Tooltip("动作持续时间，也是动作所需的最短滞空时间（秒）。")]
        private float duration;
        [SerializeField, Min(0f)] private float minimumHorizontalSpeed;
        [SerializeField, Min(0f), Tooltip("离地时所需的最小向上速度。")]
        private float minimumTakeoffSpeed;
        [SerializeField, Min(0f), Tooltip("触发动作时允许的最大下落速度。")]
        private float maximumFallSpeed;
        [SerializeField, Min(0f), Tooltip("随机池中的相对权重，设为 0 可禁用这个动作。")]
        private float weight;

        internal AirTrick Kind => kind;
        internal float Duration => duration;
        internal float Weight => weight;
        internal bool BoardOnly => kind >= AirTrick.Kickflip && kind <= AirTrick.TreFlip;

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
                verticalSpeed >= -maximumFallSpeed && (!BoardOnly || hasBoardRig);
        }

        internal float GetWeight(float speed, float timeAvailable, float difficultyBias)
        {
            if (kind != AirTrick.Ollie360) return weight;

            float speedBonus = Mathf.Clamp01((speed - minimumHorizontalSpeed) / 5f);
            float timeBonus = Mathf.Clamp01((timeAvailable - duration) / 0.25f);
            return weight * (1f + difficultyBias * speedBonus * timeBonus);
        }
    }

    internal static class AirTrickSelector
    {
        internal static AirTrickDefinition? Select(AirTrickDefinition[] definitions, float speed, float verticalSpeed,
            float takeoffSpeed, float timeAvailable, bool hasBoardRig, float difficultyBias, float randomSample)
        {
            float total = 0f;
            foreach (AirTrickDefinition definition in definitions)
            {
                total += EligibleWeight(definition, speed, verticalSpeed, takeoffSpeed,
                    timeAvailable, hasBoardRig, difficultyBias);
            }
            if (total <= 0f) return null;

            float draw = Mathf.Clamp01(randomSample) * total;
            AirTrickDefinition? last = null;
            foreach (AirTrickDefinition definition in definitions)
            {
                float weight = EligibleWeight(definition, speed, verticalSpeed, takeoffSpeed,
                    timeAvailable, hasBoardRig, difficultyBias);
                if (weight <= 0f) continue;

                last = definition;
                if (draw < weight) return definition;

                draw -= weight;
            }
            return last;
        }

        internal static float TimeToTakeoffHeight(float heightAboveTakeoff, float verticalSpeed, float gravity)
        {
            if (gravity <= 0f || heightAboveTakeoff < -0.04f) return 0f;

            float discriminant = verticalSpeed * verticalSpeed + 2f * gravity * Mathf.Max(0f, heightAboveTakeoff);
            return (verticalSpeed + Mathf.Sqrt(discriminant)) / gravity;
        }

        private static float EligibleWeight(AirTrickDefinition definition, float speed, float verticalSpeed,
            float takeoffSpeed, float timeAvailable, bool hasBoardRig, float difficultyBias)
        {
            if ((definition.Kind != AirTrick.Ollie360 && !definition.BoardOnly) || definition.Weight <= 0f ||
                !definition.Fits(speed, verticalSpeed, takeoffSpeed, timeAvailable, hasBoardRig)) return 0f;

            return definition.GetWeight(speed, timeAvailable, difficultyBias);
        }
    }
}
