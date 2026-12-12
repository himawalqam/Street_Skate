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
        private Vector2 spriteOffset;
        private SpriteRenderer afterimage;

        private Vector2 LoadSize => loadSize * AttackScale;
        // 吊载视觉保持放大；钢索、吊臂、拖影均不参与判定。
        private Vector2 HitSize => LoadSize * 0.76f;
        private Vector2 LoadStart => Origin - AttackDirection * (travel * 0.5f);
        private Vector2 LoadEnd => Origin + AttackDirection * (travel * 0.5f);
        protected override string HitLabel => "被起重机吊载扫中";
        protected override Vector2 AttackDirection => swingLeft ? Vector2.left : Vector2.right;
        protected override Vector2 WarningSource => LoadStart;
        protected override Rect DangerArea(int index) => SweptArea(LoadStart, LoadEnd, LoadSize);

        protected override void BeginWarning()
        {
            HazardWarning.SetSpriteRect(load, new Rect(LoadStart - LoadSize * 0.5f, LoadSize));
            spriteOffset = LoadStart - (Vector2)load.transform.position;
            load.enabled = true;
            cable.enabled = true;
            if (hoist != null)
            {
                hoist.position = LoadStart + Vector2.up * cableHeight;
                hoist.gameObject.SetActive(true);
            }
            TickWarning(0f);
        }

        protected override void TickWarning(float progress)
        {
            float twitch = Mathf.Sin(progress * Mathf.PI * 8f) * 0.14f * progress;
            Pose(LoadStart + Vector2.up * twitch);
        }

#if UNITY_EDITOR
        public override Rect DebugDamageArea => new Rect(LoadStart - HitSize * 0.5f, HitSize);
#endif

        protected override void BeginAttack()
        {
            hitZone.size = HitSize;
            hitZone.enabled = true;
            previous = LoadStart;
            if (afterimage == null)
            {
                afterimage = new GameObject("Cargo motion afterimage").AddComponent<SpriteRenderer>();
                afterimage.transform.SetParent(load.transform.parent, false);
                afterimage.sharedMaterial = load.sharedMaterial;
                afterimage.sortingOrder = load.sortingOrder - 1;
            }
            afterimage.sprite = load.sprite;
            afterimage.transform.localScale = load.transform.localScale;
            afterimage.enabled = true;
        }

        protected override void TickAttack(float elapsed)
        {
            float phase = elapsed / ActiveTime;
            float sway = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI);
            Vector2 position = Vector2.Lerp(LoadStart, LoadEnd, sway);
            CheckHit(previous, position, HitSize);
            afterimage.transform.position = Vector2.Lerp(LoadStart, LoadEnd, 0.5f - 0.5f *
                Mathf.Cos(Mathf.Max(0f, phase - 0.11f) * Mathf.PI)) - spriteOffset;
            afterimage.color = new Color(1f, 0.74f, 0.42f, 0.31f * Mathf.Sin(phase * Mathf.PI));
            previous = position;
            Pose(position);
        }

        private void Pose(Vector2 position)
        {
            hitZone.transform.position = position;
            load.transform.position = position - spriteOffset;
            Vector2 anchor = new Vector2(position.x, Origin.y + cableHeight);
            if (hoist != null) hoist.position = anchor;
            cable.SetPosition(0, anchor);
            cable.SetPosition(1, position + Vector2.up * (LoadSize.y * 0.5f));
        }

        protected override void EndAttack()
        {
            hitZone.enabled = false;
            load.enabled = false;
            if (afterimage != null) afterimage.enabled = false;
            cable.enabled = false;
            if (hoist != null) hoist.gameObject.SetActive(false);
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Vector2 cableOffset = Vector2.up * cableHeight;
            Vector2 bodyOffset = Vector2.up * (LoadSize.y * 0.5f);
            Gizmos.DrawLine(LoadStart + cableOffset, LoadStart + bodyOffset);
            Gizmos.DrawLine(LoadEnd + cableOffset, LoadEnd + bodyOffset);
        }
    }
}
