using UnityEngine;

namespace StreetSkate
{
    internal sealed class RooftopSurfaceFeedback : MonoBehaviour
    {
        private struct Fleck
        {
            internal SpriteRenderer Renderer;
            internal Vector2 Position;
            internal Vector2 Velocity;
            internal float Time;
            internal float Duration;
            internal float Spin;
        }

        private readonly Fleck[] flecks = new Fleck[24];
        private readonly System.Random random = new System.Random(3817);
        private Sprite water;
        private Sprite ice;
        private int next;
        private float cooldown;

        internal void Initialize()
        {
            water = Resources.Load<Sprite>(RooftopDistrictArt.ArtFolder + "Spray");
            ice = Resources.Load<Sprite>(RooftopDistrictArt.ArtFolder + "IceSpark");
            if (water == null || ice == null) return;

            for (int index = 0; index < flecks.Length; index++)
            {
                var sprite = new GameObject("Surface spray").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(transform, false);
                sprite.sortingOrder = 19;
                sprite.enabled = false;
                flecks[index].Renderer = sprite;
            }
        }

        internal void Tick(RooftopSurface surface, Vector2 board, float horizontalSpeed, float step)
        {
            if (water == null || ice == null) return;

            for (int index = 0; index < flecks.Length; index++)
            {
                ref Fleck fleck = ref flecks[index];
                if (fleck.Time <= 0f) continue;

                fleck.Time -= step;
                fleck.Renderer.enabled = fleck.Time > 0f;
                fleck.Position += fleck.Velocity * step;
                fleck.Velocity.y -= 5f * step;
                fleck.Renderer.transform.position = fleck.Position;
                fleck.Renderer.transform.Rotate(0f, 0f, fleck.Spin * step);
                fleck.Renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fleck.Time / (0.5f * fleck.Duration)));
            }

            cooldown -= step;
            float speed = Mathf.Abs(horizontalSpeed);
            if (surface == RooftopSurface.Dry || speed < 1.1f || cooldown > 0f) return;

            bool wet = surface == RooftopSurface.Water;
            float direction = Mathf.Sign(horizontalSpeed);
            cooldown = Mathf.Lerp(0.16f, 0.065f, speed / RooftopSkater.TopSpeed);
            for (int index = 0; index < (wet ? 2 : 3); index++)
            {
                ref Fleck fleck = ref flecks[next];
                next = (next + 1) % flecks.Length;
                Sprite art = wet ? water : ice;
                fleck.Position = board + new Vector2(-direction * (0.22f + 0.08f * index), 0.055f);
                fleck.Velocity = new Vector2(-direction * (1.1f + 1.9f * Sample()), 0.8f + 1.5f * Sample());
                fleck.Duration = wet ? 0.26f : 0.42f;
                fleck.Time = fleck.Duration;
                fleck.Spin = wet ? 12f * direction : 210f * (Sample() - 0.5f);
                fleck.Renderer.sprite = art;
                fleck.Renderer.flipX = direction > 0f;
                float width = wet
                    ? (index == 0 ? 0.66f : 0.32f) + 0.24f * Sample()
                    : 0.12f + 0.10f * Sample();
                float scale = width / art.bounds.size.x;
                fleck.Renderer.transform.localScale = new Vector3(scale, scale, 1f);
                fleck.Renderer.transform.position = fleck.Position;
                fleck.Renderer.transform.rotation = Quaternion.identity;
                fleck.Renderer.color = Color.white;
                fleck.Renderer.enabled = true;
            }
        }

        internal void Clear()
        {
            cooldown = 0f;
            for (int index = 0; index < flecks.Length; index++)
            {
                flecks[index].Time = 0f;
                if (flecks[index].Renderer != null) flecks[index].Renderer.enabled = false;
            }
        }

        private float Sample() => (float)random.NextDouble();
    }
}
