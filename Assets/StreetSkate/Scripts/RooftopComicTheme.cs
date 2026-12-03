using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopComicTheme : ScriptableObject
    {
        public string district;
        public Color skyColor;
        public Color shadow;
        public Color accent;
        public Color[] walls;
        public Sprite background;
        public Texture2D skyline;
        public Color skylineTint = Color.white;
        public Sprite streetFlash;
        public Material sceneryMaterial;
    }
}
