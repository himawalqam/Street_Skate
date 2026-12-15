using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace StreetSkate
{
    [DisallowMultipleComponent]
    public sealed class RooftopFacadeTiles : MonoBehaviour
    {
        [Serializable]
        public struct TileAppearance
        {
            public Tile tile;
            public Matrix4x4 transform;
        }

        [Serializable]
        public sealed class Facade
        {
            public Tilemap map;
            public BoundsInt bounds;
            public TileAppearance[] palette;
            public byte[] cells;

            public void Restore()
            {
                // Facade cells already carry vertex colours. Vary the masonry and recess
                // upper floors without extra tiles, renderers or per-frame work.
                int block = Mathf.Abs(Mathf.RoundToInt(map.transform.position.x * 3f)) % 4;
                Color32 wall = block switch
                {
                    1 => new Color32(220, 240, 255, 255),
                    2 => new Color32(255, 222, 204, 255),
                    3 => new Color32(192, 217, 241, 255),
                    _ => new Color32(255, 255, 255, 255)
                };
                Color recess = (Color)wall * new Color(0.79f, 0.86f, 0.94f, 1f);
                int count = 0;
                foreach (byte cell in cells)
                {
                    if (cell != 0) count++;
                }

                var changes = new TileChangeData[count];
                int cellIndex = 0;
                int changeIndex = 0;
                foreach (Vector3Int position in bounds.allPositionsWithin)
                {
                    byte cell = cells[cellIndex++];
                    if (cell == 0) continue;

                    TileAppearance appearance = palette[cell - 1];
                    bool shaded = ((position.x + block) % 5 == 0 || position.y == bounds.yMax - 1);
                    changes[changeIndex++] = new TileChangeData(position, appearance.tile,
                        shaded ? recess : (Color)wall, appearance.transform);
                }

                map.SetTiles(changes, ignoreLockFlags: true);
                map.origin = bounds.position;
                map.size = bounds.size;
            }
        }

        [SerializeField, HideInInspector] private Facade[] facades;

        public Facade[] Facades => facades;

#if UNITY_EDITOR
        public void SetFacades(Facade[] value) => facades = value;
#endif
    }
}
