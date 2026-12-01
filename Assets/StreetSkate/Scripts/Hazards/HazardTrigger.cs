using System;
using System.Collections;
using UnityEngine;

namespace StreetSkate
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
    public sealed class HazardTrigger : MonoBehaviour
    {
        [Serializable]
        private struct AttackStep
        {
            public HazardBase hazard;
            [Min(0f), Tooltip("Seconds before launching this warning.")]
            public float delay;
            [Tooltip("Wait for the previous attack and its cooldown before counting the delay.")]
            public bool waitForPrevious;
            [Tooltip("For route windows, the encounter position relative to the wave root.")]
            public float encounterOffset;
            public float flightLead;
        }

        [SerializeField] private AttackStep[] attacks = Array.Empty<AttackStep>();
        [SerializeField, Min(1), Tooltip("Maximum number of passes through the list per activation.")]
        private int cycles = 1;
        [SerializeField, Min(0f)] private float cycleInterval = 0.5f;
        [SerializeField, Tooltip("Stop repeating after the rider leaves. An attack already underway completes.")]
        private bool repeatWhileInside = true;
        [SerializeField, Tooltip("Require a new visit after the current sequence.")]
        private bool allowReentry;
        [SerializeField] private bool useRouteWindows;

        private Rigidbody2D riderBody;
        private RooftopSkater skater;
        private BoxCollider2D riderShape;
        private BoxCollider2D zone;
        private Coroutine sequence;
        private bool used;
        private bool needsExit;
        private bool paused;
        private bool bound;
        private bool cancelled;
        private bool waveOpen;
        private float? encounterX;

        internal RooftopRun Run { get; private set; }
        internal bool UsesRouteWindows => useRouteWindows;
        internal float ArmX => transform.position.x;

        // Damage queries go through the skater's pose-aware hurtbox. The physical BoxCollider2D
        // is only used as a fallback before Bind() has run; it is never modified by this class.
        internal Rect RiderBounds => skater != null ? skater.Hurtbox : LegacyStandingBounds();

        private Rect LegacyStandingBounds()
        {
            if (riderBody == null || riderShape == null) return default;
            Vector2 center = riderBody.GetRelativePoint(riderShape.offset);
            Vector2 x = riderBody.GetRelativeVector(Vector2.right * (riderShape.size.x * 0.5f));
            Vector2 y = riderBody.GetRelativeVector(Vector2.up * (riderShape.size.y * 0.5f));
            Vector2 extent = new Vector2(Mathf.Abs(x.x) + Mathf.Abs(y.x), Mathf.Abs(x.y) + Mathf.Abs(y.y));
            return Rect.MinMaxRect(center.x - extent.x, center.y - extent.y, center.x + extent.x, center.y + extent.y);
        }

        internal void Bind(RooftopRun run, RooftopSkater rider)
        {
            Run = run;
            skater = rider;
            riderBody = rider.GetComponent<Rigidbody2D>();
            riderShape = rider.GetComponent<BoxCollider2D>();
            zone = GetComponent<BoxCollider2D>();
            bound = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryActivate(other);
        private void OnTriggerStay2D(Collider2D other) => TryActivate(other);

        private void TryActivate(Collider2D other)
        {
            if (!bound || useRouteWindows || !isActiveAndEnabled || paused || cancelled || sequence != null || needsExit ||
                used && !allowReentry || other.attachedRigidbody != riderBody || !Run.CanUseHazards ||
                Run.HazardHorizontalSpeed < 0.75f ||
                attacks.Length == 0) return;

            StartWave(PlaySequence());
        }

        internal void ArmRouteWave(float riderX)
        {
            if (!bound || !isActiveAndEnabled || paused || cancelled || used || attacks.Length == 0 ||
                riderX > ArmX + attacks[attacks.Length - 1].encounterOffset) return;

            Run.RecordHazard(HazardEvent.Armed);
            StartWave(PlayRouteSequence());
        }

        private void StartWave(IEnumerator routine)
        {
            needsExit = true;
            used = true;
            waveOpen = true;
            Run.BeginHazardWave();
            sequence = StartCoroutine(routine);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (bound && !useRouteWindows && other.attachedRigidbody == riderBody && !RiderInside()) needsExit = false;
        }

        private bool RiderInside()
        {
            Bounds bounds = zone.bounds;
            return RiderBounds.Overlaps(Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y));
        }

        private IEnumerator PlaySequence()
        {
            yield return null;
            for (int pass = 0; pass < cycles; pass++)
            {
                if (pass > 0)
                {
                    while (AnyRunning()) yield return null;
                    yield return Wait(cycleInterval);
                    if (repeatWhileInside && !RiderInside()) break;
                }

                HazardBase previous = null;
                foreach (AttackStep step in attacks)
                {
                    if (step.hazard == null) continue;
                    if (step.waitForPrevious && previous != null)
                        while (previous.State != HazardBase.AttackState.Idle) yield return null;

                    yield return Wait(step.delay);
                    if (Run.CanUseHazards && step.hazard.Activate(this))
                        previous = step.hazard;
                }
            }

            while (AnyRunning()) yield return null;
            needsExit = RiderInside();
            sequence = null;
            CloseWave();
        }

        private IEnumerator PlayRouteSequence()
        {
            yield return null;
            HazardBase previous = null;
            foreach (AttackStep step in attacks)
            {
                if (step.hazard == null) continue;

                float target = ArmX + step.encounterOffset;
                float idle = 0f;
                float progress = Run.HazardPosition.x;
                float nextAttempt = 0f;
                HazardEvent reason = HazardEvent.PassedWindow;
                while (idle < 8f)
                {
                    if (!paused)
                    {
                        float x = Run.HazardPosition.x;
                        idle += Time.deltaTime;
                        if (x > progress + 0.35f)
                        {
                            progress = x;
                            idle = 0f;
                        }
                        float speed = Run.HazardHorizontalSpeed;
                        float distance = target - x;
                        float warning = step.hazard.TelegraphDuration + step.flightLead;
                        float reach = Mathf.Clamp(speed, 5f, 29f) * warning;
                        if (distance < Mathf.Max(1.5f, reach - 5f)) break;
                        if (distance <= reach + 1.15f && speed >= 0.75f)
                        {
                            if (!Run.CanUseHazards || previous != null && previous.State == HazardBase.AttackState.Warning)
                                reason = HazardEvent.Ineligible;
                            else if (!Run.HasHazardSlot)
                                reason = HazardEvent.Busy;
                            else if (Time.time >= nextAttempt)
                            {
                                nextAttempt = Time.time + 0.09f;
                                encounterX = target;
                                bool activated = step.hazard.Activate(this);
                                encounterX = null;
                                if (activated)
                                {
                                    previous = step.hazard;
                                    reason = HazardEvent.Started;
                                    break;
                                }
                                reason = HazardEvent.NoPlacement;
                            }
                        }
                    }
                    yield return null;
                }

                Run.RecordHazard(reason);
                if (idle >= 8f) break;
            }

            while (AnyRunning()) yield return null;
            sequence = null;
            CloseWave();
        }

        internal bool TryFindProjectileRoof(float prediction, out Vector2 roof)
        {
            if (!encounterX.HasValue) return Run.TryFindHazardRoof(prediction, out roof);

            float center = encounterX.Value;
            return Run.TryFindHazardRoof(Mathf.Clamp(prediction, center - 2f, center + 2f), out roof,
                center - 4f, center + 4f);
        }

        private IEnumerator Wait(float seconds)
        {
            while (paused || seconds > 0f)
            {
                yield return null;
                if (!paused) seconds -= Time.deltaTime;
            }
        }

        private bool AnyRunning()
        {
            foreach (AttackStep step in attacks)
                if (step.hazard != null && step.hazard.State != HazardBase.AttackState.Idle) return true;
            return false;
        }

        internal void SetPaused(bool value)
        {
            paused = value;
            foreach (AttackStep step in attacks)
                if (step.hazard != null) step.hazard.SetPaused(value);
        }

        internal void Cancel(bool reset)
        {
            if (sequence != null) StopCoroutine(sequence);
            sequence = null;
            CloseWave();
            foreach (AttackStep step in attacks)
                if (step.hazard != null) step.hazard.Cancel(reset);
            if (reset)
            {
                used = false;
                needsExit = false;
            }
            cancelled = !reset;
        }

        private void CloseWave()
        {
            if (!waveOpen) return;

            waveOpen = false;
            Run.EndHazardWave();
        }

        private void OnEnable() => cancelled = false;
        private void OnDisable() => Cancel(true);

        private void OnDrawGizmosSelected()
        {
            if (!TryGetComponent(out BoxCollider2D box)) return;

            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.offset, box.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
