using System;
using UnityEngine;

namespace StreetSkate
{
    [DisallowMultipleComponent]
    public sealed class RooftopRouteChallenge : MonoBehaviour
    {
        public enum Action { Land, Grind, Loop, Air, Ollie, Traverse }

        [Serializable]
        public struct Step
        {
            [SerializeField] private Action action;
            [SerializeField] private Vector2 position;
            [SerializeField] private Vector2 halfSize;
            [SerializeField] private UnityEngine.Object target;

            public Step(Action action, Vector2 position, Vector2 halfSize, UnityEngine.Object target = null)
            {
                this.action = action;
                this.position = position;
                this.halfSize = halfSize;
                this.target = target;
            }

            internal Action Kind => action;

            internal Step Scaled(float factor)
            {
                return new Step(action, position, halfSize * factor, target);
            }

            internal Step WithTimingTolerance(float factor)
            {
                return action == Action.Ollie
                    ? new Step(action, position, new Vector2(halfSize.x * factor, halfSize.y), target)
                    : this;
            }

            internal bool Matches(Action kind, Vector2 point, UnityEngine.Object source)
            {
                Vector2 offset = point - position;
                return kind == action && (target == null || target == source) &&
                    Mathf.Abs(offset.x) <= halfSize.x && Mathf.Abs(offset.y) <= halfSize.y;
            }

            internal bool Crossed(Vector2 start, Vector2 end, bool airborne, Collider2D rail, ref float from)
            {
                bool active = action == Action.Traverse || action == Action.Air && airborne ||
                    action == Action.Grind && rail != null && (target == null || target == rail);
                if (!active) return false;

                Vector2 min = position - halfSize;
                Vector2 max = position + halfSize;
                Vector2 delta = end - start;
                float first = from;
                float last = 1f;
                if (!ClipAxis(start.x, delta.x, min.x, max.x, ref first, ref last) ||
                    !ClipAxis(start.y, delta.y, min.y, max.y, ref first, ref last)) return false;

                from = first;
                return true;
            }

            private static bool ClipAxis(float origin, float delta, float min, float max, ref float first, ref float last)
            {
                if (Mathf.Abs(delta) < 0.0001f) return origin >= min && origin <= max;

                float a = (min - origin) / delta;
                float b = (max - origin) / delta;
                first = Mathf.Max(first, Mathf.Min(a, b));
                last = Mathf.Min(last, Mathf.Max(a, b));
                return first <= last;
            }
        }

        [Serializable]
        public struct Exam
        {
            [SerializeField] private Step[] steps;
            [SerializeField] private string[] hints;

            public Exam(Step[] steps, params string[] hints)
            {
                this.steps = steps;
                this.hints = hints;
            }

            internal Step[] Steps => steps;
            internal string Hint(int progress) => hints[Mathf.Min(progress, hints.Length - 1)];

            public Exam WithTimingTolerance(float factor)
            {
                return new Exam(Array.ConvertAll(steps, step => step.WithTimingTolerance(factor)), hints);
            }
        }

        /// <summary>
        /// 按关卡难度系数缩放整组判定盒。容错越小，路线考核越严。
        /// @trace NUM-002, NUM-005
        /// </summary>
        public static Step[] Scale(Step[] steps, float factor)
        {
            if (steps == null) return Array.Empty<Step>();
            factor = Mathf.Clamp(factor, 0.5f, 1.5f);
            var scaled = new Step[steps.Length];
            for (int i = 0; i < steps.Length; i++) scaled[i] = steps[i].Scaled(factor);
            return scaled;
        }

        [SerializeField] private string twoStarHint;
        [SerializeField] private string threeStarHint;
        [SerializeField] private Step[] twoStarSteps = Array.Empty<Step>();
        [SerializeField] private Step[] threeStarSteps = Array.Empty<Step>();
        [SerializeField] private Exam[] exams = Array.Empty<Exam>();

        private int twoStarProgress;
        private int threeStarProgress;
        private bool twoStarsSaved;
        private bool threeStarsSaved;
        private int examIndex;
        private int examProgress;
        private int examsMissed;
        private int examsMissedSaved;

        internal bool HasExams => exams.Length > 0;
        internal bool IsConfigured => HasExams || twoStarSteps.Length > 0 || threeStarSteps.Length > 0;
        internal string ExamHint => examIndex >= exams.Length ? null :
            $"{examIndex + 1}/{exams.Length}   {exams[examIndex].Hint(examProgress)}";
        internal int MissedExams => examsMissed;
        // 漏做分段考核只压星级，不再判定死亡。
        internal int EarnedStars => HasExams && examsMissed > 0 ? 1 :
            IsComplete(threeStarSteps, threeStarProgress) ? 3 :
            IsComplete(twoStarSteps, twoStarProgress) ? 2 : 1;

        public void Configure(string twoStarHint, string threeStarHint, Step[] twoStarSteps, Step[] threeStarSteps,
            Exam[] exams = null)
        {
            this.twoStarHint = twoStarHint;
            this.threeStarHint = threeStarHint;
            this.twoStarSteps = twoStarSteps ?? Array.Empty<Step>();
            this.threeStarSteps = threeStarSteps ?? Array.Empty<Step>();
            this.exams = exams ?? Array.Empty<Exam>();
            ResetAttempt(false);
        }

        /// <summary>
        /// 结算一段考核并推进到下一段，返回本段是否完成。
        /// 未完成不再由上层判定死亡，只累计漏考次数用于星级封顶：
        /// 关卡几何允许低速从环底平路通过，强制「必须绕环」与合法路线冲突。
        /// </summary>
        internal bool TryPassExam(int index)
        {
            if (!HasExams || index < examIndex) return true;
            if (index != examIndex || index >= exams.Length) return false;

            bool passed = IsComplete(exams[index].Steps, examProgress);
            if (!passed) examsMissed++;
            examIndex++;
            examProgress = 0;
            return passed;
        }

        internal void ResetExam(int checkpointIndex)
        {
            examIndex = Mathf.Clamp(checkpointIndex + 1, 0, exams.Length);
            examProgress = 0;
        }

        internal string NextGoal(int stars)
        {
            if (stars < 2 && twoStarSteps.Length > 0) return twoStarHint;
            return stars < 3 && threeStarSteps.Length > 0 ? threeStarHint : null;
        }

        internal void ObserveMotion(Vector2 start, Vector2 end, bool airborne, Collider2D rail)
        {
            if (end.x <= start.x) return;

            AdvanceMotion(twoStarSteps, ref twoStarProgress, start, end, airborne, rail);
            AdvanceMotion(threeStarSteps, ref threeStarProgress, start, end, airborne, rail);
            if (examIndex < exams.Length)
            {
                AdvanceMotion(exams[examIndex].Steps, ref examProgress, start, end, airborne, rail);
            }
        }

        internal void ObserveAction(Action action, Vector2 point, UnityEngine.Object source = null)
        {
            AdvanceAction(twoStarSteps, ref twoStarProgress, action, point, source);
            AdvanceAction(threeStarSteps, ref threeStarProgress, action, point, source);
            if (examIndex < exams.Length)
            {
                AdvanceAction(exams[examIndex].Steps, ref examProgress, action, point, source);
            }
        }

        internal void SaveCheckpoint()
        {
            twoStarsSaved = IsComplete(twoStarSteps, twoStarProgress);
            threeStarsSaved = IsComplete(threeStarSteps, threeStarProgress);
            examsMissedSaved = examsMissed;
        }

        internal void ResetAttempt(bool fromCheckpoint)
        {
            if (!fromCheckpoint)
            {
                twoStarsSaved = false;
                threeStarsSaved = false;
                examsMissedSaved = 0;
            }

            twoStarProgress = twoStarsSaved ? twoStarSteps.Length : 0;
            threeStarProgress = threeStarsSaved ? threeStarSteps.Length : 0;
            examsMissed = examsMissedSaved;
        }

        private static bool IsComplete(Step[] steps, int progress) => steps.Length > 0 && progress == steps.Length;

        private static void AdvanceMotion(Step[] steps, ref int progress, Vector2 start, Vector2 end, bool airborne, Collider2D rail)
        {
            float from = 0f;
            while (progress < steps.Length && steps[progress].Crossed(start, end, airborne, rail, ref from))
            {
                progress++;
            }
        }

        private static void AdvanceAction(Step[] steps, ref int progress, Action action, Vector2 point, UnityEngine.Object source)
        {
            if (progress >= steps.Length) return;
            if (steps[progress].Matches(action, point, source))
            {
                progress++;
                return;
            }

            if (action != Action.Land || progress == 0) return;

            Action next = steps[progress].Kind;
            for (int i = progress - 1; i >= 0; i--)
            {
                Action previous = steps[i].Kind;
                if (previous == Action.Traverse) continue;

                // A direct flight or rail link ends when the board touches an unintended deck.
                bool directFlight = previous == Action.Ollie || previous == Action.Air;
                bool railLink = previous == Action.Grind && next == Action.Grind;
                if (directFlight || railLink) progress = 0;
                return;
            }
        }
    }
}
