using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopWorkshopCatalog : ScriptableObject
    {
        internal enum Effect
        {
            None, Speed, Jump, RailSupport, Acceleration, CoastDrag,
            AirControl, Rebound, CrouchRecovery, SwingControl, JumpBuffer
        }

        [Serializable]
        internal sealed class SpriteSwap
        {
            [SerializeField] private Sprite original;
            [SerializeField] private Sprite replacement;

            internal Sprite Original => original;
            internal Sprite Replacement => replacement;
        }

        [Serializable]
        internal sealed class Item
        {
            [SerializeField] private string id;
            [SerializeField] private string title;
            [SerializeField, TextArea] private string description;
            [SerializeField] private bool unlockedByDefault;
            [SerializeField] private Effect effect;
            [SerializeField, Range(0.1f, 2f)] private float multiplier = 1f;
            [SerializeField] private SpriteSwap[] appearance;

            internal string Id => id;
            internal string Title => title;
            internal string Description => description;
            internal bool UnlockedByDefault => unlockedByDefault;

            internal float Multiplier(Effect stat) => effect == stat ? multiplier : 1f;

            internal Sprite ResolveSprite(Sprite original)
            {
                if (appearance == null) return original;

                foreach (SpriteSwap swap in appearance)
                {
                    if (swap.Original == original && swap.Replacement != null) return swap.Replacement;
                }

                return original;
            }

            internal string EffectLabel
            {
                get
                {
                    string label = effect switch
                    {
                        Effect.Speed => "最高移动速度",
                        Effect.Jump => "跳跃力度",
                        Effect.RailSupport => "磨行接触容差",
                        Effect.Acceleration => "移动加速度",
                        Effect.CoastDrag => "被动滑行阻力",
                        Effect.AirControl => "空中水平控制",
                        Effect.Rebound => "落地二次弹跳高度",
                        Effect.CrouchRecovery => "低姿态恢复宽限",
                        Effect.SwingControl => "挂钩摆荡控制",
                        Effect.JumpBuffer => "跳跃输入缓冲",
                        _ => null
                    };
                    if (label == null) return "基础属性 · 100%";

                    float percent = (multiplier - 1f) * 100f;
                    return $"{label} {percent:+0;-0;0}%";
                }
            }
        }

        [Serializable]
        internal sealed class PreviewPart
        {
            [SerializeField] private Sprite sprite;
            [SerializeField] private Vector2 position;
            [SerializeField] private Vector2 scale;
            [SerializeField] private float angle;
            [SerializeField] private Color color = Color.white;

            internal Sprite Sprite => sprite;
            internal Vector2 Position => position;
            internal Vector2 Scale => scale;
            internal float Angle => angle;
            internal Color Color => color;
        }

        [SerializeField] private Item[] riders;
        [SerializeField] private Item[] decks;
        [SerializeField] private PreviewPart[] preview;

        internal Item[] Riders => riders;
        internal Item[] Decks => decks;
        internal PreviewPart[] Preview => preview;

        internal static RooftopWorkshopCatalog Load() => Resources.Load<RooftopWorkshopCatalog>("Skate Workshop");
    }
}
