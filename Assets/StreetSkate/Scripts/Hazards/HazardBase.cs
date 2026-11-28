using System.Collections;
using UnityEngine;

namespace StreetSkate
{
    [DisallowMultipleComponent, RequireComponent(typeof(HazardWarning))]
    public abstract class HazardBase : MonoBehaviour
    {
        public enum AttackState { Idle, Warning, Active, Cooldown }

        [Header("Lifecycle")]
        [SerializeField, Min(0.1f)] private float warningTime = 1.5f;
        [SerializeField, Min(0.05f)] private float activeTime = 0.7f;
        [SerializeField, Min(0f)] private float cooldownTime = 0.4f;
        [SerializeField] private bool repeatable = true;

        private HazardWarning warning;
        private HazardTrigger trigger;
        private Coroutine cycle;
        private bool paused;
        private bool used;
        private bool hit;
        private int attackIndex;
        private Rect previousRider;

        public AttackState State { get; private set; }
        protected float ActiveTime => activeTime;
        protected HazardWarning Warning => warning;
        protected abstract string HitLabel { get; }
        protected abstract Rect DangerArea(int index);
        protected abstract Vector2 AttackDirection { get; }
        protected virtual Vector2 WarningSource => DangerArea(attackIndex).center;

        internal bool CanStart => isActiveAndEnabled && State == AttackState.Idle && (!used || repeatable);

        internal bool Activate(HazardTrigger owner)
        {
            if (!CanStart) return false;

            trigger = owner;
            used = true;
            paused = false;
            hit = false;
            if (warning == null) warning = GetComponent<HazardWarning>();
            State = AttackState.Warning;
            Rect area = DangerArea(attackIndex);
            warning.Show(owner.Run, area, WarningSource, AttackDirection);
            BeginWarning();
            cycle = StartCoroutine(RunCycle());
            return true;
        }

        private IEnumerator RunCycle()
        {
            float elapsed = 0f;
            while (elapsed < warningTime)
            {
                yield return null;
                if (paused) continue;

                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / warningTime);
                warning.Tick(progress);
                TickWarning(progress);
            }

            warning.Hide();
            State = AttackState.Active;
            previousRider = trigger.RiderBounds;
            BeginAttack();
            TickAttack(0f);
            elapsed = 0f;
            while (elapsed < activeTime)
            {
                yield return null;
                if (paused) continue;

                elapsed = Mathf.Min(activeTime, elapsed + Time.deltaTime);
                TickAttack(elapsed);
                previousRider = trigger.RiderBounds;
            }

            EndAttack();
            attackIndex++;
            State = AttackState.Cooldown;
            elapsed = 0f;
            while (elapsed < cooldownTime)
            {
                yield return null;
                if (!paused) elapsed += Time.deltaTime;
            }

            cycle = null;
            trigger = null;
            State = AttackState.Idle;
        }

        internal void SetPaused(bool value)
        {
            paused = value;
            if (warning != null) warning.SetPaused(value);
            PauseAttackEffects(value);
        }

        internal void Cancel(bool reset)
        {
            if (cycle != null) StopCoroutine(cycle);
            cycle = null;
            if (warning != null) warning.Hide();
            if (State == AttackState.Active || State == AttackState.Warning) EndAttack();
            State = AttackState.Idle;
            trigger = null;
            paused = false;
            if (!reset) return;

            attackIndex = 0;
            used = false;
        }

        protected virtual void OnDisable() => Cancel(true);
        protected virtual void BeginWarning() { }
        protected virtual void TickWarning(float progress) { }
        protected virtual void PauseAttackEffects(bool value) { }
        protected abstract void BeginAttack();
        protected abstract void TickAttack(float elapsed);
        protected abstract void EndAttack();

        protected Rect CurrentArea => DangerArea(attackIndex);
        protected Vector2 Origin => transform.position;

        protected void CheckHit(Vector2 from, Vector2 to, Vector2 size)
        {
            if (hit || !trigger.Run.CanUseHazards) return;

            Rect rider = trigger.RiderBounds;
            Vector2 half = (Vector2.Max(previousRider.size, rider.size) + size) * 0.5f;
            if (Intersects(from - previousRider.center, to - rider.center, half))
                hit = trigger.Run.TryHitHazard(HitLabel);
        }

        protected void CheckExpandingHit(Vector2 from, Vector2 to, Vector2 fromSize, Vector2 toSize)
        {
            if (hit || !trigger.Run.CanUseHazards) return;

            Rect rider = trigger.RiderBounds;
            Vector2 riderSize = Vector2.Max(previousRider.size, rider.size);
            Vector2 start = from - previousRider.center;
            Vector2 end = to - rider.center;
            Vector2 startHalf = (riderSize + fromSize) * 0.5f;
            Vector2 endHalf = (riderSize + toSize) * 0.5f;
            float enter = 0f;
            float exit = 1f;
            if (ClipEdge(start.x - startHalf.x, end.x - endHalf.x, ref enter, ref exit) &&
                ClipEdge(-start.x - startHalf.x, -end.x - endHalf.x, ref enter, ref exit) &&
                ClipEdge(start.y - startHalf.y, end.y - endHalf.y, ref enter, ref exit) &&
                ClipEdge(-start.y - startHalf.y, -end.y - endHalf.y, ref enter, ref exit))
                hit = trigger.Run.TryHitHazard(HitLabel);
        }

        private static bool ClipEdge(float start, float end, ref float enter, ref float exit)
        {
            if (start <= 0f && end <= 0f) return true;
            if (start > 0f && end > 0f) return false;

            float crossing = start / (start - end);
            if (start > 0f) enter = Mathf.Max(enter, crossing);
            else exit = Mathf.Min(exit, crossing);
            return enter <= exit;
        }

        // Test relative motion so a fast projectile or rider cannot skip across the other.
        private static bool Intersects(Vector2 from, Vector2 to, Vector2 half)
        {
            Vector2 travel = to - from;
            float enter = 0f;
            float exit = 1f;
            return Clip(from.x, travel.x, half.x, ref enter, ref exit) &&
                   Clip(from.y, travel.y, half.y, ref enter, ref exit);
        }

        private static bool Clip(float start, float travel, float half, ref float enter, ref float exit)
        {
            if (Mathf.Abs(travel) < 0.00001f) return Mathf.Abs(start) <= half;

            float a = (-half - start) / travel;
            float b = (half - start) / travel;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }

        protected static Rect SweptArea(Vector2 from, Vector2 to, Vector2 size)
        {
            Vector2 min = Vector2.Min(from, to) - size * 0.5f;
            Vector2 max = Vector2.Max(from, to) + size * 0.5f;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Rect area = DangerArea(0);
            Gizmos.color = new Color(1f, 0.2f, 0.28f, 0.9f);
            Gizmos.DrawWireCube(area.center, area.size);
            Vector2 tip = area.center + AttackDirection * Mathf.Min(2f, Mathf.Max(area.width, area.height) * 0.45f);
            Vector2 side = Vector2.Perpendicular(AttackDirection) * 0.14f;
            Gizmos.DrawLine(area.center, tip);
            Gizmos.DrawLine(tip, tip - AttackDirection * 0.3f + side);
            Gizmos.DrawLine(tip, tip - AttackDirection * 0.3f - side);
        }
    }
}
