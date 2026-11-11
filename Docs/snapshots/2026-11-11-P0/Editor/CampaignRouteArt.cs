using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal static class CampaignRouteArt
    {
        private const string Atlas = "Assets/StreetSkate/Art/Campaign Route Art.png";
        private const string Branch = "High and low route sign";
        private const string Hazard = "Gap edge hatching";
        private const string Landing = "Landing bracket";
        private const int AtlasSize = 1024;
        private const int LandmarkOrder = -6;
        private const int SignOrder = 0;
        private const int PaintOrder = 4;

        // The four columns in each row follow the campaign's stage order within the district.
        private static readonly string[] Landmarks =
        {
            "Painted water tank", "Station clock canopy", "Terraced greenhouse", "Twin roof fans",
            "Dock hoist", "Tower crane", "Braced scaffold", "Brickworks shift clock",
            "Harbor lighthouse", "Breakwater signal", "Stacked cargo boxes", "Bridge control cabin",
            "Elevated tram shelter", "Twin pressure tanks", "Sundown mural", "Observatory dome",
            "Neon gateway", "Night freight shed", "Microwave relay", "Midnight signal tower"
        };

        private static readonly string[] DistrictProps =
        {
            "Dayline vent and planter", "Worksite tool rack", "Harbor cable bollards", "Amber intake duct", "Night service panel"
        };

        public static void Decorate(Transform root, int stageIndex, IReadOnlyList<Vector2> landmarks,
            IReadOnlyList<Vector2> branches, IReadOnlyList<Vector2> hazardEdges, IReadOnlyList<Vector2> landings,
            Func<float, float, float> deckHeightAt)
        {
            Dictionary<string, Sprite> sprites = LoadSprites();
            Transform art = CreateChild(root, "Route art", Vector2.zero);
            Sprite landmark = sprites[Landmarks[stageIndex]];
            Sprite prop = sprites[DistrictProps[stageIndex / 4]];
            for (int i = 0; i < landmarks.Count; i++)
            {
                // The larger silhouette identifies the stage. Later sections share the district's fixtures.
                if (i == 0)
                {
                    Vector2 point = DeckAnchor(landmarks[i], 2.35f, -0.78f, deckHeightAt);
                    Place(art, landmark, point, 1.55f, LandmarkOrder);
                }
                else
                {
                    Vector2 point = DeckAnchor(landmarks[i], 1.6f, -0.48f, deckHeightAt);
                    Place(art, prop, point, 1.15f, LandmarkOrder);
                }
            }

            foreach (Vector2 branch in branches)
            {
                Vector2 point = DeckAnchor(branch, -3f, -0.08f, deckHeightAt);
                Place(art, sprites[Branch], point, 1f, SignOrder);
            }

            foreach (Vector2 edge in hazardEdges)
            {
                Place(art, sprites[Hazard], edge + new Vector2(-0.65f, -0.07f), 0.54f, PaintOrder);
            }

            foreach (Vector2 landing in landings)
            {
                Place(art, sprites[Landing], landing + new Vector2(0.7f, -0.07f), 0.55f, PaintOrder);
            }
        }

        private static Vector2 DeckAnchor(Vector2 point, float horizontalOffset, float verticalOffset,
            Func<float, float, float> deckHeightAt)
        {
            float x = point.x + horizontalOffset;
            float y = deckHeightAt(x, float.NaN);
            for (int attempt = 0; float.IsNaN(y) && attempt < 8; attempt++)
            {
                x -= 0.75f;
                y = deckHeightAt(x, float.NaN);
            }

            return new Vector2(x, (float.IsNaN(y) ? point.y : y) + verticalOffset);
        }

        private static void Place(Transform parent, Sprite sprite, Vector2 position, float scale, int order)
        {
            Transform marker = CreateChild(parent, sprite.name, position);
            marker.localScale = new Vector3(scale, scale, 1f);
            var renderer = marker.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
        }

        private static Transform CreateChild(Transform parent, string name, Vector2 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static Dictionary<string, Sprite> LoadSprites()
        {
            SpriteRect[] frames = AtlasFrames();
            Dictionary<string, Sprite> sprites = ReadSprites();
            if (frames.All(frame => sprites.ContainsKey(frame.name))) return sprites;

            if (!(AssetImporter.GetAtPath(Atlas) is TextureImporter importer))
            {
                throw new InvalidOperationException("Missing the campaign route art atlas.");
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Multiple;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 64f;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.filterMode = FilterMode.Bilinear;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = AtlasSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existingFrames = provider.GetSpriteRects().ToDictionary(frame => frame.name);
            foreach (SpriteRect frame in frames)
            {
                if (existingFrames.TryGetValue(frame.name, out SpriteRect existing)) frame.spriteID = existing.spriteID;
            }

            provider.SetSpriteRects(frames);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                frames.Select(frame => new SpriteNameFileIdPair(frame.name, frame.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            sprites = ReadSprites();
            if (!frames.All(frame => sprites.ContainsKey(frame.name)))
            {
                throw new InvalidOperationException("Could not import every campaign route art sprite.");
            }
            return sprites;
        }

        private static Dictionary<string, Sprite> ReadSprites()
        {
            return AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToDictionary(sprite => sprite.name);
        }

        private static SpriteRect[] AtlasFrames()
        {
            var frames = new List<SpriteRect>(Landmarks.Length + DistrictProps.Length + 3);
            for (int i = 0; i < Landmarks.Length; i++)
            {
                frames.Add(Frame(Landmarks[i], i % 4 * 256, i / 4 * 144, 256, 144, SpriteAlignment.BottomCenter));
            }

            for (int i = 0; i < DistrictProps.Length; i++)
            {
                frames.Add(Frame(DistrictProps[i], i * 128, 720, 128, 96, SpriteAlignment.BottomCenter));
            }

            frames.Add(Frame(Branch, 0, 832, 192, 112, SpriteAlignment.BottomCenter));
            frames.Add(Frame(Hazard, 192, 832, 144, 40, SpriteAlignment.TopCenter));
            frames.Add(Frame(Landing, 336, 832, 144, 40, SpriteAlignment.TopCenter));
            return frames.ToArray();
        }

        private static SpriteRect Frame(string name, int left, int top, int width, int height, SpriteAlignment alignment)
        {
            return new SpriteRect
            {
                name = name,
                rect = new Rect(left, AtlasSize - top - height, width, height),
                alignment = alignment,
                pivot = new Vector2(0.5f, alignment == SpriteAlignment.TopCenter ? 1f : 0f),
                spriteID = new GUID(Hash128.Compute(Atlas + "/" + name).ToString())
            };
        }
    }
}
