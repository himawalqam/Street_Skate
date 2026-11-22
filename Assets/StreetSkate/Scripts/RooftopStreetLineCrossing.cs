using UnityEngine;

namespace StreetSkate
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RooftopStreetLineCrossing : MonoBehaviour
    {
        [SerializeField] private Vector2 takeoff;
        [SerializeField] private Vector2 landing;
        [SerializeField, Min(1f)] private float usableLanding = 12f;

        public Vector2 Takeoff => takeoff;
        public Vector2 Landing => landing;
        public Vector2 Pivot => transform.position;
        internal float LastCatchX => Mathf.Min(takeoff.x + 6.8f, Pivot.x - 1.5f);
        public float LandingEndX => landing.x + usableLanding;
        internal bool Climbs => landing.y - takeoff.y >= 5f;

        internal bool InReach(Vector2 board)
        {
            return board.x >= takeoff.x - 3.1f && board.x <= LastCatchX &&
                board.y >= takeoff.y - 1.75f && board.y <= Pivot.y - 0.85f &&
                (Pivot - board).sqrMagnitude <= 22f * 22f;
        }

        internal bool CatchesLanding(Vector2 board)
        {
            return board.x >= landing.x - 0.32f && board.x <= LandingEndX &&
                Mathf.Abs(board.y - landing.y) <= 0.9f;
        }

        internal bool MissedBelow(Vector2 board)
        {
            return board.x > takeoff.x + 0.45f && board.x <= LandingEndX &&
                board.y < Mathf.Min(takeoff.y, landing.y) - 5.8f;
        }
    }
}
