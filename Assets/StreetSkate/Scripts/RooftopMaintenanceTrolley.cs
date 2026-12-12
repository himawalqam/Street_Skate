using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class RooftopMaintenanceTrolley : RooftopMechanism
    {
        [SerializeField] private SpriteRenderer vehicle;
        [SerializeField, Min(0.1f)] private float travel = 4f;
        [SerializeField, Min(2f)] private float period = 5f;
        [SerializeField, Range(0f, 1f)] private float startPhase = 0.4f;

        private Rigidbody2D body;
        private BoxCollider2D blocker;
        private Vector2 dock;
        private float phase;
        private bool started;
        internal Vector2 Dock => dock;
        internal float PatrolDistance => travel;
        protected override SpriteRenderer EffectAnchor => vehicle;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            blocker = GetComponent<BoxCollider2D>();
            if (blocker != null)
            {
                Vector2 size = blocker.size;
                blocker.size = size * 0.9f;
                blocker.offset -= Vector2.up * (size.y * 0.05f);
            }
            dock = body.position;
            ResetCycle();
        }

        public override void ResetCycle()
        {
            phase = startPhase;
            started = false;
            body.position = PositionAtPhase();
            vehicle.flipX = phase < 0.5f;
        }

        protected override void Step(float step)
        {
            if (!started)
            {
                if (Rider.TrackPosition.x < dock.x - travel - 15f) return;

                started = true;
            }

            phase = Mathf.Repeat(phase + step / period, 1f);
            body.MovePosition(PositionAtPhase());
            vehicle.flipX = phase < 0.5f;
        }

        private Vector2 PositionAtPhase()
        {
            return dock + Vector2.right * (travel * Mathf.Cos(phase * Mathf.PI * 2f));
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            Bounds art = vehicle.bounds;
            float direction = vehicle.flipX ? -1f : 1f;
            Vector2 lamp = new Vector2(art.center.x + art.extents.x * direction * 0.35f, art.max.y - 0.06f);
            float pulse = started ? Mathf.Repeat(EffectTime * 2.3f, 1f) : 0.24f;
            layer.Ring(lamp, Vector2.one * (0.13f + pulse * 0.32f), 0.037f, Opacity(Amber, 0.70f * (1f - pulse)), 8);
            if (blocker != null)
            {
                Bounds hitbox = blocker.bounds;
                Vector2 bottom = new Vector2(hitbox.center.x, hitbox.min.y + 0.06f);
                Vector2 edge = Vector2.right * hitbox.extents.x;
                layer.Stroke(bottom - edge, bottom + edge, 0.09f, Opacity(Steel, 0.84f));
                Color warning = Opacity(Amber, 0.59f);
                layer.Stroke(bottom - edge, bottom - edge + Vector2.up * 0.18f, 0.05f, warning);
                layer.Stroke(bottom + edge, bottom + edge + Vector2.up * 0.18f, 0.05f, warning);
            }

            float speed = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f));
            if (!started || speed < 0.08f) return;

            for (int i = 0; i < 6; i++)
            {
                float age = Mathf.Repeat(EffectTime * (3f + 0.17f * i) + i * 0.39f, 1f);
                Vector2 spark = new Vector2(art.center.x - direction * (art.extents.x * 0.65f + age * 0.63f),
                    art.min.y + 0.07f + age * (0.08f + i % 3 * 0.075f));
                layer.Stroke(spark, spark - Vector2.right * direction * (0.15f + 0.23f * age), 0.055f, 0.008f,
                    Opacity(i % 2 == 0 ? Amber : Coral, (1f - age) * speed), Opacity(Amber, 0f));
            }
        }
    }
}
