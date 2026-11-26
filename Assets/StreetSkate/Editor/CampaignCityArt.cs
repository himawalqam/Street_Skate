using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace StreetSkate.Editor
{
    internal sealed class CampaignCityArt
    {
        private const string Folder = "Assets/StreetSkate/Art/City Rooftops/";
        private const string ReferenceFolder = "Assets/StreetSkate/Resources/Rooftop District/";
        private const float Storey = 1.85f;
        internal const string StreetLineFacades = "Street line facades";
        private const string WallMeshObject = "Walls fitted to the roof contours";
        private const float PuddleWidth = 7.2f;
        private const float IceWidth = 4.2f;

        private static readonly string[] Districts = { "Terrace", "Foundry", "Harbor", "Sundown", "Night" };
        private static readonly Color[] StoneTints =
        {
            new Color(1f, 0.96f, 1f),
            new Color(0.91f, 0.92f, 0.96f),
            new Color(0.87f, 0.96f, 1f),
            new Color(1f, 0.89f, 0.91f),
            new Color(0.74f, 0.81f, 0.97f)
        };

        private static readonly Color32[] SkyTints =
        {
            new Color32(255, 247, 239, 255), new Color32(248, 235, 218, 255),
            new Color32(221, 245, 255, 255), new Color32(255, 229, 222, 255),
            new Color32(211, 226, 255, 255)
        };
        private static readonly Color32[] SkylineTints =
        {
            new Color32(221, 223, 234, 234), new Color32(219, 213, 204, 236),
            new Color32(187, 215, 230, 228), new Color32(232, 193, 213, 224),
            new Color32(167, 187, 227, 215)
        };
        private static readonly Color32[] LightTints =
        {
            new Color32(255, 248, 234, 255), new Color32(255, 237, 220, 255),
            new Color32(230, 248, 255, 255), new Color32(255, 227, 223, 255),
            new Color32(215, 230, 255, 255)
        };
        private static readonly string[] PlantRooms = { "Tank loft", "Twin AC fan", "Tank walk", "Fan intake", "Tank service ladder" };

        private readonly Tile window;
        private readonly Tile brick;
        private readonly Tile end;
        private readonly Tile service;
        private readonly Tile cornice;
        private readonly Sprite water;
        private readonly Sprite ice;
        private readonly Dictionary<string, Sprite> fixtures;
        private readonly Sprite truss;
        private readonly Material wallMaterial;
        private bool nativeArtwork;

        public CampaignCityArt()
        {
            window = LoadTile("Window bay");
            brick = LoadTile("Brick bay");
            end = LoadTile("End bay");
            service = LoadTile("Service bay");
            cornice = LoadTile("Capped bay");
            water = LoadSprite("Long roof puddle");
            ice = LoadSprite("Roof ice patch");
            fixtures = ReferenceSprites("Rooftop Props");
            truss = ReferenceSprites("Rooftop Supports")["Girder cross brace"];

            const string path = Folder + "Masonry.mat";
            wallMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (wallMaterial == null)
            {
                wallMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(wallMaterial, path);
            }

            const string infillPath = Folder + "Brick infill.png";
            if (!(AssetImporter.GetAtPath(infillPath) is TextureImporter importer))
                throw new InvalidOperationException("Missing masonry infill texture.");

            if (importer.wrapMode != TextureWrapMode.Repeat || importer.mipmapEnabled || importer.sRGBTexture ||
                importer.alphaSource != TextureImporterAlphaSource.None ||
                importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            wallMaterial.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(infillPath);
            wallMaterial.color = new Color(1.06f, 1.06f, 1.06f);
            EditorUtility.SetDirty(wallMaterial);
            AssetDatabase.SaveAssetIfDirty(wallMaterial);
        }

        public RooftopDistrictArt Build(Transform route, RooftopRun run, CampaignTrackCourse course, int stage, float start)
        {
            nativeArtwork = stage < 3;
            int district = stage / 4;
            TilemapRenderer.Mode facadeMode = stage >= 2 && stage <= 4 ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;
            Transform art = Child(route, "Rooftop buildings and surfaces", Vector2.zero);
            Transform blocks = Child(art, "Masonry facades", Vector2.zero);
            Transform rear = Child(art, "Recessed roof equipment", Vector2.zero);
            var masonry = new CampaignTrackMesh();
            var flats = new List<Vector3>();
            Bounds[] objects = RouteObjects(route);
            int building = 0;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;

            for (int deckIndex = 0; deckIndex < course.MainDecks.Count; deckIndex++)
            {
                // Reserve the removed facade's index so later buildings keep their original layout and tint.
                if (deckIndex == course.RemovedLoadingApronIndex) building++;

                Vector2[] deck = course.MainDecks[deckIndex];
                CollectFlats(deck, flats);
                foreach (Vector2 point in deck)
                {
                    minY = Mathf.Min(minY, point.y);
                    maxY = Mathf.Max(maxY, point.y);
                }

                float left = deck[0].x;
                float right = deck[deck.Length - 1].x;
                if (right - left < 7.5f && Mathf.Abs(deck[0].y - deck[deck.Length - 1].y) < 0.3f)
                {
                    float y = deck[0].y - 0.53f;
                    PutSprite(blocks, "Braced roof connection", truss, new Vector2((left + right) * 0.5f, y - 1.07f),
                        right - left, 2.14f, -3, StoneTints[district]);
                    continue;
                }

                while (left < right - 0.01f)
                {
                    float width = 18f + ((building * 7 + stage * 3) % 5) * 3.5f;
                    float next = right - left < width + 9f ? right : left + width;
                    AddBuilding(blocks, rear, masonry, deck, left, next, building, district, objects, facadeMode);
                    building++;
                    left = next;
                }
            }

            SaveBackingMesh(blocks, masonry.Build(), route.gameObject.scene.name);
            float skyCeiling = stage == 5 || stage >= 7 ?
                course.CameraZones.Max(zone => zone.height + zone.size + 2f) : 0f;
            LayoutBackdrop(art, run, district, stage % 4, course.MainDecks[0][0].x, course.Finish.x, minY, maxY, skyCeiling);
            var districtArt = art.gameObject.AddComponent<RooftopDistrictArt>();
            if (!nativeArtwork)
            {
                districtArt.SetZones(AddPuddles(art, flats, objects, start, course.Finish.x,
                    course.RemovedLoadingApronIndex.HasValue));
            }
            return districtArt;
        }

        private void AddBuilding(Transform blocks, Transform rear, CampaignTrackMesh masonry, Vector2[] deck,
            float start, float endX, int index, int district, Bounds[] objects, TilemapRenderer.Mode facadeMode)
        {
            const float join = 0.07f;
            float left = start + join;
            float right = endX - join;
            int columns = Mathf.Max(1, Mathf.RoundToInt((right - left) / 2.55f));
            float bay = (right - left) / columns;
            Color tint = StoneTints[district];
            if (index % 4 == 1) tint *= new Color(0.90f, 0.93f, 1f);
            if (index % 4 == 3) tint *= new Color(0.94f, 0.86f, 0.86f);

            Vector2[] profile = TrimProfile(deck, left, right);
            float top = profile.Max(point => point.y);
            float bottom = profile.Min(point => point.y) - (7 + index % 3) * Storey;
            var backing = profile.Select(point => point - Vector2.up * 0.65f).ToArray();
            masonry.FillBelow(backing, bottom, tint * new Color(0.84f, 0.81f, 0.85f));

            var grid = Child(blocks, $"Building {index + 1:00}", new Vector2(left, top - 0.74f)).gameObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(bay, Storey, 1f);
            Tilemap map = Child(grid.transform, "Window bays and cornices", Vector2.zero).gameObject.AddComponent<Tilemap>();
            map.color = tint;
            var renderer = map.gameObject.AddComponent<TilemapRenderer>();
            renderer.mode = facadeMode;
            renderer.sortingOrder = -3;
            Matrix4x4 scale = Matrix4x4.Scale(new Vector3(bay / window.sprite.bounds.size.x, Storey / window.sprite.bounds.size.y, 1f));

            for (int column = 0; column < columns; column++)
            {
                float colStart = left + column * bay;
                float roof = TrimProfile(profile, colStart, colStart + bay).Min(point => point.y) - 0.72f;
                int firstRow = Mathf.Min(-1, Mathf.FloorToInt((roof - grid.transform.localPosition.y + 0.015f) / Storey) - 1);
                int lastRow = Mathf.CeilToInt((bottom - grid.transform.localPosition.y) / Storey);
                for (int row = firstRow; row >= lastRow; row--)
                {
                    bool outer = column == 0 || column == columns - 1;
                    Tile tile = outer && columns > 2 ? end : row == firstRow ? cornice : window;
                    if (!outer && row != firstRow && (column + index) % 6 == 4)
                        tile = row % 3 == 0 ? service : brick;

                    var cell = new Vector3Int(column, row, 0);
                    map.SetTile(cell, tile);
                    Matrix4x4 cellScale = scale;
                    if (nativeArtwork)
                    {
                        Vector2 size = tile.sprite.bounds.size;
                        float factor = Mathf.Min(1f, bay / size.x, Storey / size.y);
                        cellScale = Matrix4x4.Scale(new Vector3(factor, factor, 1f));
                    }
                    map.SetTransformMatrix(cell, cellScale);
                }
            }

            if (nativeArtwork || rear == null || (index + district) % 3 != 0 || right - left < 15f) return;

            float x = Mathf.Lerp(left, right, index % 2 == 0 ? 0.40f : 0.62f);
            float y = HeightAt(profile, x);
            if (Blocked(objects, x, y, 4f)) return;
            if (Mathf.Abs(HeightAt(profile, x - 3.1f) - y) > 0.16f ||
                Mathf.Abs(HeightAt(profile, x + 3.1f) - y) > 0.16f) return;

            Transform setback = Child(rear, "Roof service bay", new Vector2(x, y));
            var slate = new Color(0.70f, 0.69f, 0.77f) * tint;
            PutSprite(setback, "Service wall", service.sprite, new Vector2(-0.9f, 0.57f), 2.65f, 1.55f, -10, slate);
            PutSprite(setback, "Stone lintel", cornice.sprite, new Vector2(-0.9f, 1.36f), 2.83f, 0.19f, -9, slate);
            Sprite fixture = fixtures[PlantRooms[district]];
            float h = 1.8f / fixture.bounds.size.x * fixture.bounds.size.y;
            PutSprite(setback, fixture.name, fixture, new Vector2(1.3f, h * 0.5f - 0.12f), 1.8f, h, -10, slate);
            PutSprite(setback, "Setback parapet", brick.sprite, new Vector2(0f, -0.01f), 6.9f, 0.42f, -8, tint);
        }

        internal void ExtendFacadeCoverage(Transform route, float viewportBottom, int stage)
        {
            nativeArtwork = stage < 3;
            Transform blocks = route.Find("Rooftop buildings and surfaces/Masonry facades");
            Transform crossings = route.Find("Street line crossings");
            if (blocks.Find(StreetLineFacades) != null)
            {
                ExtendWindowTiles(blocks, viewportBottom);
                return;
            }

            Transform frontage = Child(blocks, StreetLineFacades, Vector2.zero);
            var newMasonry = new CampaignTrackMesh();
            var mode = stage >= 2 && stage <= 4 ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;
            int index = 0;
            foreach (var deck in crossings.GetComponentsInChildren<EdgeCollider2D>())
            {
                Vector2[] profile = CampaignStreetLineSections.DeckProfile(deck);
                AddBuilding(frontage, null, newMasonry, profile, profile[0].x, profile[profile.Length - 1].x,
                    index++, stage / 4, Array.Empty<Bounds>(), mode);
            }

            MeshFilter wall = blocks.Find(WallMeshObject).GetComponent<MeshFilter>();
            Mesh additions = newMasonry.Build();
            float bottom = viewportBottom - Storey;
            ExtendWallColumns(wall.sharedMesh, bottom);
            ExtendWallColumns(additions, bottom);
            var complete = new Mesh();
            if (wall.sharedMesh.vertexCount + additions.vertexCount > ushort.MaxValue)
                complete.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            complete.CombineMeshes(new[] { new CombineInstance { mesh = wall.sharedMesh }, new CombineInstance { mesh = additions } },
                mergeSubMeshes: true, useMatrices: false);
            Object.DestroyImmediate(additions);
            wall.sharedMesh = CampaignTrackBaker.SaveMesh(route.gameObject.scene.name + " Masonry", complete);
            AssetDatabase.SaveAssetIfDirty(wall.sharedMesh);
            ExtendWindowTiles(blocks, viewportBottom);
        }

        private void ExtendWindowTiles(Transform blocks, float viewportBottom)
        {
            foreach (var map in blocks.GetComponentsInChildren<Tilemap>())
            {
                BoundsInt cells = map.cellBounds;
                int lastRow = map.WorldToCell(new Vector3(map.transform.position.x, viewportBottom, 0f)).y;
                for (int x = cells.xMin; x < cells.xMax; x++)
                {
                    var bottomCell = new Vector3Int(x, cells.yMin, 0);
                    TileBase tile = map.GetTile(bottomCell);
                    if (tile == null || lastRow >= bottomCell.y) continue;

                    Matrix4x4 scale = map.GetTransformMatrix(bottomCell);
                    for (int y = bottomCell.y - 1; y >= lastRow; y--)
                    {
                        var cell = new Vector3Int(x, y, 0);
                        Tile next = tile == end ? end : x % 6 == 4 ? brick : window;
                        map.SetTile(cell, next);
                        map.SetTransformMatrix(cell, scale);
                    }
                }
            }
        }

        private static void ExtendWallColumns(Mesh mesh, float bottom)
        {
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            // FillBelow places the top and bottom vertices of each wall column in consecutive pairs.
            for (int i = 1; i < vertices.Length; i += 2)
            {
                vertices[i].y = Mathf.Min(vertices[i].y, bottom);
                uv[i].y = vertices[i].y / Storey;
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.RecalculateBounds();
        }

        private RooftopDistrictArt.SurfaceZone[] AddPuddles(Transform art, List<Vector3> flats, Bounds[] objects,
            float start, float finish, bool removedLoadingApron)
        {
            Transform surfaces = Child(art, "Puddles and ice patches", Vector2.zero);
            var zones = new List<RooftopDistrictArt.SurfaceZone>(4);
            var centers = new List<Vector2>(4);
            for (int i = 0; i < 4; i++)
            {
                if (i == 1 && removedLoadingApron) continue;

                bool isWater = i % 2 == 0;
                float width = isWater ? PuddleWidth : IceWidth;
                float target = Mathf.Lerp(start, finish, 0.17f + 0.22f * i);
                float best = float.PositiveInfinity;
                Vector2 center = default;
                foreach (Vector3 flat in flats)
                {
                    float first = Mathf.Max(start + 12f, flat.x + width * 0.5f + 3f);
                    float last = Mathf.Min(finish - 12f, flat.y - 10.5f);
                    for (float x = first; x <= last; x += 1f)
                    {
                        float distance = Mathf.Abs(x - target);
                        if (distance >= best || Blocked(objects, x, flat.z, 7.5f) ||
                            centers.Any(point => Mathf.Abs(point.x - x) < 28f)) continue;

                        best = distance;
                        center = new Vector2(x, flat.z);
                    }
                }

                if (float.IsPositiveInfinity(best)) continue;
                zones.Add(new RooftopDistrictArt.SurfaceZone(center, width, isWater ? RooftopSurface.Water : RooftopSurface.Ice));
                centers.Add(center);
                PutSprite(surfaces, isWater ? "Standing water" : "Frozen standing water", isWater ? water : ice,
                    center - Vector2.up * 0.025f, width, isWater ? 0.42f : 0.49f, 4, Color.white);
            }
            return zones.ToArray();
        }

        private static void CollectFlats(Vector2[] path, List<Vector3> flats)
        {
            int start = 0;
            for (int i = 1; i < path.Length; i++)
            {
                if (Mathf.Abs(path[i].y - path[start].y) <= 0.08f && i < path.Length - 1) continue;

                int end = Mathf.Abs(path[i].y - path[start].y) <= 0.08f ? i : i - 1;
                if (path[end].x - path[start].x >= 16f)
                    flats.Add(new Vector3(path[start].x, path[end].x, path[start].y));

                start = i;
            }
        }

        private static Bounds[] RouteObjects(Transform route)
        {
            Physics2D.SyncTransforms();
            var occupied = route.GetComponentsInChildren<Collider2D>()
                .Where(collider => collider.enabled && !collider.name.StartsWith("Rideable deck", StringComparison.Ordinal))
                .Select(collider => collider.bounds).ToList();
            foreach (RooftopLoopTrack loop in route.GetComponentsInChildren<RooftopLoopTrack>())
                occupied.Add(new Bounds(loop.Center, Vector3.one * (loop.Radius * 2f + 2f)));

            return occupied.Where(bounds => bounds.size.x > 0.001f).ToArray();
        }

        private static bool Blocked(Bounds[] objects, float x, float y, float margin)
        {
            return objects.Any(bounds => x + margin > bounds.min.x && x - margin < bounds.max.x &&
                y + 3f > bounds.min.y && y - 1f < bounds.max.y);
        }

        private static Vector2[] TrimProfile(Vector2[] path, float left, float right)
        {
            var result = new List<Vector2> { new Vector2(left, HeightAt(path, left)) };
            foreach (Vector2 point in path)
            {
                if (point.x > left && point.x < right) result.Add(point);
            }
            result.Add(new Vector2(right, HeightAt(path, right)));
            return result.ToArray();
        }

        private static float HeightAt(Vector2[] path, float x)
        {
            for (int i = 1; i < path.Length; i++)
            {
                if (x <= path[i].x)
                    return Mathf.Lerp(path[i - 1].y, path[i].y, Mathf.InverseLerp(path[i - 1].x, path[i].x, x));
            }
            return path[path.Length - 1].y;
        }

        private void SaveBackingMesh(Transform blocks, Mesh mesh, string sceneName)
        {
            mesh = CampaignTrackBaker.SaveMesh(sceneName + " Masonry", mesh);

            GameObject wall = Child(blocks, WallMeshObject, Vector2.zero).gameObject;
            wall.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = wall.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = wallMaterial;
            renderer.sortingOrder = -4;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            AssetDatabase.SaveAssetIfDirty(mesh);
        }

        private void LayoutBackdrop(Transform art, RooftopRun run, int districtIndex, int chapterAct, float start, float finish,
            float minY, float maxY, float skyCeiling)
        {
            var serialized = new SerializedObject(run);
            var sky = (SpriteRenderer)serialized.FindProperty("skyline").objectReferenceValue;
            var skyline = (SpriteRenderer)serialized.FindProperty("distanceLayer").objectReferenceValue;
            if (sky == null || skyline == null) throw new InvalidOperationException("Campaign scene is missing its backdrop renderers.");

            string district = Districts[districtIndex];
            float width = finish - start + 78f;
            float height = Mathf.Max(27f, maxY - minY + 23f);
            float x = (start + finish) * 0.5f;
            float y = (minY + maxY) * 0.5f - 0.8f;
            Color skyTint = Color.Lerp(SkyTints[districtIndex], LightTints[districtIndex], chapterAct * 0.12f);
            float skyExtension = skyCeiling > 0f ? Mathf.Max(0f, skyCeiling - (y + height * 0.5f)) : 0f;
            Sprite skySource = LoadSprite(district + " sky");
            if (nativeArtwork)
            {
                sky.enabled = false;
                sky.sprite = null;
                sky.transform.localScale = Vector3.one;
                CampaignNativeArtwork.AddSkyGradient(art, run.gameObject.scene.name, skySource, skyTint,
                    new Vector2(start - 60f, minY - 30f), new Vector2(finish + 60f, maxY + 28f));
            }
            else
            {
                ConfigureSprite(sky, skySource, new Vector2(x, y + skyExtension * 0.5f), width, height + skyExtension,
                    -50, skyTint);
            }

            Sprite city = LoadSprite(district + " skyline", fullRect: true);
            float horizon = Mathf.Lerp(minY, maxY, 0.28f) + 3.7f;
            ConfigureSprite(skyline, city, new Vector2(x + chapterAct * 3.7f, horizon), city.bounds.size.x, city.bounds.size.y,
                -40, SkylineTints[districtIndex]);
            if (nativeArtwork)
            {
                Color tint = skyline.color;
                tint.a *= 0.40f;
                skyline.color = tint;
            }
            skyline.drawMode = SpriteDrawMode.Tiled;
            float cityHeight = Mathf.Clamp(height * 0.74f, 20f, 30f);
            float scale = cityHeight / city.bounds.size.y;
            if (nativeArtwork) scale = Mathf.Min(1f, scale);
            skyline.transform.localScale = new Vector3(scale, scale, 1f);
            skyline.size = new Vector2(width / scale, city.bounds.size.y);
            skyline.name = district + " city blocks";
            sky.name = district + " sky";

            Transform existing = sky.transform.parent.Find("Sun or moon");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            bool night = districtIndex == Districts.Length - 1;
            float diameter = night ? 1.22f : Mathf.Lerp(1.66f, 2.2f, districtIndex / 3f);
            Color discTint = night ? new Color(0.78f, 0.88f, 1f, 0.94f) : LightTints[districtIndex];
            PutSprite(sky.transform.parent, "Sun or moon", LoadSprite("Sun disc"),
                new Vector2(start + 19f + chapterAct * 7.2f, Mathf.Lerp(5.5f, 3.9f, districtIndex / 4f)),
                diameter, diameter, -45, discTint);

            foreach (GameObject root in run.gameObject.scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent(out Light2D light) || light.lightType != Light2D.LightType.Global) continue;

                light.color = LightTints[districtIndex];
                light.intensity = Mathf.Lerp(1.04f, 0.88f, districtIndex / 4f) - chapterAct * 0.01f;
            }
        }

        private static Tile LoadTile(string name)
        {
            string path = Folder + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;

            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = name;
            tile.sprite = LoadSprite(name);
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        private static Sprite LoadSprite(string name, bool fullRect = false)
        {
            string path = Folder + name + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null && !fullRect) return sprite;

            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing city sprite " + path);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (sprite != null && settings.spriteMeshType == SpriteMeshType.FullRect) return sprite;

            if (sprite == null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.ReadTextureSettings(settings);
            }

            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Dictionary<string, Sprite> ReferenceSprites(string sheet)
        {
            return AssetDatabase.LoadAllAssetsAtPath(ReferenceFolder + sheet + ".png").OfType<Sprite>().ToDictionary(sprite => sprite.name);
        }

        private void PutSprite(Transform parent, string name, Sprite sprite, Vector2 position, float width, float height,
            int order, Color tint)
        {
            var renderer = Child(parent, name, position).gameObject.AddComponent<SpriteRenderer>();
            // Reference sheets use bottom-centered pivots. Compensate after sizing the artwork.
            Vector2 offset = new Vector2(sprite.bounds.center.x * width / sprite.bounds.size.x,
                sprite.bounds.center.y * height / sprite.bounds.size.y);
            ConfigureSprite(renderer, sprite, (Vector2)parent.TransformPoint(position - offset), width, height, order, tint);
            if (!nativeArtwork) return;

            bool repeat = sprite == brick.sprite || sprite == cornice.sprite || sprite == truss ||
                sprite == water || sprite == ice;
            CampaignNativeArtwork.Fit(renderer, new Vector2(width, height), repeat);
            Vector3 offsetFromPivot = renderer.bounds.center - renderer.transform.position;
            renderer.transform.position = parent.TransformPoint(position) - offsetFromPivot;
        }

        private static void ConfigureSprite(SpriteRenderer renderer, Sprite sprite, Vector2 position, float width, float height,
            int order, Color tint)
        {
            renderer.sprite = sprite;
            renderer.enabled = true;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.sortingOrder = order;
            renderer.color = tint;
            renderer.transform.position = position;
            renderer.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
        }

        private static Transform Child(Transform parent, string name, Vector2 position)
        {
            var child = new GameObject(name).transform;
            SceneManager.MoveGameObjectToScene(child.gameObject, parent.gameObject.scene);
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }
    }
}
