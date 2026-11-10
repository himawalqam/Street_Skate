using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopWallTrack : MonoBehaviour
    {
        [SerializeField] private EdgeCollider2D surface;
        [SerializeField] private Vector2 launchLip;

        public EdgeCollider2D Surface => surface;
        public Vector2 LaunchLip => transform.TransformPoint(launchLip);

        public bool Contains(float x)
        {
            return surface != null && x >= transform.position.x && x <= LaunchLip.x + 0.35f;
        }
    }
}
