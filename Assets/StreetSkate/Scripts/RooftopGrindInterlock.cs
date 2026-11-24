using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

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
        internal Vector2 TutorialFirstRail => new Vector2(contacts[0].bounds.min.x, contacts[0].bounds.center.y);
        protected override SpriteRenderer EffectAnchor => shutterArt;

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

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            for (int i = 0; i < contactLights.Length; i++)
            {
                if (contactLights[i] == null) continue;

                Bounds sensor = contactLights[i].bounds;
                Vector2 terminal = new Vector2(sensor.center.x, sensor.max.y + 0.05f);
                bool powered = i < next;
                float charge = powered ? 1f : i == next ? Mathf.Clamp01(grindTime / contactSeconds) : 0f;
                Color tint = powered ? Mint : Amber;
                float width = sensor.size.x * 0.76f;
                for (int segment = 0; segment < 5; segment++)
                {
                    Vector2 tick = terminal + Vector2.right * width * (segment / 5f - 0.5f);
                    float alpha = (segment + 1) / 5f <= charge ? 0.96f : 0.33f;
                    layer.Stroke(tick, tick + Vector2.right * width * 0.13f, 0.055f, Opacity(tint, alpha));
                }

                if (charge <= 0f) continue;

                float pulse = Mathf.Repeat(EffectTime * (powered ? 1.4f : 4.2f) + i * 0.22f, 1f);
                layer.Ring(terminal, new Vector2(0.21f + 0.57f * pulse, 0.10f + 0.27f * pulse),
                    0.042f, Opacity(tint, (1f - pulse) * charge * 0.9f), 8);
                if (powered) continue;

                for (int spark = -2; spark <= 2; spark++)
                {
                    float age = Mathf.Repeat(pulse + spark * 0.21f, 1f);
                    Vector2 ray = new Vector2(spark * 0.32f, 0.24f + age * 0.58f);
                    layer.Stroke(terminal + ray * 0.52f, terminal + ray, 0.05f, 0.01f,
                        Opacity(Pale, charge * (1f - age)), Opacity(Amber, 0f));
                }
            }

            if (!IsOpen || opening >= 1f) return;

            Vector2 door = shutterArt.bounds.center;
            Vector2 spread = Vector2.right * (0.42f + opening * 0.88f);
            layer.Stroke(door - spread, door + spread, 0.066f, Opacity(Mint, 1f - opening));
            layer.Chevron(door + Vector2.up * 0.49f, Vector2.up, 0.30f, 0.06f, Opacity(Pale, 1f - opening));
        }
    }
}
