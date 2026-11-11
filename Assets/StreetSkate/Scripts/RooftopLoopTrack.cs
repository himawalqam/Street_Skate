using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopLoopTrack : MonoBehaviour
    {
        [SerializeField] private EdgeCollider2D risingArc;
        [SerializeField] private EdgeCollider2D returnArc;
        [SerializeField] private float radius;
        [SerializeField] private float approachLength;
        [SerializeField] private float boostLength;

        public Vector2 Center => transform.position;
        public Vector2 Entry => Center - Vector2.up * radius;
        public float Radius => radius;
        public bool UsesGravityRun => boostLength <= 0f;

        public bool IsApproaching(Vector2 position)
        {
            Vector2 entry = Entry;
            return position.x >= entry.x - approachLength && position.x < entry.x + 0.85f &&
                position.y >= entry.y - 0.55f;
        }

        public bool IsOnBoostStrip(float x)
        {
            return boostLength > 0f && x >= Entry.x - 2f - boostLength && x < Entry.x - 2f;
        }

        public void SetArcs(bool rising, bool returning)
        {
            risingArc.enabled = rising;
            returnArc.enabled = returning;
        }
    }
}
