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

        [Header("Damage core (separate from warning / arc visual)")]
        [SerializeField, Range(0.5f, 1f), Tooltip("伤害核心长度 / 电弧视觉长度")]
        private float hitLengthRatio = 0.90f;
        [SerializeField, Range(0.3f, 1f), Tooltip("伤害核心厚度 / 电弧视觉厚度")]
        private float hitThicknessRatio = 0.60f;

        [Header("Attack")]
        [SerializeField] private BoxCollider2D hitZone;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private LineRenderer bolt;
        [SerializeField, Min(1f)] private float flickerSpeed = 32f;

        private Rect area;
        private LineRenderer core;
        private LineRenderer branch;

        protected override string HitLabel => "触碰故障电缆电弧";
        protected override Vector2 AttackDirection => arcLeft ? Vector2.left : Vector2.right;
        protected override Vector2 WarningSource => new Vector2(arcLeft ? CurrentArea.xMax : CurrentArea.xMin, CurrentArea.center.y);

        protected override Rect DangerArea(int index)
        {
            bool high = startsHigh ^ (alternateHeights && (index & 1) != 0);
            Vector2 size = new Vector2(length, thickness) * AttackScale;
            Vector2 center = Origin + Vector2.up * (high ? highHeight : lowHeight);
            return new Rect(center - size * 0.5f, size);
        }

        /// <summary>
        /// 预警范围 = 电弧视觉范围 = DangerArea；伤害核心同心收缩，随高度切换一起重算。
        /// </summary>
        private Rect HitAreaFrom(Rect visual)
        {
            Vector2 size = new Vector2(visual.width * hitLengthRatio, visual.height * hitThicknessRatio);
            return new Rect(visual.center - size * 0.5f, size);
        }

#if UNITY_EDITOR
        public override Rect DebugDamageArea => HitAreaFrom(DangerArea(0));
#endif

        protected override void BeginAttack()
        {
            area = CurrentArea;
            Rect damageCore = HitAreaFrom(area);
            hitZone.transform.position = damageCore.center;
            hitZone.size = damageCore.size;
            hitZone.enabled = true;
            HazardWarning.SetSpriteRect(glow, area);
            glow.enabled = true;
            bolt.enabled = true;
            EnsureArcLayers();
            core.enabled = true;
            branch.enabled = true;
        }

        private void EnsureArcLayers()
        {
            if (core != null) return;

            Color cyan = new Color(0.13f, 0.74f, 1f, 0.82f);
            bolt.startColor = bolt.endColor = cyan;
            bolt.widthMultiplier = 0.19f;
            core = AddLine("White arc core", bolt.positionCount, 0.064f, Color.white, bolt.sortingOrder + 1);
            branch = AddLine("Arc branches", 5, 0.045f, cyan, bolt.sortingOrder);
        }

        private LineRenderer AddLine(string label, int points, float width, Color tint, int order)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = bolt.sharedMaterial;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.startColor = line.endColor = tint;
            line.sortingOrder = order;
            return line;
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
                var point = new Vector3(Mathf.Lerp(area.xMin, area.xMax, t), area.center.y + offset);
                bolt.SetPosition(n, point);
                core.SetPosition(n, point);
            }

            Vector3 fork = bolt.GetPosition(1 + (int)frame % (bolt.positionCount - 2));
            float sign = Mathf.Repeat(frame, 2f) == 0f ? -1f : 1f;
            for (int i = 0; i < branch.positionCount; i++)
            {
                float t = i / (float)(branch.positionCount - 1);
                branch.SetPosition(i, fork + new Vector3(t * area.width * 0.16f,
                    sign * area.height * (t * 0.7f + Mathf.Sin(i * 6.8f + frame) * t * 0.25f)));
            }
        }

        protected override void EndAttack()
        {
            hitZone.enabled = false;
            glow.enabled = false;
            bolt.enabled = false;
            if (core != null) core.enabled = false;
            if (branch != null) branch.enabled = false;
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Rect damageCore = HitAreaFrom(DangerArea(0));
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.95f);
            Gizmos.DrawWireCube(damageCore.center, damageCore.size);
            if (!alternateHeights) return;

            Rect alternate = DangerArea(1);
            Gizmos.DrawWireCube(alternate.center, alternate.size);
            Rect alternateCore = HitAreaFrom(alternate);
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.95f);
            Gizmos.DrawWireCube(alternateCore.center, alternateCore.size);
        }
    }
}
