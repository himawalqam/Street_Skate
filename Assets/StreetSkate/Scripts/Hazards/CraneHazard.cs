using UnityEngine;

namespace StreetSkate
{
    public sealed class CraneHazard : HazardBase
    {
        [SerializeField, Min(0.2f)] private float travel = 6f;
        [SerializeField, Min(0.1f)] private Vector2 loadSize = new Vector2(2.3f, 1.15f);
        [SerializeField, Min(0.5f)] private float cableHeight = 4.5f;
        [SerializeField] private bool swingLeft = true;
        [SerializeField] private SpriteRenderer load;
        [SerializeField] private Transform hoist;
        [SerializeField] private LineRenderer cable;
        [SerializeField] private BoxCollider2D hitZone;

        private Vector2 previous;

        private Vector2 LoadStart => Origin - AttackDirection * (travel * 0.5f);
        private Vector2 LoadEnd => Origin + AttackDirection * (travel * 0.5f);
        protected override string HitLabel => "被起重机吊载扫中";
        protected override Vector2 AttackDirection => swingLeft ? Vector2.left : Vector2.right;
        protected override Vector2 WarningSource => LoadStart;
        protected override Rect DangerArea(int index) => SweptArea(LoadStart, LoadEnd, loadSize);

        protected override void BeginWarning()
        {
            HazardWarning.SetSpriteRect(load, new Rect(LoadStart - loadSize * 0.5f, loadSize));
            load.enabled = true;
            cable.enabled = true;
            if (hoist != null)
            {
                hoist.position = Origin + Vector2.up * cableHeight;
                hoist.gameObject.SetActive(true);
            }
            TickWarning(0f);
        }

        protected override void TickWarning(float progress)
        {
            float twitch = Mathf.Sin(progress * Mathf.PI * 8f) * 0.14f * progress;
            Pose(LoadStart + Vector2.up * twitch);
        }

        protected override void BeginAttack()
        {
            hitZone.size = loadSize;
            hitZone.enabled = true;
            previous = LoadStart;
        }

        protected override void TickAttack(float elapsed)
        {
            float phase = elapsed / ActiveTime;
            float sway = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI);
            Vector2 position = Vector2.Lerp(LoadStart, LoadEnd, sway);
            CheckHit(previous, position, loadSize);
            previous = position;
            Pose(position);
        }

        private void Pose(Vector2 position)
        {
            hitZone.transform.position = position;
            load.transform.position = position;
            cable.SetPosition(0, Origin + Vector2.up * cableHeight);
            cable.SetPosition(1, position + Vector2.up * (loadSize.y * 0.5f));
        }

        protected override void EndAttack()
        {
            hitZone.enabled = false;
            load.enabled = false;
            cable.enabled = false;
            if (hoist != null) hoist.gameObject.SetActive(false);
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Vector2 anchor = Origin + Vector2.up * cableHeight;
            Gizmos.DrawLine(anchor, LoadStart + Vector2.up * (loadSize.y * 0.5f));
            Gizmos.DrawLine(anchor, LoadEnd + Vector2.up * (loadSize.y * 0.5f));
        }
    }
}
