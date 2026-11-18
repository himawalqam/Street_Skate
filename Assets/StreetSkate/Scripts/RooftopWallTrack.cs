using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopWallTrack : MonoBehaviour
    {
        [SerializeField] private EdgeCollider2D surface;
        [SerializeField] private Vector2 launchLip;
        [SerializeField, Min(0f)] private float boostSpeed;

        public EdgeCollider2D Surface => surface;
        public Vector2 LaunchLip => transform.TransformPoint(launchLip);
        internal float BoostSpeed => boostSpeed;

        public bool Contains(float x)
        {
            return surface != null && x >= transform.position.x && x <= LaunchLip.x + 0.35f;
        }
    }
}
