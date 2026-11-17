using System;
using UnityEngine;

namespace StreetSkate
{
    public enum RooftopSurface { Dry, Water, Ice }

    public sealed class RooftopDistrictArt : MonoBehaviour
    {
        internal const string ArtFolder = "Rooftop District/";

        [Serializable]
        public struct SurfaceZone
        {
            [SerializeField] private Vector2 center;
            [SerializeField] private float width;
            [SerializeField] private RooftopSurface surface;

            public SurfaceZone(Vector2 center, float width, RooftopSurface surface)
            {
                this.center = center;
                this.width = width;
                this.surface = surface;
            }

            internal RooftopSurface At(Vector2 board)
            {
                return Mathf.Abs(board.x - center.x) <= width * 0.5f &&
                    Mathf.Abs(board.y - center.y) <= 0.28f ? surface : RooftopSurface.Dry;
            }
        }

        [SerializeField] private SurfaceZone[] zones = Array.Empty<SurfaceZone>();

        public void SetZones(SurfaceZone[] authoredZones)
        {
            zones = authoredZones;
        }

        internal RooftopSurface SurfaceAt(Vector2 board)
        {
            foreach (SurfaceZone zone in zones)
            {
                RooftopSurface surface = zone.At(board);
                if (surface != RooftopSurface.Dry) return surface;
            }

            return RooftopSurface.Dry;
        }
    }
}
