using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed class CampaignTrackMesh
    {
        internal const float TileSurfaceV = 0.834f;
        private const float TileGoldBottomV = 0.807f;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<int> triangles = new List<int>();

        internal float OffsetX { get; set; }

        public void Ribbon(IReadOnlyList<Vector2> points, float thickness, float repeat, Color32 color,
            float contactOffset = 0f, bool coping = false, bool vertical = false, bool roof = false)
        {
            float u = 0f;
            int first = vertices.Count;
            float topV = roof ? 1f : TileSurfaceV;
            float bottomV = coping ? TileGoldBottomV : 0f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 previous = points[Mathf.Max(i - 1, 0)];
                Vector2 next = points[Mathf.Min(i + 1, points.Count - 1)];
                Vector2 normal = Vector2.Perpendicular((next - previous).normalized);
                Vector2 top = points[i] + normal * contactOffset;
                Vector2 depth = vertical ? Vector2.up : normal;
                if (i > 0) u += Vector2.Distance(previous, points[i]) / repeat;
                Vertex(top, new Vector2(u, topV), color);
                Vertex(top - depth * thickness, new Vector2(u, bottomV), color);
                if (i > 0) Quad(first + (i - 1) * 2);
            }

            if (!coping && !roof)
            {
                // Keep the coping legible at gameplay zoom, even on banked curves.
                Ribbon(points, Mathf.Min(0.06f, thickness * 0.24f), repeat, color, contactOffset, coping: true, vertical: vertical);
            }
        }

        public void Beam(Vector2 start, Vector2 end, float width, Color32 color, bool coping = false)
        {
            Vector2 side = Vector2.Perpendicular((end - start).normalized) * (width * 0.5f);
            float bottom = coping ? TileGoldBottomV : 0.23f;
            float top = coping ? TileSurfaceV : 0.59f;
            int first = vertices.Count;
            Vertex(start + side, new Vector2(0.18f, top), color);
            Vertex(start - side, new Vector2(0.18f, bottom), color);
            Vertex(end + side, new Vector2(0.6f, top), color);
            Vertex(end - side, new Vector2(0.6f, bottom), color);
            Quad(first);
        }

        public void FillBelow(IReadOnlyList<Vector2> profile, float bottom, Color32 color)
        {
            int first = vertices.Count;
            for (int i = 0; i < profile.Count; i++)
            {
                Vector2 point = profile[i];
                Vertex(point, new Vector2(point.x / 2.55f, point.y / 1.85f), color);
                Vertex(new Vector2(point.x, bottom), new Vector2(point.x / 2.55f, bottom / 1.85f), color);
                if (i > 0) Quad(first + (i - 1) * 2);
            }
        }

        public Mesh Build(CampaignTrackMesh roof = null, params CampaignTrackMesh[] layers)
        {
            foreach (CampaignTrackMesh layer in layers)
            {
                int offset = vertices.Count;
                AppendVertices(layer);
                foreach (int index in layer.triangles) triangles.Add(index + offset);
            }

            int roofOffset = vertices.Count;
            if (roof != null) AppendVertices(roof);

            var mesh = new Mesh { name = "Skatepark track geometry" };
            if (vertices.Count > ushort.MaxValue) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.subMeshCount = roof == null ? 1 : 2;
            mesh.SetTriangles(triangles, 0);
            if (roof != null) mesh.SetTriangles(roof.triangles, 1, true, roofOffset);

            return mesh;
        }

        private void AppendVertices(CampaignTrackMesh layer)
        {
            vertices.AddRange(layer.vertices);
            uv.AddRange(layer.uv);
            colors.AddRange(layer.colors);
        }

        private void Vertex(Vector2 position, Vector2 textureCoordinate, Color32 color)
        {
            vertices.Add(new Vector3(position.x + OffsetX, position.y, 0f));
            uv.Add(textureCoordinate);
            colors.Add(color);
        }

        private void Quad(int first)
        {
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
            triangles.Add(first + 1);
        }
    }
}
