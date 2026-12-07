using UnityEngine;

namespace StreetSkate
{
    public sealed class SteamHazard : HazardBase
    {
        [SerializeField, Min(0.2f)] private float width = 1.08f;
        [SerializeField, Min(0.5f)] private float height = 3.5f;
        [SerializeField, Min(1f)] private float jetSpeed = 18f;
        [SerializeField] private BoxCollider2D hitZone;
        [SerializeField] private SpriteRenderer core;
        [SerializeField] private ParticleSystem plume;
        [SerializeField] private HazardParticleEffect plumeEffect;

        private float Width => width * AttackScale;
        // 可见核心区域保持放大，实际伤害宽度取其 70%。
        private float HitWidth => Width * 0.70f;
        private float Height => height * AttackScale;
        private float JetSpeed => jetSpeed * AttackScale;
        protected override string HitLabel => "被高压蒸汽喷中";
        protected override Vector2 AttackDirection => Vector2.up;
        protected override Vector2 WarningSource => Origin;
        protected override Rect DangerArea(int index) => new Rect(Origin - Vector2.right * (Width * 0.5f), new Vector2(Width, Mathf.Min(Height, JetSpeed * ActiveTime)));

        private float previousHeight;
        private ParticleSystem.MinMaxCurve fullEmission;
        private bool emissionCached;

        protected override void BeginWarning()
        {
            if (plume == null && plumeEffect != null) plume = plumeEffect.GetInstance();
            if (plume == null) return;

            var emission = plume.emission;
            if (!emissionCached)
            {
                fullEmission = emission.rateOverTime;
                emissionCached = true;
            }
            plume.transform.position = Origin;
            var particles = plume.main;
            particles.startSpeed = 1.55f;
            particles.startLifetime = 0.33f;
            emission.rateOverTime = 9f;
            plume.Play();
        }

        protected override void TickWarning(float progress)
        {
            if (plume == null) return;

            var emission = plume.emission;
            emission.rateOverTime = Mathf.Lerp(7f, 22f, progress);
        }

        protected override void BeginAttack()
        {
            previousHeight = 0f;
            if (plume == null) return;

            plume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            plume.transform.position = Origin;
            var particles = plume.main;
            particles.startSpeed = JetSpeed;
            particles.startLifetime = Height / JetSpeed;
            var shape = plume.shape;
            shape.scale = new Vector3(Width * 0.53f, 0.05f, 1f);
            var emission = plume.emission;
            emission.rateOverTime = fullEmission;
            plume.Play();
        }

#if UNITY_EDITOR
        public override Rect DebugDamageArea
        {
            get
            {
                float reached = Mathf.Min(Height, JetSpeed * ActiveTime);
                return new Rect(Origin - Vector2.right * (HitWidth * 0.5f), new Vector2(HitWidth, reached));
            }
        }
#endif

        protected override void TickAttack(float elapsed)
        {
            float reached = Mathf.Min(Height, JetSpeed * elapsed);
            if (reached <= 0f) return;

            // 视觉/发光仍用完整 Width；伤害高度严格跟随当前喷射高度 reached。
            Rect area = new Rect(Origin - Vector2.right * (Width * 0.5f), new Vector2(Width, reached));
            hitZone.transform.position = area.center;
            hitZone.size = new Vector2(HitWidth, reached);
            hitZone.enabled = true;
            Vector2 previous = Origin + Vector2.up * (previousHeight * 0.5f);
            CheckExpandingHit(previous, area.center, new Vector2(HitWidth, previousHeight),
                new Vector2(HitWidth, reached));
            HazardWarning.SetSpriteRect(core, area);
            core.color = new Color(1f, 1f, 1f, 0.74f + Mathf.Sin(elapsed * 29f) * 0.15f);
            core.enabled = true;
            previousHeight = reached;
        }

        protected override void PauseAttackEffects(bool value)
        {
            if (plume == null) return;

            if (value && plume.isPlaying) plume.Pause();
            else if (!value && plume.isPaused) plume.Play();
        }

        protected override void EndAttack()
        {
            hitZone.enabled = false;
            core.enabled = false;
            if (plume != null) plume.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        protected override void ClearResidualEffects()
        {
            if (plume != null) plume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
