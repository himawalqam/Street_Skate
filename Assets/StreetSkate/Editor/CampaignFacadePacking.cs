using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace StreetSkate.Editor
{
    internal static class CampaignFacadePacking
    {
        private const string RestoreMenu = "Street Skate/Facades/Restore Tiles for Editing";
        private const string PackMenu = "Street Skate/Facades/Pack Tiles for Saving";

        [MenuItem(RestoreMenu, true)]
        private static bool CanRestoreTiles() => ActiveStagePrefab()?.GetComponent<RooftopFacadeTiles>() != null;

        [MenuItem(RestoreMenu)]
        private static void RestoreTilesForEditing()
        {
            RooftopFacadeTiles packed = ActiveStagePrefab()?.GetComponent<RooftopFacadeTiles>();
            if (packed == null) return;

            const string undo = "Restore facade tiles";
            Undo.SetCurrentGroupName(undo);
            foreach (RooftopFacadeTiles.Facade facade in packed.Facades)
            {
                Undo.RegisterCompleteObjectUndo(facade.map, undo);
                facade.Restore();
            }
            Undo.DestroyObjectImmediate(packed);
        }

        [MenuItem(PackMenu, true)]
        private static bool CanPackTiles()
        {
            GameObject stage = ActiveStagePrefab();
            return stage != null && !stage.TryGetComponent(out RooftopFacadeTiles _);
        }

        [MenuItem(PackMenu)]
        private static void PackTilesForSaving()
        {
            GameObject stage = ActiveStagePrefab();
            if (stage == null) return;

            Undo.SetCurrentGroupName("Pack facade tiles");
            Pack(stage, recordUndo: true);
        }

        private static GameObject ActiveStagePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;

            PrefabStage prefab = PrefabStageUtility.GetCurrentPrefabStage();
            return prefab != null && prefab.assetPath == CampaignStageAssets.PathFor(prefab.prefabContentsRoot.name)
                ? prefab.prefabContentsRoot : null;
        }

        internal static void Restore(GameObject stage)
        {
            if (!stage.TryGetComponent(out RooftopFacadeTiles packed)) return;

            foreach (RooftopFacadeTiles.Facade facade in packed.Facades)
                facade.Restore();
            Object.DestroyImmediate(packed);
        }

        internal static int Pack(GameObject stage, bool recordUndo = false)
        {
            if (stage.TryGetComponent(out RooftopFacadeTiles existing)) return existing.Facades.Length;

            var facades = new List<RooftopFacadeTiles.Facade>();
            foreach (Tilemap map in stage.GetComponentsInChildren<Tilemap>(true))
            {
                if (map.name != "Window bays and cornices" || map.GetComponents<Component>().Length != 3 ||
                    !map.TryGetComponent(out TilemapRenderer _))
                    continue;

                RooftopFacadeTiles.Facade facade = Capture(map);
                if (facade == null) continue;

                if (recordUndo) Undo.RegisterCompleteObjectUndo(map, "Pack facade tiles");
                map.ClearAllTiles();
                facades.Add(facade);
            }

            if (facades.Count > 0)
            {
                RooftopFacadeTiles packed = recordUndo
                    ? Undo.AddComponent<RooftopFacadeTiles>(stage) : stage.AddComponent<RooftopFacadeTiles>();
                if (recordUndo) Undo.RegisterCompleteObjectUndo(packed, "Pack facade tiles");
                packed.SetFacades(facades.ToArray());
            }
            return facades.Count;
        }

        private static RooftopFacadeTiles.Facade Capture(Tilemap map)
        {
            BoundsInt bounds = map.cellBounds;
            long volume = (long)bounds.size.x * bounds.size.y * bounds.size.z;
            if (volume < 24 || volume > 4096) return null;

            var cells = new byte[(int)volume];
            var palette = new List<RooftopFacadeTiles.TileAppearance>();
            var indices = new Dictionary<(Tile, Matrix4x4), byte>();
            int cell = 0;
            int used = 0;
            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                TileBase source = map.GetTile(position);
                if (source == null)
                {
                    cell++;
                    continue;
                }

                if (!(source is Tile tile) || tile.GetType() != typeof(Tile) || tile.colliderType != Tile.ColliderType.None ||
                    tile.gameObject != null || map.GetTileFlags(position) != tile.flags ||
                    !map.GetColor(position).Equals(Color.white))
                    return null;

                Matrix4x4 transform = map.GetTransformMatrix(position);
                if (!indices.TryGetValue((tile, transform), out byte paletteIndex))
                {
                    if (palette.Count == byte.MaxValue) return null;

                    palette.Add(new RooftopFacadeTiles.TileAppearance { tile = tile, transform = transform });
                    paletteIndex = (byte)palette.Count;
                    indices.Add((tile, transform), paletteIndex);
                }
                cells[cell++] = paletteIndex;
                used++;
            }

            // Unity stores a full tile record per occupied cell. Leave sparse or tiny maps alone.
            if (used * 24 <= cells.Length + palette.Count * 80 + 64) return null;
            return new RooftopFacadeTiles.Facade { map = map, bounds = bounds, palette = palette.ToArray(), cells = cells };
        }
    }
}
