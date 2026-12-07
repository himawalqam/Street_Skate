using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

namespace StreetSkate.Editor
{
    public static class RooftopComicMigration
    {
        private const string Art = "Assets/StreetSkate/Art/Urban Comic/";
        private const string Shared = "Assets/StreetSkate/Resources/Urban Comic/";
        private const string Home = "Assets/Scenes/ForbiddenMechanicsHome.unity";
        private const string CampaignHud = "Assets/StreetSkate/Campaign/Shared/Campaign HUD.prefab";
        private const string HomeButtons = Art + "Home Menu Buttons.png";
        private const string HudArtwork = Art + "Retro HUD.png";
        private const string FarName = "Comic - Distant city";
        private const string BackgroundName = "Comic - Background";
        private const string LegacyBackgroundName = "Comic - Static Background";
        private const string SharedSkyline = Art + "Terrace Scrolling Skyline.png";
        private static readonly string[] Districts = { "Terrace", "Foundry", "Harbor", "Sundown" };
        private static readonly string[] Backgrounds = { "Terrace", "Sundown" };
        private static readonly string[] ModuleNames = { "Wide bay", "Double bay", "Dock grille", "Blank bay", "Capped bay", "End bay" };

        // Sky, shadow and highlight for each district theme.
        private static readonly string[][] Colors =
        {
            new[] { "71C5EE", "344A70", "F5CE48" },
            new[] { "71C5EE", "344A70", "F5CE48" },
            new[] { "71C5EE", "284E70", "F07A60" },
            new[] { "F8AC79", "403656", "F8D197" }
        };

        public static string PrepareAssets()
        {
            Directory.CreateDirectory(Shared);
            MakeHomeArt();
            AssetDatabase.Refresh();

            foreach (string path in Directory.GetFiles(Art, "*.png"))
            {
                string file = Path.GetFileNameWithoutExtension(path);
                string assetPath = Art + Path.GetFileName(path);
                if (assetPath == HomeButtons || assetPath == HudArtwork) continue;
                if (file.EndsWith(" Scrolling Skyline")) ConfigureSkylineTexture(assetPath);
                else ConfigureImage(assetPath);
            }
            foreach (string path in Directory.GetFiles(Shared, "*.png"))
            {
                string file = Path.GetFileNameWithoutExtension(path);
                ConfigureImage(Shared + Path.GetFileName(path), repeat: file == "Hazard Stripe", plate: file == "Cut Plate");
            }

            Material scenery = SharedMaterial(Art + "Comic Scenery.mat", "Sprites/Default");
            Material stripes = SharedMaterial(Shared + "Warning Stripe.mat", "Sprites/Default");
            stripes.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Shared + "Hazard Stripe.png");
            EditorUtility.SetDirty(stripes);

            for (int district = 0; district < Districts.Length; district++)
            {
                string name = Districts[district];
                string path = Art + name + ".asset";
                var theme = AssetDatabase.LoadAssetAtPath<RooftopComicTheme>(path);
                if (theme == null)
                {
                    theme = ScriptableObject.CreateInstance<RooftopComicTheme>();
                    AssetDatabase.CreateAsset(theme, path);
                }
                string[] colors = Colors[district];
                theme.district = name;
                theme.skyColor = Hex(colors[0]);
                theme.shadow = Hex(colors[1]);
                theme.accent = Hex(colors[2]);
                theme.walls = new[] { CampaignCityArt.WallTint };
                AssignBackdrop(theme);
                theme.streetFlash = Sprite(name + " Mark");
                theme.sceneryMaterial = scenery;
                EditorUtility.SetDirty(theme);
            }
            foreach (string name in ModuleNames)
            {
                string path = Art + "Facade " + name + ".asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }
                tile.sprite = Sprite(name);
                tile.flags = TileFlags.None;
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
            }
            PrepareFacadeAtlas();
            AssetDatabase.SaveAssets();
            return "Four themes, six facade modules and two shared materials.";
        }

        public static string PrepareBackgroundAssets()
        {
            RequireCleanEditor();
            foreach (string name in Backgrounds)
            {
                string assetName = name + " Static Background";
                ConfigureImage(Art + assetName + ".png");
            }
            ConfigureSkylineTexture(SharedSkyline);
            foreach (string name in Districts)
            {
                var theme = AssetDatabase.LoadAssetAtPath<RooftopComicTheme>(Art + name + ".asset");
                AssignBackdrop(theme);
                EditorUtility.SetDirty(theme);
                AssetDatabase.SaveAssetIfDirty(theme);
            }
            return "Imported two sky sprites and the shared skyline texture.";
        }

        private static void AssignBackdrop(RooftopComicTheme theme)
        {
            string background = theme.district == "Foundry" || theme.district == "Harbor" ? "Terrace" : theme.district;
            theme.background = Sprite(background + " Static Background");
            theme.skyline = AssetDatabase.LoadAssetAtPath<Texture2D>(SharedSkyline);
            theme.skylineTint = background switch
            {
                "Sundown" => new Color32(185, 136, 162, 255),
                _ => new Color32(129, 190, 215, 255)
            };
        }

        internal static void PrepareFacadeAtlas()
        {
            string path = Art + "Facade Comics.spriteatlas";
            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                atlas.SetPackingSettings(new SpriteAtlasPackingSettings { padding = 4, enableRotation = false, enableTightPacking = false });
                atlas.SetTextureSettings(new SpriteAtlasTextureSettings { readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear });
                atlas.Add(ModuleNames.Concat(Districts.Select(name => name + " Mark")).Select(name => (Object)Sprite(name)).ToArray());
                AssetDatabase.CreateAsset(atlas, path);
            }

            TextureImporterPlatformSettings settings = atlas.GetPlatformSettings("WebGL");
            if (settings.overridden && settings.format == TextureImporterFormat.ASTC_6x6 &&
                settings.compressionQuality == 100 && !settings.crunchedCompression)
                return;

            settings.overridden = true;
            settings.format = TextureImporterFormat.ASTC_6x6;
            settings.compressionQuality = 100;
            settings.crunchedCompression = false;
            atlas.SetPlatformSettings(settings);
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssetIfDirty(atlas);
        }

        public static string ApplyArtwork(int start, int count)
        {
            string[] stages = StagePaths();
            RequireCleanEditor();
            var summary = new List<string>();
            for (int index = start; index < Mathf.Min(start + count, stages.Length); index++)
            {
                GameObject stage = CampaignStageAssets.Open(stages[index]);
                try
                {
                    var run = stage.GetComponentInChildren<RooftopRun>(true);
                    var data = new SerializedObject(run);
                    int district = data.FindProperty("stageIndex").intValue / 4;
                    var theme = AssetDatabase.LoadAssetAtPath<RooftopComicTheme>(Art + Districts[district] + ".asset");
                    if (theme == null) throw new InvalidOperationException("Prepare the comic theme assets first.");

                    var colliders = stage.GetComponentsInChildren<Collider2D>(true);
                    string[] snapshot = colliders.Select(EditorJsonUtility.ToJson).ToArray();
                    ConfigureBackdrop(run, data, theme);
                    int maps = StyleFacades(data, theme, district);
                    StyleWorld(data, theme);
                    for (int collider = 0; collider < colliders.Length; collider++)
                    {
                        if (snapshot[collider] != EditorJsonUtility.ToJson(colliders[collider]))
                            throw new InvalidOperationException("Collider data changed in " + stage.name);
                    }
                    CampaignStageAssets.Save(stage, stages[index]);
                    summary.Add($"{stage.name}: {theme.district}, {maps} facades, {colliders.Length} stable colliders");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(stage);
                }
            }
            return string.Join("\n", summary);
        }

        public static string ApplyHome()
        {
            string original = RequireCleanEditor();
            try
            {
                Scene scene = EditorSceneManager.OpenScene(Home, OpenSceneMode.Single);
                var home = Object.FindObjectOfType<RooftopHome>();
                var data = new SerializedObject(home);
                var menu = (GameObject)data.FindProperty("home").objectReferenceValue;
                var backdrop = (RectTransform)data.FindProperty("screenBackdrop").objectReferenceValue;
                backdrop.GetComponent<Image>().sprite = Sprite("Home Poster");
                backdrop.GetComponent<Image>().color = Color.white;
                var layoutEditor = data.FindProperty("controlLayoutEditor").objectReferenceValue;
                if (layoutEditor != null)
                {
                    var layoutData = new SerializedObject(layoutEditor);
                    var layoutBackdrop = (Image)layoutData.FindProperty("backdrop").objectReferenceValue;
                    if (layoutBackdrop != null) layoutBackdrop.sprite = backdrop.GetComponent<Image>().sprite;
                }

                ConfigureHomeMenu(data, (RectTransform)menu.transform);

                var hero = (RectTransform)menu.transform.Find("Canva roof and skater");
                hero.GetComponent<Image>().sprite = Sprite("Home Skater");
                hero.anchorMin = new Vector2(1f, 0.5f);
                hero.anchorMax = hero.anchorMin;
                hero.pivot = Vector2.one * 0.5f;
                hero.anchoredPosition = new Vector2(-515f, 56f);
                hero.sizeDelta = new Vector2(244f, 232f);
                var browser = (GameObject)data.FindProperty("levels").objectReferenceValue;
                foreach (Text label in browser.GetComponentsInChildren<Text>(true))
                {
                    string text = label.text.Trim();
                    if (text == "关卡" || text == "区域" || text == "通关星级") label.enabled = false;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save home artwork");
                return "Home title and four illustrated menu actions.";
            }
            finally
            {
                EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
            }
        }

        public static string ApplyHudPrefab()
        {
            var contents = PrefabUtility.LoadPrefabContents(CampaignHud);
            try
            {
                var hud = contents.GetComponent<RooftopHud>();
                var artwork = AssetDatabase.LoadAllAssetsAtPath(HudArtwork).OfType<Sprite>().ToDictionary(sprite => sprite.name);
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/StreetSkate/Art/NotoSansSC-UI.ttf");
                hud.BakeComicArtwork(artwork, font);
                PrefabUtility.SaveAsPrefabAsset(contents, CampaignHud, out bool saved);
                if (!saved) throw new IOException("Could not save " + CampaignHud);
                return CampaignHud;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        public static string ApplyBackgrounds(int start, int count)
        {
            RequireCleanEditor();
            string[] stages = StagePaths();
            string proof = Path.GetFullPath("artifacts/urban-comic/after");
            Directory.CreateDirectory(proof);
            var summary = new List<string>();
            for (int index = start; index < Mathf.Min(start + count, stages.Length); index++)
            {
                GameObject stage = CampaignStageAssets.Open(stages[index]);
                try
                {
                    var run = stage.GetComponentInChildren<RooftopRun>(true);
                    var data = new SerializedObject(run);
                    var theme = (RooftopComicTheme)data.FindProperty("comicTheme").objectReferenceValue;
                    var camera = (Camera)data.FindProperty("routeCamera").objectReferenceValue;
                    ConfigureBackdrop(run, data, theme);
                    if (index % 4 == 0) Capture(camera, Path.Combine(proof, stage.name + ".png"), 960, 540);
                    CampaignStageAssets.Save(stage, stages[index]);
                    summary.Add($"{stage.name}: {theme.skyline.name}");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(stage);
                }
            }
            return string.Join("\n", summary);
        }

        internal static void ConfigureBackdrop(RooftopRun run, SerializedObject data, RooftopComicTheme theme)
        {
            if (theme == null || theme.background == null || theme.skyline == null)
                throw new InvalidOperationException("Import the background artwork first.");

            var camera = (Camera)data.FindProperty("routeCamera").objectReferenceValue;
            var sky = (SpriteRenderer)data.FindProperty("skyline").objectReferenceValue;
            var mid = (SpriteRenderer)data.FindProperty("distanceLayer").objectReferenceValue;
            Transform backdrop = mid.transform.parent;
            var far = backdrop.Find(FarName)?.GetComponent<SpriteRenderer>();
            foreach (SpriteRenderer old in new[] { sky, mid, far })
            {
                if (old == null) continue;
                old.enabled = false;
                old.sprite = null;
                PrefabUtility.RecordPrefabInstancePropertyModifications(old);
            }
            Canvas canvas = backdrop.Find(BackgroundName)?.GetComponent<Canvas>();
            if (canvas == null) canvas = backdrop.Find(LegacyBackgroundName)?.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = new GameObject(BackgroundName, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(backdrop, false);
            }
            canvas.name = BackgroundName;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = Mathf.Min(50f, camera.farClipPlane - 1f);
            canvas.overrideSorting = true;
            canvas.sortingOrder = -100;

            Image image = canvas.transform.Find("Sky")?.GetComponent<Image>();
            if (image == null) image = canvas.transform.Find("Sky and skyline")?.GetComponent<Image>();
            if (image == null)
            {
                image = new GameObject("Sky", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter))
                    .GetComponent<Image>();
                image.transform.SetParent(canvas.transform, false);
            }
            image.name = "Sky";
            image.sprite = theme.background;
            image.raycastTarget = false;
            var fitter = image.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;

            RawImage skyline = canvas.transform.Find("City skyline")?.GetComponent<RawImage>();
            if (skyline == null)
            {
                skyline = new GameObject("City skyline", typeof(RectTransform), typeof(RawImage), typeof(RooftopSkylineScroll))
                    .GetComponent<RawImage>();
                skyline.transform.SetParent(canvas.transform, false);
            }
            skyline.texture = theme.skyline;
            skyline.color = theme.skylineTint;
            skyline.raycastTarget = false;
            skyline.rectTransform.anchorMin = Vector2.zero;
            skyline.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            skyline.rectTransform.offsetMin = Vector2.zero;
            skyline.rectTransform.offsetMax = Vector2.zero;

            Transform legacyDisc = backdrop.Find("Sun or moon");
            if (legacyDisc != null) legacyDisc.gameObject.SetActive(false);

            foreach (MeshRenderer mesh in run.transform.root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mesh.name == "Sky gradient" && mesh.sharedMaterial != null && mesh.sharedMaterial.name == "Sky Gradient")
                    Object.DestroyImmediate(mesh.gameObject);
            }
            data.FindProperty("comicTheme").objectReferenceValue = theme;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(run);
        }

        private static int StyleFacades(SerializedObject data, RooftopComicTheme theme, int district)
        {
            var art = (RooftopDistrictArt)data.FindProperty("districtArt").objectReferenceValue;
            if (art == null) return 0;

            Tilemap[] facades = art.GetComponentsInChildren<Tilemap>(true)
                .Where(map => !map.TryGetComponent(out TilemapCollider2D _) && map.name == "Window bays and cornices")
                .OrderBy(map => map.transform.position.x).ThenBy(map => map.transform.position.y).ToArray();
            var modules = ModuleNames.Select(name => AssetDatabase.LoadAssetAtPath<Tile>(Art + "Facade " + name + ".asset")).ToArray();
            bool nativeInsets = data.FindProperty("stageIndex").intValue < 3;
            for (int index = 0; index < facades.Length; index++)
            {
                Tilemap map = facades[index];
                map.color = CampaignCityArt.WallTint;
                var renderer = map.GetComponent<TilemapRenderer>();
                renderer.sharedMaterial = theme.sceneryMaterial;
                TileBase[] oldTiles = new TileBase[map.GetUsedTilesCount()];
                int used = map.GetUsedTilesNonAlloc(oldTiles);
                for (int tile = 0; tile < used; tile++)
                {
                    if (!(oldTiles[tile] is Tile source) || source.colliderType != Tile.ColliderType.None || source.sprite == null) continue;
                    if (source.name.StartsWith("Facade ", StringComparison.Ordinal)) continue;
                    int replacement = ModuleFor(source.name, index, district);
                    if (replacement < 0 || Vector2.Distance(source.sprite.bounds.size, modules[replacement].sprite.bounds.size) > 0.03f) continue;
                    map.SwapTile(source, modules[replacement]);
                }
                if (nativeInsets) FillNativeFacade(map);
                if (index % 6 == district % 3 && map.layoutGrid.cellSize.x >= 1.7f)
                    AddStreetFlash(map, renderer.sortingOrder, theme, district, index);
            }
            var equipment = art.transform.Find("Recessed roof equipment");
            if (equipment != null)
            {
                foreach (SpriteRenderer renderer in equipment.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    renderer.color = CampaignCityArt.WallTint;
                    renderer.sharedMaterial = theme.sceneryMaterial;
                }
            }
            MeshRenderer masonry = art.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "Walls fitted to the roof contours");
            if (masonry != null)
            {
                var wall = SharedMaterial(Art + "Terrace Masonry.mat", "Sprites/Default");
                if (wall.mainTexture == null && masonry.sharedMaterial != null) wall.mainTexture = masonry.sharedMaterial.mainTexture;
                wall.color = Color.white;
                EditorUtility.SetDirty(wall);
                masonry.sharedMaterial = wall;
            }
            return facades.Length;
        }

        private static void FillNativeFacade(Tilemap map)
        {
            Vector3 cellSize = map.layoutGrid.cellSize;
            foreach (Vector3Int location in map.cellBounds.allPositionsWithin)
            {
                if (!(map.GetTile(location) is Tile tile) || !tile.name.StartsWith("Facade ", StringComparison.Ordinal)) continue;
                Vector3 bounds = tile.sprite.bounds.size;
                map.SetTransformMatrix(location, Matrix4x4.Scale(new Vector3(cellSize.x / bounds.x, cellSize.y / bounds.y, 1f)));
            }
        }

        private static int ModuleFor(string name, int building, int district)
        {
            switch (name)
            {
                case "Window bay": return (building + district) % 4 == 1 ? 1 : 0;
                case "Service bay": return 2;
                case "Brick bay": return 3;
                case "Capped bay": return 4;
                case "End bay": return 5;
                default: return -1;
            }
        }

        private static void AddStreetFlash(Tilemap map, int order, RooftopComicTheme theme, int district, int index)
        {
            string name = "Comic - Wall marking";
            Transform sign = map.transform.Find(name);
            if (sign == null)
            {
                sign = new GameObject(name).transform;
                sign.SetParent(map.transform, false);
                sign.gameObject.AddComponent<SpriteRenderer>();
            }
            BoundsInt cells = map.cellBounds;
            int column = Mathf.Clamp(cells.xMin + 2 + index % 3, cells.xMin, cells.xMax - 1);
            var cell = new Vector3Int(column, cells.yMax - 2, 0);
            while (cell.y >= cells.yMin && !map.HasTile(cell)) cell.y--;
            if (cell.y < cells.yMin)
            {
                sign.gameObject.SetActive(false);
                return;
            }

            sign.gameObject.SetActive(true);
            sign.position = map.GetCellCenterWorld(cell) + Vector3.down * 0.12f;
            sign.localScale = Vector3.one * (district == 1 || district == 2 ? 0.8f : 1.05f);
            var renderer = sign.GetComponent<SpriteRenderer>();
            renderer.sprite = theme.streetFlash;
            renderer.color = district == 4 ? Hex("97D7E5") : district == 1 ? Hex("FFE3A6") : Color.white;
            renderer.sortingOrder = order + 1;
            renderer.sharedMaterial = theme.sceneryMaterial;
        }

        private static void StyleWorld(SerializedObject data, RooftopComicTheme theme)
        {
            var camera = (Camera)data.FindProperty("routeCamera").objectReferenceValue;
            camera.backgroundColor = theme.skyColor;
            foreach (Light2D light in Object.FindObjectsOfType<Light2D>(true))
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                light.color = Color.white;
                light.intensity = 1f;
            }
            var rider = (RooftopSkater)data.FindProperty("rider").objectReferenceValue;
            foreach (SpriteRenderer sprite in rider.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sprite.sharedMaterial = theme.sceneryMaterial;
                string part = sprite.name.ToLowerInvariant();
                if (part.Contains("shoe")) sprite.color = Hex("FFF3CE");
                if (part == "deck") sprite.color = Hex("FFD856");
                if (part == "shirt" || part.Contains("upper")) sprite.color = Hex("FFF1DF");
                PrefabUtility.RecordPrefabInstancePropertyModifications(sprite);
            }
            SerializedProperty pickups = data.FindProperty("pickups");
            for (int index = 0; index < pickups.arraySize; index++)
            {
                var pickup = pickups.GetArrayElementAtIndex(index).objectReferenceValue as Transform;
                if (pickup != null && pickup.TryGetComponent(out SpriteRenderer renderer))
                {
                    renderer.sharedMaterial = theme.sceneryMaterial;
                    renderer.color = Hex("FFE286");
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureHomeMenu(SerializedObject data, RectTransform menu)
        {
            var buttons = AssetDatabase.LoadAllAssetsAtPath(HomeButtons).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            var title = (RectTransform)data.FindProperty("titleArtwork").objectReferenceValue;
            var menuStack = (RectTransform)data.FindProperty("menuStack").objectReferenceValue;
            var tagline = title.Find("Tagline").GetComponent<Text>();
            const float left = 140f;

            menuStack.SetParent(menu, false);
            foreach (string old in new[] { "Canva menu panel", "Foreground base", "Canva foreground railing" })
            {
                Transform obsolete = menu.Find(old);
                if (obsolete != null) Object.DestroyImmediate(obsolete.gameObject);
            }
            data.FindProperty("foregroundBase").objectReferenceValue = null;
            data.ApplyModifiedPropertiesWithoutUndo();

            PlaceHomeItem(title, new Vector2(left, -144f), new Vector2(620f, 193f));
            Transform oldTitle = title.Find("Canva title artwork");
            if (oldTitle != null) Object.DestroyImmediate(oldTitle.gameObject);
            var titleLabel = title.Find("Game title")?.GetComponent<Text>();
            if (titleLabel == null)
            {
                titleLabel = new GameObject("Game title", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                titleLabel.transform.SetParent(title, false);
            }
            titleLabel.font = tagline.font;
            titleLabel.text = "禁忌力学";
            titleLabel.raycastTarget = false;
            RooftopComicUi.PlaceText(titleLabel, new Vector2(-5f, 5f), new Vector2(620f, 128f), 110, RooftopComicUi.Paper);
            titleLabel.resizeTextForBestFit = false;
            titleLabel.verticalOverflow = VerticalWrapMode.Overflow;
            var rule = RooftopComicUi.Decoration(title, "Title rule", Hex("F07A60"));
            PlaceHomeItem(rule.rectTransform, new Vector2(1f, -133f), new Vector2(82f, 5f));
            RooftopComicUi.PlaceText(tagline, new Vector2(0f, -151f), new Vector2(530f, 41f), 31, Hex("E5DCC3"));
            tagline.text = "都市屋顶 · 极限滑板";
            tagline.fontStyle = FontStyle.Normal;

            PlaceHomeItem(menuStack, new Vector2(left, -378f), new Vector2(510f, 496f));
            var stack = menuStack.GetComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset();
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = false;
            stack.childForceExpandHeight = false;
            stack.childAlignment = TextAnchor.UpperLeft;
            stack.spacing = 15f;
            ConfigureHomeButton(data, "startButton", buttons["Level Select"], true);
            ConfigureHomeButton(data, "levelsButton", buttons["Workshop"], false);
            ConfigureHomeButton(data, "settingsButton", buttons["Settings"], false);
            ConfigureHomeButton(data, "exitButton", buttons["Quit"], false);
            LayoutRebuilder.ForceRebuildLayoutImmediate(menuStack);
        }

        private static void ConfigureHomeButton(SerializedObject data, string field, Sprite artwork, bool primary)
        {
            var button = (Button)data.FindProperty(field).objectReferenceValue;
            RooftopComicUi.Flat(button.image, primary ? new Color32(49, 100, 102, 247) : new Color32(18, 41, 53, 215));
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex("FBF2AE");
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Hex("ACCCD4");
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            if (!button.TryGetComponent(out LayoutElement layout)) layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 510f;
            layout.flexibleWidth = 0f;
            layout.preferredHeight = primary ? 112f : 94f;
            layout.flexibleHeight = 0f;

            Text label = button.GetComponentInChildren<Text>(true);
            RooftopComicUi.PlaceText(label, new Vector2(258f, 0f), new Vector2(238f, layout.preferredHeight),
                primary ? 40 : 33, RooftopComicUi.Paper);
            var rect = (RectTransform)button.transform;
            rect.localScale = Vector3.one;
            var icon = RooftopComicUi.Decoration(rect, "Menu artwork", Color.white);
            icon.sprite = artwork;
            icon.preserveAspect = true;
            float artworkHeight = 234f * artwork.rect.height / artwork.rect.width;
            float artworkTop = (layout.preferredHeight - artworkHeight) * -0.5f;
            PlaceHomeItem(icon.rectTransform, new Vector2(10f, artworkTop), new Vector2(234f, artworkHeight));
            Transform stripe = button.transform.Find("Signal stripe");
            if (stripe != null) Object.DestroyImmediate(stripe.gameObject);
        }

        private static void PlaceHomeItem(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.up;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private static void MakeHomeArt()
        {
            const string homeArt = "Assets/StreetSkate/Art/Home/";
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(homeArt + "Hero.png"));
            const int width = 142;
            const int height = 134;
            Color[] hero = source.GetPixels(249, source.height - height, width, height);
            var cut = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var outline = (Color[])hero.Clone();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int slot = y * width + x;
                if (hero[slot].a > 0.08f)
                {
                    Color value = hero[slot];
                    outline[slot] = new Color(value.r * 1.18f, value.g * 1.16f, value.b * 1.19f, value.a);
                    continue;
                }
                bool edge = false;
                for (int dy = -2; dy <= 2 && !edge; dy++)
                for (int dx = -2; dx <= 2 && !edge; dx++)
                {
                    int sampleX = x + dx;
                    int sampleY = y + dy;
                    edge = sampleX >= 0 && sampleX < width && sampleY >= 0 && sampleY < height &&
                        hero[sampleY * width + sampleX].a > 0.5f;
                }
                if (edge) outline[slot] = Hex("FFF0CD");
            }
            cut.SetPixels(outline);
            File.WriteAllBytes(Art + "Home Skater.png", cut.EncodeToPNG());
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(cut);
        }

        private static string[] StagePaths() => CampaignStageAssets.Paths();

        private static string RequireCleanEditor()
        {
            Scene current = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || current.isDirty || string.IsNullOrEmpty(current.path))
                throw new InvalidOperationException("The active scene must be saved and outside Play Mode.");
            return current.path;
        }

        private static void Capture(Camera camera, string path, int width, int height)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
        }

        private static void ConfigureImage(string path, bool repeat = false, bool plate = false)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing comic asset: " + path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spriteBorder = plate ? new Vector4(11f, 11f, 11f, 11f) : Vector4.zero;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (repeat) importer.wrapModeU = TextureWrapMode.Repeat;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = path.EndsWith("Home Poster.png") || path.EndsWith("Static Background.png")
                ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = path.EndsWith("Home Poster.png") ? 2048 : 1024;
            if (path.EndsWith("/Home Skater.png", StringComparison.Ordinal) ||
                path.EndsWith("/Cut Plate.png", StringComparison.Ordinal))
                CampaignWebTextures.SetFormat(importer, TextureImporterFormat.ASTC_4x4);
            importer.SaveAndReimport();
        }

        private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        private static void ConfigureSkylineTexture(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing skyline texture: " + path);

            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static Material SharedMaterial(string path, string shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
