using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopCrouchDuct : RooftopMechanism
    {
        [SerializeField, Min(1f)] private float length = 8f;
        [SerializeField] private SpriteRenderer indicator;

        public override void ResetCycle()
        {
            indicator.color = Color.white;
        }

        protected override void Step(float step)
        {
            Vector2 position = Rider.TrackPosition;
            Vector2 entrance = transform.position;
            float distance = position.x - entrance.x;
            if (distance < 0f || distance > length)
            {
                indicator.color = Color.white;
                return;
            }

            bool crouched = Rider.IsOnDeck && Rider.IsCharging;
            indicator.color = crouched ? new Color(0.73f, 1f, 0.87f) : new Color(1f, 0.54f, 0.36f);
            if (crouched) Rider.StabilizeDuctCharge();
            else Rider.TripHazard();
        }
    }
}
