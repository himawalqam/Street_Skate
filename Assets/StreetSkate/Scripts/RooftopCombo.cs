using UnityEngine;

namespace StreetSkate
{
    internal sealed class RooftopCombo
    {
        private const float Window = 3.2f;
        private const float MinimumTrickAdvance = 2.5f;
        private const int MaximumChain = 5;
        private float lastMoveTime = float.NegativeInfinity;
        private float lastTrickX = float.NegativeInfinity;
        private int chain;

        internal int Count(float time) => time - lastMoveTime <= Window ? chain : 0;

        internal int Register(int points, float x, float time, bool rail)
        {
            if (!rail)
            {
                if (x < lastTrickX + MinimumTrickAdvance) return 0;

                lastTrickX = x;
            }

            chain = Mathf.Min(MaximumChain, Count(time) + 1);
            lastMoveTime = time;
            return points * (chain - 1) / 4;
        }

        internal void Sustain(float time)
        {
            if (Count(time) > 0) lastMoveTime = time;
        }

        internal void Reset()
        {
            chain = 0;
            lastMoveTime = float.NegativeInfinity;
            lastTrickX = float.NegativeInfinity;
        }
    }
}
