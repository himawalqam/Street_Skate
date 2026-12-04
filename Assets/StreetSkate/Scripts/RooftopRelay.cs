namespace StreetSkate
{
    [System.Flags]
    internal enum RelayMove
    {
        None = 0,
        Air = 1,
        Grind = 2,
        Precision = 4,
        Loop = 8
    }

    internal sealed class RooftopRelay
    {
        private const float MinimumAdvance = 2.5f;
        private const float LinkWindow = 5f;
        private const float BoostDuration = 3.2f;

        private RelayMove sectionMoves;
        private RelayMove lastLink;
        private float lastLinkTime;
        private float lastMoveX = float.NegativeInfinity;
        private float boostUntil = float.NegativeInfinity;

        internal static bool EnabledForStage(int index) => index >= 0 && index < RooftopCampaign.PublishedStageCount;

        internal int Charge
        {
            get
            {
                int moves = (int)sectionMoves;
                if (moves == 0) return 0;

                return (moves & (moves - 1)) != 0 ? 2 : 1;
            }
        }

        internal bool IsBoosting(float time) => time < boostUntil;

        internal bool Register(RelayMove move, float x, float time)
        {
            if (move == RelayMove.None || x < lastMoveX + MinimumAdvance) return false;

            lastMoveX = x;
            sectionMoves |= move;
            if (IsBoosting(time)) return false;

            if (lastLink != RelayMove.None && move != lastLink && time - lastLinkTime <= LinkWindow)
            {
                boostUntil = time + BoostDuration;
                lastLink = RelayMove.None;
                return true;
            }

            lastLink = move;
            lastLinkTime = time;
            return false;
        }

        internal bool SealSection(float markerX)
        {
            bool sealedSection = Charge == 2;
            sectionMoves = RelayMove.None;
            if (lastMoveX < markerX - MinimumAdvance) lastMoveX = markerX - MinimumAdvance;
            return sealedSection;
        }

        internal void Reset(float startX = float.NegativeInfinity)
        {
            sectionMoves = RelayMove.None;
            lastLink = RelayMove.None;
            lastMoveX = startX - MinimumAdvance;
            boostUntil = float.NegativeInfinity;
        }
    }
}
