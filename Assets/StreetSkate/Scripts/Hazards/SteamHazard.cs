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

        protected override string HitLabel => "被高压蒸汽喷中";
        protected override Vector2 AttackDirection => Vector2.up;
        protected override Vector2 WarningSource => Origin;
        protected override Rect DangerArea(int index) => new Rect(Origin - Vector2.right * (width * 0.5f), new Vector2(width, Mathf.Min(height, jetSpeed * ActiveTime)));

        private float previousHeight;

        protected override void BeginAttack()
        {
            previousHeight = 0f;
            plume.transform.position = Origin;
            var particles = plume.main;
            particles.startSpeed = jetSpeed;
            particles.startLifetime = height / jetSpeed;
            var shape = plume.shape;
            shape.scale = new Vector3(width * 0.53f, 0.05f, 1f);
            plume.Play();
        }

        protected override void TickAttack(float elapsed)
        {
            float reached = Mathf.Min(height, jetSpeed * elapsed);
            if (reached <= 0f) return;

            Rect area = new Rect(Origin - Vector2.right * (width * 0.5f), new Vector2(width, reached));
            hitZone.transform.position = area.center;
            hitZone.size = area.size;
            hitZone.enabled = true;
            Vector2 previous = Origin + Vector2.up * (previousHeight * 0.5f);
            CheckExpandingHit(previous, area.center, new Vector2(width, previousHeight), area.size);
            HazardWarning.SetSpriteRect(core, area);
            core.enabled = true;
            previousHeight = reached;
        }

        protected override void PauseAttackEffects(bool value)
        {
            if (State != AttackState.Active) return;
            if (value) plume.Pause();
            else plume.Play();
        }

        protected override void EndAttack()
        {
            hitZone.enabled = false;
            core.enabled = false;
            plume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
