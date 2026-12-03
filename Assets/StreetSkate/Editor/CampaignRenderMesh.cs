using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreetSkate.Editor
{
    internal static class CampaignRenderMesh
    {
        internal static bool IsTrack(string name)
        {
            return name.Length > 3 && char.IsDigit(name[0]) && char.IsDigit(name[1]) && name[2] == '_' && name.IndexOf(' ') < 0;
        }

        internal static Mesh CompactTrack(Mesh source)
        {
            if (source.GetVertexAttributes().Any(attribute => attribute.attribute != VertexAttribute.Position &&
                    attribute.attribute != VertexAttribute.TexCoord0 && attribute.attribute != VertexAttribute.Color))
                return null;

            Vector3[] positions = source.vertices;
            Vector2[] coordinates = source.uv;
            Color32[] colors = source.colors32;
            if (positions.Length != coordinates.Length || positions.Length != colors.Length) return null;

            var lookup = new Dictionary<(Vector3, Vector2, Color32), int>(positions.Length);
            var vertices = new List<Vector3>(positions.Length);
            var uv = new List<Vector2>(positions.Length);
            var vertexColors = new List<Color32>(positions.Length);
            var remap = new int[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var key = (positions[i], coordinates[i], colors[i]);
                if (!lookup.TryGetValue(key, out int index))
                {
                    index = vertices.Count;
                    lookup.Add(key, index);
                    vertices.Add(positions[i]);
                    uv.Add(coordinates[i]);
                    vertexColors.Add(colors[i]);
                }
                remap[i] = index;
            }

            var sections = new List<int>[source.subMeshCount];
            bool reduced = vertices.Count < positions.Length;
            for (int submesh = 0; submesh < sections.Length; submesh++)
            {
                if (source.GetTopology(submesh) != MeshTopology.Triangles) return null;

                int[] triangles = source.GetTriangles(submesh);
                var indices = new List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = remap[triangles[i]];
                    int b = remap[triangles[i + 1]];
                    int c = remap[triangles[i + 2]];
                    if (a == b || a == c || b == c) continue;

                    indices.Add(a);
                    indices.Add(b);
                    indices.Add(c);
                }
                reduced |= indices.Count < triangles.Length;
                sections[submesh] = indices;
            }
            if (!reduced) return null;

            // Use a fresh mesh so the serialized vertex and index buffers are replaced together.
            var mesh = new Mesh
            {
                name = source.name,
                indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(vertexColors);
            mesh.subMeshCount = sections.Length;
            for (int submesh = 0; submesh < sections.Length; submesh++)
            {
                mesh.SetTriangles(sections[submesh], submesh, false);
            }
            mesh.bounds = source.bounds;
            return mesh;
        }

        internal static void DisableRuntimeReads(Mesh mesh)
        {
            var data = new SerializedObject(mesh);
            SerializedProperty readable = data.FindProperty("m_IsReadable");
            if (readable == null) throw new InvalidOperationException("Mesh Read/Write setting was not found.");

            readable.boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
