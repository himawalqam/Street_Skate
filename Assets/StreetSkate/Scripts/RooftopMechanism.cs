using UnityEngine;

namespace StreetSkate
{
    [DefaultExecutionOrder(-40)]
    public abstract class RooftopMechanism : MonoBehaviour
    {
        [SerializeField] private RooftopSkater rider;

        protected RooftopSkater Rider => rider;
        private bool paused = true;

        public void SetPaused(bool value)
        {
            paused = value;
        }

        public abstract void ResetCycle();

        private void FixedUpdate()
        {
            if (!paused && rider != null && rider.IsRiding)
            {
                Step(Time.fixedDeltaTime);
            }
        }

        protected abstract void Step(float step);
    }
}
