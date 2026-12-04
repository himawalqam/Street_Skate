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
                    changes[changeIndex++] = new TileChangeData(position, appearance.tile, Color.white, appearance.transform);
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
