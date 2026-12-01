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
        [SerializeField] private Material impactMaterial;

        private bool hasRoute;
        private Vector2 launch;
        private Vector2 target;
        private ParticleSystem impact;

        protected override string HitLabel => "被高空坠物击中";
        protected override Vector2 LaunchPoint => hasRoute ? launch : TargetPoint + Vector2.up * dropHeight;
        protected override Vector2 TargetPoint => hasRoute ? target : Origin + Vector2.up * (VisualSize.y * 0.5f);
        // 伤害只覆盖坠落物主体；灰尘、拖尾、阴影、落地粒子均不参与判定。
        protected override Vector2 HitSize => VisualSize * 0.82f;
        protected override Vector2 VisualSize => objectSize * AttackScale;
        protected override Sprite ProjectileSprite => props != null && (int)prop < props.Length ? props[(int)prop] : null;
        protected override Color TrailTint => new Color(0.93f, 0.82f, 0.65f, 0.72f);
        protected override float Travel(float time, float length) => base.Travel(time, length) + 0.5f * acceleration * time * time;

        protected override float ActiveTime
        {
            get
            {
                float height = LaunchPoint.y - TargetPoint.y;
                return Mathf.Max(base.ActiveTime, FallTime(height)) + 0.1f;
            }
        }

        private float FallTime(float height) => 2f * height /
            (ProjectileSpeed + Mathf.Sqrt(ProjectileSpeed * ProjectileSpeed + 2f * acceleration * height));

        protected override bool PrepareAttack(HazardTrigger owner, int index)
        {
            hasRoute = false;
            RooftopRun run = owner.Run;
            float speed = Mathf.Max(0f, run.HazardHorizontalSpeed);
            float offset = (index & 1) == 0 ? 0.24f : -0.16f;
            float predictedHeight = Mathf.Max(dropHeight, run.HazardView.yMax - run.HazardPosition.y);
            float encounter = run.HazardPosition.x + Mathf.Max(3f, speed * (WarningTime + FallTime(predictedHeight) + offset));
            if (!owner.TryFindProjectileRoof(encounter, out Vector2 roof)) return false;

            target = roof + Vector2.up * (VisualSize.y * 0.5f);
            launch = new Vector2(roof.x, Mathf.Max(target.y + dropHeight, run.HazardView.yMax + VisualSize.y));
            hasRoute = true;
            return true;
        }

        protected override void OnReachedTarget(Vector2 point)
        {
            if (impactMaterial == null) return;

            if (impact == null)
            {
                var effect = new GameObject("Rooftop impact dust");
                effect.SetActive(false);
                effect.transform.SetParent(transform, false);
                impact = effect.AddComponent<ParticleSystem>();
                var main = impact.main;
                main.playOnAwake = false;
                main.loop = false;
                main.maxParticles = 40;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = 0.45f;
                var emission = impact.emission;
                emission.enabled = false;
                var particles = effect.GetComponent<ParticleSystemRenderer>();
                particles.sharedMaterial = impactMaterial;
                particles.sortingOrder = 18;
                effect.SetActive(true);
            }

            Vector2 floor = point - Vector2.up * VisualSize.y * 0.5f;
            impact.Play();
            for (int i = 0; i < 22; i++)
            {
                float fan = Mathf.Lerp(-1f, 1f, i / 21f);
                bool debris = i % 3 == 0;
                var particle = new ParticleSystem.EmitParams
                {
                    position = floor + new Vector2(fan * 0.2f, 0.07f),
                    velocity = new Vector2(fan * (debris ? 6f : 4.8f), debris ? 2.8f + Mathf.Abs(fan) : 0.35f + Mathf.Abs(fan)),
                    startSize = debris ? 0.13f : 0.48f,
                    startLifetime = debris ? 0.58f : 0.39f + Mathf.Abs(fan) * 0.11f,
                    startColor = debris ? new Color(0.65f, 0.40f, 0.29f) : new Color(0.93f, 0.76f, 0.59f, 0.48f)
                };
                impact.Emit(particle, 1);
            }
        }

        protected override void PauseAttackEffects(bool value)
        {
            if (impact == null) return;
            if (value && impact.isPlaying) impact.Pause();
            else if (!value && impact.isPaused) impact.Play();
        }

        protected override void ClearResidualEffects()
        {
            if (impact != null) impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
