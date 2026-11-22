using System;

namespace StreetSkate
{
    internal readonly struct RooftopStampTiming
    {
        internal const int PanelCount = 4;
        private const float OpenInterval = 0.075f;
        private const float CloseInterval = 0.18f;
        private const float FoldDuration = 0.14f;
        private readonly float hold;

        internal RooftopStampTiming(float hold)
        {
            this.hold = hold;
        }

        internal int Opened(float age) => Math.Min(PanelCount, Math.Max(0, (int)(age / OpenInterval)));

        internal int Start(float age) => age < hold ? 0 : Math.Min(PanelCount, 1 + (int)((age - hold) / CloseInterval));

        // A negative value represents the panel folding away after its collision is removed.
        internal float Unfold(int index, float age)
        {
            float closeAt = hold + index * CloseInterval;
            if (age >= closeAt) return -Clamp01((age - closeAt) / FoldDuration);
            return Clamp01((age - index * OpenInterval) / OpenInterval);
        }

        private static float Clamp01(float value) => Math.Min(1f, Math.Max(0f, value));
    }
}
