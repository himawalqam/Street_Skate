using UnityEngine;
using UnityEngine.Pool;

namespace StreetSkate
{
    public abstract class ProjectileHazard : HazardBase
    {
        [Header("Projectile")]
        [SerializeField] private SpriteRenderer projectilePrefab;
        [SerializeField] private Material motionMaterial;
        [SerializeField, Min(0.1f)] private float speed = 20f;
        [SerializeField] private float rotationSpeed = 720f;

        private static ObjectPool<SpriteRenderer> pool;
        private static SpriteRenderer poolTemplate;
        private SpriteRenderer projectile;
        private TrailRenderer trail;
        private Vector2 previous;
        private Vector2 start;
        private Vector2 end;
        private Vector2 size;
        private Vector2 spriteOffset;
        private bool reachedTarget;

        protected float ProjectileSpeed => speed;
        protected float RotationSpeed => rotationSpeed;
        /// <summary>瞬时伤害尺寸：可按飞行中的实际姿态调整，绝不使用整段轨迹包围盒。</summary>
        protected virtual Vector2 HitSizeAt(float elapsed) => size;
        protected abstract Vector2 LaunchPoint { get; }
        protected abstract Vector2 TargetPoint { get; }
        protected abstract Vector2 HitSize { get; }
        protected abstract Sprite ProjectileSprite { get; }

        protected override Vector2 WarningSource => LaunchPoint;
        protected override Vector2 AttackDirection => (TargetPoint - LaunchPoint).normalized;
        protected virtual float Travel(float time, float length) => time * speed;
        protected virtual Vector2 VisualSize => HitSize;
        protected virtual Color TrailTint => new Color(1f, 0.48f, 0.25f, 0.72f);

        protected sealed override Rect DangerArea(int index)
        {
            Vector2 path = TargetPoint - LaunchPoint;
            float length = path.magnitude;
            float distance = Mathf.Min(length, Travel(ActiveTime, length));
            return SweptArea(LaunchPoint, LaunchPoint + path.normalized * distance, VisualSize);
        }

        protected override void BeginAttack()
        {
            start = LaunchPoint;
            end = TargetPoint;
            size = HitSize;
            previous = start;
            reachedTarget = false;
            if (projectilePrefab == null || ProjectileSprite == null) return;

            if (pool == null || poolTemplate != projectilePrefab)
            {
                pool?.Clear();
                poolTemplate = projectilePrefab;
                pool = new ObjectPool<SpriteRenderer>(CreateProjectile, null, ResetProjectile,
                    sprite => { if (sprite != null) Destroy(sprite.gameObject); }, true, 2, 6);
            }

            rentedFrom = pool;
            projectile = rentedFrom.Get();
            projectile.sprite = ProjectileSprite;
            HazardWarning.SetSpriteRect(projectile, new Rect(start - VisualSize * 0.5f, VisualSize));
            spriteOffset = Vector2.Scale(projectile.sprite.bounds.center, projectile.transform.localScale);
            projectile.transform.position = start - spriteOffset;
            projectile.gameObject.SetActive(true);
            if (motionMaterial == null) return;

            if (!projectile.TryGetComponent(out trail)) trail = projectile.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = motionMaterial;
            trail.sortingOrder = projectile.sortingOrder - 1;
            trail.time = 0.15f;
            trail.minVertexDistance = 0.36f;
            trail.startWidth = 0.22f;
            trail.endWidth = 0.025f;
            trail.startColor = TrailTint;
            trail.endColor = Color.clear;
            trail.Clear();
            trail.emitting = true;
        }

        private ObjectPool<SpriteRenderer> rentedFrom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPool()
        {
            pool?.Clear();
            pool = null;
            poolTemplate = null;
        }

        private static SpriteRenderer CreateProjectile()
        {
            SpriteRenderer instance = Instantiate(poolTemplate);
            DontDestroyOnLoad(instance.gameObject);
            return instance;
        }

        private static void ResetProjectile(SpriteRenderer sprite)
        {
            sprite.gameObject.SetActive(false);
            sprite.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            sprite.transform.localScale = Vector3.one;
            sprite.sprite = null;
        }

        protected override void TickAttack(float elapsed)
        {
            if (reachedTarget) return;

            Vector2 path = end - start;
            float length = path.magnitude;
            float distance = Travel(elapsed, length);
            Vector2 position = start + path.normalized * Mathf.Min(distance, length);
            CheckHit(previous, position, HitSizeAt(elapsed));
            previous = position;
            if (projectile != null)
            {
                Quaternion rotation = Quaternion.Euler(0f, 0f, rotationSpeed * elapsed);
                projectile.transform.SetPositionAndRotation((Vector3)position - rotation * (Vector3)spriteOffset, rotation);
            }
            if (distance < length) return;

            reachedTarget = true;
            OnReachedTarget(position);
            ReleaseProjectile();
        }

        protected virtual void OnReachedTarget(Vector2 point) { }

        protected override void EndAttack() => ReleaseProjectile();

        private void ReleaseProjectile()
        {
            if (projectile == null) return;

            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
                trail = null;
            }
            if (rentedFrom == pool) rentedFrom.Release(projectile);
            else Destroy(projectile.gameObject);
            projectile = null;
            rentedFrom = null;
        }

#if UNITY_EDITOR
        public override Rect DebugDamageArea
        {
            get
            {
                Vector2 hit = HitSize;
                Vector2 point = LaunchPoint;
                return new Rect(point - hit * 0.5f, hit);
            }
        }
#endif

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.DrawLine(LaunchPoint, TargetPoint);
            Gizmos.DrawWireSphere(LaunchPoint, 0.17f);
            Gizmos.DrawWireSphere(TargetPoint, 0.13f);
        }
    }
}
