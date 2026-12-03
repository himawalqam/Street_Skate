using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal static class CampaignRouteArt
    {
        private const string Atlas = "Assets/StreetSkate/Art/Campaign Route Art.png";
        private const string Branch = "High and low route sign";
        private const int SignOrder = 0;

        public static void Decorate(Transform root, IReadOnlyList<Vector2> branches, Func<float, float, float> deckHeightAt)
        {
            Sprite sign = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().Single(sprite => sprite.name == Branch);
            Transform art = CreateChild(root, "Route art", Vector2.zero);
            foreach (Vector2 branch in branches)
            {
                Vector2 point = DeckAnchor(branch, -3f, -0.08f, deckHeightAt);
                Place(art, sign, point, 1f, SignOrder);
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
    }
}
