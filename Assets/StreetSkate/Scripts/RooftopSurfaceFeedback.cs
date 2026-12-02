using System.Collections;
using Unity.Profiling;
using UnityEngine;

namespace StreetSkate
{
    internal sealed class RooftopSurfaceFeedback : MonoBehaviour
    {
        private static readonly ProfilerMarker WarmPool = new ProfilerMarker("StreetSkate.Stage.WarmSurfaceFeedback");

        private struct Fleck
        {
            internal SpriteRenderer Renderer;
            internal Vector2 Position;
            internal Vector2 Velocity;
            internal float Time;
            internal float Duration;
            internal float Spin;
            internal float Gravity;
            internal Color Tint;
        }

        private readonly Fleck[] flecks = new Fleck[32];
        private readonly System.Random random = new System.Random(3817);
        private Sprite water;
        private Sprite ice;
        private Sprite wind;
        private Texture2D windTexture;
        private Sprite shard;
        private int next;
        private float cooldown;
        private float windCooldown;
        private float sparkCooldown;
        private float manualCooldown;

        internal void Initialize()
        {
            water = Resources.Load<Sprite>(RooftopDistrictArt.ArtFolder + "Spray");
            ice = Resources.Load<Sprite>(RooftopDistrictArt.ArtFolder + "IceSpark");
            shard = Resources.Load<Sprite>("Urban Comic/Motion Shard");
            const int width = 24;
            windTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            windTexture.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                windTexture.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Sin(Mathf.PI * t) * t));
            }
            windTexture.Apply(false, true);
            wind = Sprite.Create(windTexture, new Rect(0f, 0f, width, 1f), new Vector2(0.5f, 0.5f));

            StartCoroutine(WarmRenderers());
        }

        private IEnumerator WarmRenderers()
        {
            for (int start = 0; start < flecks.Length; start += 4)
            {
                yield return null;

                using (WarmPool.Auto())
                {
                    int end = Mathf.Min(start + 4, flecks.Length);
                    for (int index = start; index < end; index++)
                    {
                        if (flecks[index].Renderer == null) flecks[index].Renderer = CreateRenderer();
                    }
                }
            }
        }

        private SpriteRenderer CreateRenderer()
        {
            var sprite = new GameObject("Skate feedback").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(transform, false);
            sprite.sortingOrder = 19;
            sprite.enabled = false;
            return sprite;
        }

        internal void Tick(RooftopSurface surface, Vector2 board, float horizontalSpeed, bool grinding,
            float windStartSpeed, float windOpacity, float sparkOpacity, float step, bool balancing, bool relayBoost)
        {
            for (int index = 0; index < flecks.Length; index++)
            {
                ref Fleck fleck = ref flecks[index];
                if (fleck.Time <= 0f) continue;

                fleck.Time -= step;
                if (fleck.Time <= 0f)
                {
                    fleck.Renderer.enabled = false;
                    continue;
                }

                fleck.Position += fleck.Velocity * step;
                fleck.Velocity.y -= fleck.Gravity * step;
                fleck.Renderer.transform.position = fleck.Position;
                fleck.Renderer.transform.Rotate(0f, 0f, fleck.Spin * step);
                Color tint = fleck.Tint;
                tint.a *= Mathf.Clamp01(fleck.Time / (0.5f * fleck.Duration));
                fleck.Renderer.color = tint;
            }

            float speed = Mathf.Abs(horizontalSpeed);
            float direction = Mathf.Sign(horizontalSpeed);
            cooldown -= step;
            windCooldown -= step;
            sparkCooldown -= step;
            manualCooldown -= step;
            if (balancing && ice != null && manualCooldown <= 0f)
            {
                manualCooldown = 0.052f;
                Vector2 contact = board + new Vector2(-0.36f * direction, 0.03f);
                Emit(ice, contact, new Vector2(-3.8f * direction, 0.35f), new Vector2(0.26f, 0.09f),
                    new Color32(134, 252, 219, 205), 0.18f);
            }
            if (grinding && ice != null && speed > 1.1f && sparkCooldown <= 0f && sparkOpacity > 0f)
                EmitRailSparks(board, speed, direction, sparkOpacity);
            if (speed > windStartSpeed && windCooldown <= 0f && windOpacity > 0f)
                EmitWind(board, speed, direction, windStartSpeed, windOpacity, relayBoost);
            if (surface == RooftopSurface.Dry || speed < 1.1f || cooldown > 0f) return;

            bool wet = surface == RooftopSurface.Water;
            Sprite art = wet ? water : ice;
            if (art == null) return;

            cooldown = Mathf.Lerp(0.16f, 0.065f, speed / RooftopSkater.TopSpeed);
            for (int index = 0; index < (wet ? 2 : 3); index++)
            {
                float width = wet
                    ? (index == 0 ? 0.66f : 0.32f) + 0.24f * Sample()
                    : 0.12f + 0.10f * Sample();
                Vector2 position = board + new Vector2(-direction * (0.22f + 0.08f * index), 0.055f);
                Vector2 velocity = new Vector2(-direction * (1.1f + 1.9f * Sample()), 0.8f + 1.5f * Sample());
                Vector2 size = new Vector2(width, width * art.bounds.size.y / art.bounds.size.x);
                ref Fleck fleck = ref Emit(art, position, velocity, size, Color.white, wet ? 0.26f : 0.42f);
                fleck.Gravity = 5f;
                fleck.Spin = wet ? 12f * direction : 210f * (Sample() - 0.5f);
                fleck.Renderer.flipX = direction > 0f;
            }
        }

        internal void PlayGantryClear(Vector2 board, float speed)
        {
            PlayBurst(board, speed, new Color32(250, 217, 117, 235));
        }

        internal void PlayRelayBurst(Vector2 board, float speed)
        {
            PlayBurst(board, speed, new Color32(214, 255, 249, 235));
        }

        internal void PlayStampBurst(Vector2 board, float speed)
        {
            PlayBurst(board, speed, new Color32(255, 94, 166, 245));
        }

        private void PlayBurst(Vector2 board, float speed, Color accent)
        {
            if (ice == null) return;

            for (int index = 0; index < 12; index++)
            {
                float angle = (index + 0.5f) * (Mathf.PI / 12f);
                Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 velocity = ray * (2.8f + 3.5f * Sample()) + Vector2.right * Mathf.Clamp(speed * 0.16f, 0f, 2.2f);
                Color tint = index % 2 == 0 ? accent : new Color32(134, 252, 219, 230);
                float length = 0.28f + 0.28f * Sample();
                ref Fleck fleck = ref Emit(ice, board + ray * 0.18f, velocity, new Vector2(length, 0.11f),
                    tint, 0.3f + 0.18f * Sample());
                fleck.Gravity = 12f;
                fleck.Spin = 65f * (1f - 2f * Sample());
                fleck.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            }
        }

        private void EmitRailSparks(Vector2 board, float speed, float direction, float opacity)
        {
            sparkCooldown = Mathf.Lerp(0.13f, 0.055f, speed / RooftopSkater.TopSpeed);
            int count = speed >= 6f ? 3 : 2;
            for (int index = 0; index < count; index++)
            {
                Vector2 position = board + new Vector2(-direction * (0.14f + 0.16f * Sample()), 0.025f);
                Vector2 velocity = new Vector2(-direction * (1.7f + 2.7f * Sample()), 0.4f + 1.4f * Sample());
                Vector2 size = new Vector2(0.22f + 0.21f * Sample(), 0.075f);
                Color tint = index == 0 ? new Color(1f, 0.88f, 0.29f, opacity) : new Color(1f, 0.54f, 0.19f, opacity);
                ref Fleck fleck = ref Emit(shard != null ? shard : ice, position, velocity, size, tint, 0.16f + Sample() * 0.12f);
                fleck.Gravity = 8f;
                fleck.Spin = direction * 150f;
                fleck.Renderer.transform.rotation = Quaternion.Euler(0f, 0f, -direction * 23f);
            }
        }

        private void EmitWind(Vector2 board, float speed, float direction, float threshold, float opacity, bool relayBoost)
        {
            float intensity = Mathf.InverseLerp(threshold, threshold + 2.5f, speed);
            windCooldown = relayBoost ? 0.047f : Mathf.Lerp(0.2f, 0.07f, intensity);
            Vector2 position = board + new Vector2(-direction * (0.55f + 1.65f * Sample()), 0.18f + 1.25f * Sample());
            Vector2 velocity = Vector2.left * (direction * (2f + 3f * intensity));
            Vector2 size = new Vector2(0.45f + intensity * 0.85f + 0.3f * Sample(), 0.052f);
            Color tint = relayBoost
                ? new Color(0.45f, 1f, 0.88f, Mathf.Lerp(0.33f, 0.76f, intensity))
                : new Color(0.42f, 0.94f, 0.97f, intensity * opacity);
            ref Fleck fleck = ref Emit(shard != null ? shard : wind, position, velocity, size, tint, 0.19f + 0.12f * Sample());
            fleck.Renderer.flipX = direction < 0f;
        }

        internal void PlayMotionArc(Vector2 board, float direction, bool wide)
        {
            if (shard == null) return;

            Color cream = new Color32(255, 239, 197, 228);
            Color cyan = new Color32(65, 229, 235, 210);
            int segments = wide ? 5 : 4;
            for (int index = 0; index < segments; index++)
            {
                float angle = Mathf.Lerp(-0.12f, 1.23f, index / (segments - 1f));
                Vector2 ray = new Vector2(-direction * Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 position = board + ray * (wide ? 0.92f : 0.66f);
                float length = wide ? 0.61f : 0.44f;
                ref Fleck fleck = ref Emit(shard, position, ray * 1.4f, new Vector2(length, 0.11f),
                    index % 2 == 0 ? cyan : cream, 0.18f + index * 0.022f);
                fleck.Renderer.transform.rotation = Quaternion.Euler(0f, 0f, direction * (angle * Mathf.Rad2Deg + 64f));
            }
        }

        internal void PlayLandingInk(Vector2 board, float impact)
        {
            if (impact < 1.5f || shard == null) return;

            float spread = Mathf.Lerp(1.5f, 4.3f, Mathf.InverseLerp(1.5f, 9f, impact));
            for (int index = 0; index < 6; index++)
            {
                float direction = index < 3 ? -1f : 1f;
                Vector2 velocity = new Vector2(direction * spread * (0.6f + Sample() * 0.55f), 0.38f + Sample() * 0.9f);
                ref Fleck fleck = ref Emit(shard, board + new Vector2(direction * 0.28f, 0.03f), velocity,
                    new Vector2(0.24f + 0.28f * Sample(), 0.065f), new Color32(255, 237, 195, 192), 0.19f);
                fleck.Gravity = 2.7f;
                fleck.Renderer.transform.rotation = Quaternion.Euler(0f, 0f, direction * (8f + 21f * Sample()));
            }
        }

        private ref Fleck Emit(Sprite sprite, Vector2 position, Vector2 velocity, Vector2 size, Color tint, float duration)
        {
            ref Fleck fleck = ref flecks[next];
            next = (next + 1) % flecks.Length;
            fleck.Position = position;
            fleck.Velocity = velocity;
            fleck.Duration = duration;
            fleck.Time = duration;
            fleck.Tint = tint;
            fleck.Gravity = 0f;
            fleck.Spin = 0f;
            if (fleck.Renderer == null) fleck.Renderer = CreateRenderer();
            SpriteRenderer renderer = fleck.Renderer;
            renderer.sprite = sprite;
            renderer.flipX = false;
            renderer.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            renderer.transform.SetPositionAndRotation(position, Quaternion.identity);
            renderer.color = tint;
            renderer.enabled = true;
            return ref fleck;
        }

        internal void Clear()
        {
            cooldown = 0f;
            windCooldown = 0f;
            sparkCooldown = 0f;
            manualCooldown = 0f;
            for (int index = 0; index < flecks.Length; index++)
            {
                flecks[index].Time = 0f;
                if (flecks[index].Renderer != null) flecks[index].Renderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (wind != null) Destroy(wind);
            if (windTexture != null) Destroy(windTexture);
        }

        private float Sample() => (float)random.NextDouble();
    }
}
