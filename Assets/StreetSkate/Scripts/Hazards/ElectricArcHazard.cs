using UnityEngine;

namespace StreetSkate
{
    public sealed class ElectricArcHazard : HazardBase
    {
        [SerializeField, Min(0.5f)] private float length = 3.8f;
        [SerializeField, Min(0.05f)] private float thickness = 0.45f;
        [SerializeField, Min(0f)] private float lowHeight = 0.34f;
        [SerializeField, Min(0f)] private float highHeight = 2.75f;
        [SerializeField] private bool startsHigh;
        [SerializeField] private bool alternateHeights;
        [SerializeField] private bool arcLeft = true;

        [Header("Attack")]
        [SerializeField] private BoxCollider2D hitZone;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private LineRenderer bolt;
        [SerializeField, Min(1f)] private float flickerSpeed = 32f;

        private Rect area;

        protected override string HitLabel => "触碰故障电缆电弧";
        protected override Vector2 AttackDirection => arcLeft ? Vector2.left : Vector2.right;
        protected override Vector2 WarningSource => new Vector2(arcLeft ? CurrentArea.xMax : CurrentArea.xMin, CurrentArea.center.y);

        protected override Rect DangerArea(int index)
        {
            bool high = startsHigh ^ (alternateHeights && (index & 1) != 0);
            Vector2 size = new Vector2(length, thickness);
            Vector2 center = Origin + Vector2.up * (high ? highHeight : lowHeight);
            return new Rect(center - size * 0.5f, size);
        }

        protected override void BeginAttack()
        {
            area = CurrentArea;
            hitZone.transform.position = area.center;
            hitZone.size = area.size;
            hitZone.enabled = true;
            HazardWarning.SetSpriteRect(glow, area);
            glow.enabled = true;
            bolt.enabled = true;
        }

        protected override void TickAttack(float elapsed)
        {
            CheckHit(area.center, area.center, hitZone.size);
            float frame = Mathf.Floor(elapsed * flickerSpeed);
            for (int n = 0; n < bolt.positionCount; n++)
            {
                float t = n / (float)(bolt.positionCount - 1);
                float offset = n == 0 || n == bolt.positionCount - 1 ? 0f :
                    Mathf.Sin(n * 2.73f + frame * 10.87f) * area.height * 0.36f;
                bolt.SetPosition(n, new Vector3(Mathf.Lerp(area.xMin, area.xMax, t), area.center.y + offset));
            }
        }

        protected override void EndAttack()
        {
            hitZone.enabled = false;
            glow.enabled = false;
            bolt.enabled = false;
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            if (!alternateHeights) return;

            Rect alternate = DangerArea(1);
            Gizmos.DrawWireCube(alternate.center, alternate.size);
        }
    }
}
