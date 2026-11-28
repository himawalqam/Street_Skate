using UnityEngine;

namespace StreetSkate
{
    public sealed class FallingObjectHazard : ProjectileHazard
    {
        public enum Prop { AirConditioner, Flowerpot, Bucket, Billboard }

        [SerializeField] private Prop prop;
        [SerializeField] private Sprite[] props;
        [SerializeField, Min(1f)] private float dropHeight = 5.8f;
        [SerializeField, Min(0.1f)] private Vector2 objectSize = new Vector2(1.15f, 1f);
        [SerializeField, Min(0f)] private float acceleration = 14f;

        protected override string HitLabel => "被高空坠物击中";
        protected override Vector2 LaunchPoint => TargetPoint + Vector2.up * dropHeight;
        protected override Vector2 TargetPoint => Origin + Vector2.up * (objectSize.y * 0.5f);
        protected override Vector2 HitSize => objectSize;
        protected override Sprite ProjectileSprite => props != null && (int)prop < props.Length ? props[(int)prop] : null;
        protected override float Travel(float time, float length) => base.Travel(time, length) + 0.5f * acceleration * time * time;
    }
}
