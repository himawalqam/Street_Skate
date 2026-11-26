using System.IO;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal static class CampaignNativeArtwork
    {
        private const string Campaign = "Assets/StreetSkate/Campaign";
        private const string TileFolder = Campaign + "/Proportional Art";

        internal static void Fit(SpriteRenderer renderer, Vector2 size, bool tileX = false)
        {
            Sprite sprite = renderer.sprite;
            Vector2 native = sprite.bounds.size;
            float scale = Mathf.Min(1f, size.y / native.y);
            bool repeat = tileX && size.x > native.x * scale;
            if (!repeat) scale = Mathf.Min(scale, size.x / native.x);

            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            if (!repeat) return;

            renderer.sprite = TileSprite(sprite);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = new Vector2(size.x / scale, native.y);
        }

        private static Sprite TileSprite(Sprite source)
        {
            EnsureFolder();
            string path = $"{TileFolder}/{source.name} Tile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Sprite tile = Sprite.Create(source.texture, source.rect, source.pivot / source.rect.size, source.pixelsPerUnit,
                0, SpriteMeshType.FullRect, source.border);
            tile.name = source.name;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        internal static void AddSkyGradient(Transform parent, string stage, Sprite source, Color tint,
            Vector2 minimum, Vector2 maximum)
        {
            const int bands = 24;
            var colors = new Color[(bands + 1) * 2];
            var vertices = new Vector3[colors.Length];
            var indices = new int[bands * 6];
            var samples = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(samples, File.ReadAllBytes(AssetDatabase.GetAssetPath(source))))
                    throw new IOException("Unable to read the sky gradient source.");

                for (int i = 0; i <= bands; i++)
                {
                    float t = i / (float)bands;
                    Color color = samples.GetPixelBilinear(0.5f, t) * tint;
                    int left = i * 2;
                    float y = Mathf.Lerp(minimum.y, maximum.y, t);
                    vertices[left] = new Vector3(minimum.x, y, 0f);
                    vertices[left + 1] = new Vector3(maximum.x, y, 0f);
                    colors[left] = color;
                    colors[left + 1] = color;
                    if (i == bands) continue;

                    int face = i * 6;
                    indices[face] = left;
                    indices[face + 1] = left + 2;
                    indices[face + 2] = left + 1;
                    indices[face + 3] = left + 1;
                    indices[face + 4] = left + 2;
                    indices[face + 5] = left + 3;
                }
            }
            finally
            {
                Object.DestroyImmediate(samples);
            }

            var mesh = new Mesh { name = "Sky gradient" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = indices;
            mesh.RecalculateBounds();
            var sky = new GameObject("Sky gradient");
            sky.transform.SetParent(parent, false);
            sky.AddComponent<MeshFilter>().sharedMesh = CampaignTrackBaker.SaveMesh(stage + " Sky", mesh);
            var renderer = sky.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SkyMaterial();
            renderer.sortingOrder = -50;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Material SkyMaterial()
        {
            EnsureFolder();
            const string path = TileFolder + "/Sky Gradient.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(TileFolder)) AssetDatabase.CreateFolder(Campaign, "Proportional Art");
        }
    }
}
