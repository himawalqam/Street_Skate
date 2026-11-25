using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreetSkate
{
    [DefaultExecutionOrder(-40)]
    public abstract class RooftopMechanism : MonoBehaviour
    {
        [SerializeField] private RooftopSkater rider;

        protected RooftopSkater Rider => rider;
        private bool paused = true;
        private RooftopMechanismEffects effects;

        protected float EffectTime { get; private set; }

        public void SetPaused(bool value)
        {
            paused = value;
        }

        public abstract void ResetCycle();

        private void FixedUpdate()
        {
            if (!paused && rider != null && rider.IsRiding)
            {
                EffectTime += Time.fixedDeltaTime;
                Step(Time.fixedDeltaTime);
            }
        }

        private void LateUpdate()
        {
            SpriteRenderer anchor = EffectAnchor;
            if (anchor == null || rider == null || Mathf.Abs(anchor.transform.position.x - rider.TrackPosition.x) > 60f)
            {
                effects?.Hide();
                return;
            }

            effects ??= new RooftopMechanismEffects(transform, anchor);
            effects.Begin();
            DrawEffects(effects);
            effects.Submit();
        }

        protected virtual void OnDisable() => effects?.Hide();

        private void OnDestroy() => effects?.Dispose();

        protected abstract SpriteRenderer EffectAnchor { get; }
        private protected abstract void DrawEffects(RooftopMechanismEffects layer);
        protected virtual void Step(float step)
        {
        }
    }

    internal sealed class RooftopMechanismEffects
    {
        internal static readonly Color Amber = new Color32(255, 180, 78, 255);
        internal static readonly Color Coral = new Color32(250, 104, 76, 255);
        internal static readonly Color Mint = new Color32(109, 244, 220, 255);
        internal static readonly Color Pale = new Color32(226, 255, 245, 255);
        internal static readonly Color Steel = new Color32(46, 62, 72, 255);

        private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
        private readonly Mesh mesh = new Mesh { name = "Rooftop mechanism effects" };
        private readonly MeshRenderer renderer;
        private readonly List<Vector3> vertices = new List<Vector3>(640);
        private readonly List<Vector2> uv = new List<Vector2>(640);
        private readonly List<Color32> colors = new List<Color32>(640);
        private readonly List<int> indices = new List<int>(960);
        private readonly List<Vector2> edgePoints = new List<Vector2>();
        private Matrix4x4 worldToLocal;
        private float depth;

        internal RooftopMechanismEffects(Transform owner, SpriteRenderer source)
        {
            var layer = new GameObject("Mechanism effects");
            layer.transform.SetParent(owner, false);
            mesh.MarkDynamic();
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = 15;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture(MainTexture, Texture2D.whiteTexture);
            renderer.SetPropertyBlock(properties);
        }

        internal void Begin()
        {
            worldToLocal = renderer.transform.worldToLocalMatrix;
            depth = renderer.transform.position.z;
            vertices.Clear();
            uv.Clear();
            colors.Clear();
            indices.Clear();
        }

        internal void Submit()
        {
            renderer.enabled = vertices.Count != 0;
            if (!renderer.enabled) return;

            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        internal void Hide() => renderer.enabled = false;

        internal void Dispose()
        {
            Object.Destroy(mesh);
            if (renderer != null) Object.Destroy(renderer.gameObject);
        }

        internal void Stroke(Vector2 from, Vector2 to, float width, Color tint)
        {
            Stroke(from, to, width, width, tint, tint);
        }

        internal void Stroke(Vector2 from, Vector2 to, float headWidth, float tailWidth, Color head, Color tail)
        {
            Vector2 normal = Vector2.Perpendicular(to - from).normalized * 0.5f;
            Vector2 headSide = normal * headWidth;
            Vector2 tailSide = normal * tailWidth;
            int start = vertices.Count;
            Vertex(from - headSide, head);
            Vertex(from + headSide, head);
            Vertex(to + tailSide, tail);
            Vertex(to - tailSide, tail);
            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 3);
        }

        internal void Chevron(Vector2 tip, Vector2 direction, float size, float width, Color tint)
        {
            Vector2 back = tip - direction * size;
            Vector2 side = Vector2.Perpendicular(direction) * (0.66f * size);
            Stroke(back - side, tip, width, tint);
            Stroke(back + side, tip, width, tint);
        }

        internal void Ring(Vector2 center, Vector2 radius, float width, Color tint, int corners = 12)
        {
            Vector2 previous = center + Vector2.right * radius.x;
            for (int corner = 1; corner <= corners; corner++)
            {
                float angle = corner * (2f * Mathf.PI / corners);
                Vector2 next = center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y);
                Stroke(previous, next, width, tint);
                previous = next;
            }
        }

        internal bool TryGetSpan(Collider2D collider, out Vector2 left, out Vector2 right)
        {
            left = right = default;
            if (!(collider is EdgeCollider2D edge) || edge.GetPoints(edgePoints) < 2) return false;

            left = edge.transform.TransformPoint(edgePoints[0] + edge.offset);
            right = edge.transform.TransformPoint(edgePoints[edgePoints.Count - 1] + edge.offset);
            return true;
        }

        internal void DeckLine(Vector2 left, Vector2 right, Color tint)
        {
            Vector2 depth = Vector2.down * 0.09f;
            Stroke(left + depth, right + depth, 0.17f, Steel);
            Stroke(left, right, 0.055f, tint);
        }

        internal static Color Opacity(Color tint, float alpha)
        {
            tint.a = Mathf.Clamp01(alpha);
            return tint;
        }

        private void Vertex(Vector2 position, Color tint)
        {
            vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(position.x, position.y, depth)));
            uv.Add(new Vector2(0.5f, 0.5f));
            colors.Add(tint);
        }
    }
}
