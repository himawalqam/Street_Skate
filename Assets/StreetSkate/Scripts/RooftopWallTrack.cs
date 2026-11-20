using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopWallTrack : MonoBehaviour
    {
        [SerializeField] private EdgeCollider2D surface;
        [SerializeField] private Vector2 launchLip;
        [SerializeField, Min(0f)] private float boostSpeed;
        [SerializeField] private Vector2 takeoffVelocity;
        [SerializeField, Min(0f)] private float landingSpeed;
        [SerializeField] private RooftopStuntBeacon stuntBeacon;

        public EdgeCollider2D Surface => surface;
        public Vector2 LaunchLip => transform.TransformPoint(launchLip);
        internal float BoostSpeed => boostSpeed;
        internal Vector2 TakeoffVelocity => takeoffVelocity;
        internal float LandingSpeed => landingSpeed;
        internal bool LaunchReady => stuntBeacon == null || stuntBeacon.IsArmed;

        public bool Contains(float x)
        {
            return surface != null && x >= transform.position.x && x <= LaunchLip.x + 0.35f;
        }
    }
}
