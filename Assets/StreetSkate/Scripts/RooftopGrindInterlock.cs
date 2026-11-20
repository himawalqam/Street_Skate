using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopGrindInterlock : RooftopMechanism
    {
        [SerializeField] private Collider2D[] contacts;
        [SerializeField] private SpriteRenderer[] contactLights;
        [SerializeField] private Collider2D shutter;
        [SerializeField] private SpriteRenderer shutterArt;
        [SerializeField, Min(0.05f)] private float contactSeconds = 0.24f;

        private int next;
        private float grindTime;
        private float opening;

        public int ContactCount => next;
        public bool IsOpen => next == contacts.Length;

        public override void ResetCycle()
        {
            next = 0;
            grindTime = 0f;
            opening = 0f;
            shutter.enabled = true;
            SetShutterHeight();
            for (int i = 0; i < contactLights.Length; i++)
            {
                contactLights[i].color = WaitingColor;
            }
        }

        private static readonly Color WaitingColor = new Color(1f, 0.62f, 0.40f);

        protected override void Step(float step)
        {
            if (IsOpen)
            {
                opening = Mathf.MoveTowards(opening, 1f, step * 4.5f);
                SetShutterHeight();
                return;
            }

            float x = Rider.TrackPosition.x - transform.position.x;
            if (x >= 0f && x <= 2.5f) Rider.TripHazard();

            grindTime = Rider.GrindingRail == contacts[next] ? grindTime + step : 0f;
            contactLights[next].color = Color.Lerp(WaitingColor, Color.white, grindTime / contactSeconds);
            if (grindTime < contactSeconds) return;

            contactLights[next].color = new Color(0.50f, 1f, 0.73f);
            grindTime = 0f;
            next++;
            if (IsOpen) shutter.enabled = false;
        }

        private void SetShutterHeight()
        {
            Vector3 position = shutterArt.transform.localPosition;
            position.y = 2.65f + 5.65f * Mathf.SmoothStep(0f, 1f, opening);
            shutterArt.transform.localPosition = position;
        }
    }
}
