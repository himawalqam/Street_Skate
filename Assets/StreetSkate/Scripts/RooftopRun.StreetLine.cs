using System;
using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        [SerializeField] private RooftopStreetLineCrossing[] streetLines = Array.Empty<RooftopStreetLineCrossing>();

        private const int StreetLinePoints = 380;
        private const int StreetLineRopeSegments = 20;
        private static readonly Color StreetLinePink = new Color32(255, 89, 158, 255);
        private static readonly Color StreetLineLive = new Color32(255, 230, 244, 255);
        private static readonly Color StreetLineIdle = new Color32(220, 229, 236, 213);
        private readonly RaycastHit2D[] streetLineHits = new RaycastHit2D[8];
        private readonly ContactFilter2D streetLineFilter = new ContactFilter2D { useTriggers = false };
        private SpriteRenderer[] streetLineArt;
        private RooftopMechanismEffects streetLineEffects;
        private int lastStreetLine = -1;
        private int savedLastStreetLine = -1;
        private int ridingStreetLine = -1;
        private int landingStreetLine = -1;
        private int streetLineThrows;
        private int streetLineLandings;
        private int savedStreetLineThrows;
        private int savedStreetLineLandings;
        private float streetLineLandingDeadline;
        private float streetLineWideUntil;
        private bool streetLineLandingEligible;
        private bool streetLineReleaseReady;

        private void InitializeStreetLines()
        {
            if (streetLines.Length == 0 || !rider.UsesTrackControls) return;

            rider.EnableStreetLine();
            rider.StreetLineRequested += OnStreetLineRequested;
            rider.StreetLineReleased += OnStreetLineReleased;
            streetLineArt = new SpriteRenderer[streetLines.Length];
            for (int i = 0; i < streetLineArt.Length; i++)
                streetLineArt[i] = streetLines[i].GetComponent<SpriteRenderer>();

            streetLineEffects = new RooftopMechanismEffects(transform, streetLineArt[0]);
        }

        private void DisposeStreetLines()
        {
            streetLineEffects?.Dispose();
            if (rider == null) return;

            rider.StreetLineRequested -= OnStreetLineRequested;
            rider.StreetLineReleased -= OnStreetLineReleased;
        }

        private void ResetStreetLines()
        {
            lastStreetLine = checkpointIndex >= 0 ? savedLastStreetLine : -1;
            streetLineThrows = checkpointIndex >= 0 ? savedStreetLineThrows : 0;
            streetLineLandings = checkpointIndex >= 0 ? savedStreetLineLandings : 0;
            ridingStreetLine = -1;
            landingStreetLine = -1;
            streetLineReleaseReady = false;
            streetLineWideUntil = float.NegativeInfinity;
        }

        private void SaveStreetLines()
        {
            savedLastStreetLine = lastStreetLine;
            savedStreetLineThrows = streetLineThrows;
            savedStreetLineLandings = streetLineLandings;
        }

        private bool ReachedCheckpoint(Transform marker, Vector2 board)
        {
            if (board.x < marker.position.x) return false;

            return !IsStreetLineCheckpoint(marker) || rider.IsOnDeck && board.y >= marker.position.y - 1.15f;
        }

        private bool IsStreetLineCheckpoint(Transform marker) =>
            streetLines.Length > 0 && marker.parent == streetLines[0].transform.parent;

        private bool BelowRoute(Vector2 board)
        {
            if (board.y < fallHeight) return true;

            foreach (RooftopStreetLineCrossing anchor in streetLines)
            {
                if (anchor.MissedBelow(board)) return true;
            }
            return false;
        }

        private string RunChallengeResult()
        {
            string relayResult = RelayResult;
            if (streetLineThrows == 0) return relayResult;

            string lineResult = $"甩线接地   /   {streetLineLandings} / {streetLineThrows}";
            return relayResult == null ? lineResult : $"{lineResult}\n{relayResult}";
        }

        private int FindStreetLine(Vector2 board, float lead)
        {
            for (int i = lastStreetLine + 1; i < streetLines.Length; i++)
            {
                RooftopStreetLineCrossing anchor = streetLines[i];
                if (anchor.Takeoff.x - board.x > lead) break;
                if (board.x <= anchor.LastCatchX && board.y > anchor.Takeoff.y - 3f &&
                    board.y < anchor.Pivot.y + 1.2f) return i;
            }
            return -1;
        }

        private void OnStreetLineRequested()
        {
            if (!CanRegisterHighlight) return;

            Vector2 board = rider.TrackPosition;
            int index = FindStreetLine(board, 3.1f);
            if (index < 0) return;

            RooftopStreetLineCrossing anchor = streetLines[index];
            if (!anchor.InReach(board) || !HasClearStreetLine(anchor.Pivot) || !rider.TryBeginStreetLine(anchor.Pivot))
                return;

            streetLineThrows++;
            lastStreetLine = index;
            ridingStreetLine = index;
            landingStreetLine = -1;
            streetLineReleaseReady = false;
            surfaceFeedback?.PlayStampBurst(anchor.Pivot, 0f);
        }

        private bool HasClearStreetLine(Vector2 pivot)
        {
            Vector2 from = rider.StreetLineAttachment + Vector2.up * 0.46f;
            Vector2 heading = pivot - from;
            int count = gameObject.scene.GetPhysicsScene2D().Raycast(from, heading.normalized, heading.magnitude,
                streetLineFilter, streetLineHits);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = streetLineHits[i];
                if (hit.distance > 0.02f && !hit.collider.transform.IsChildOf(rider.transform)) return false;
            }
            return true;
        }

        private void OnStreetLineReleased(bool landingEligible)
        {
            landingStreetLine = ridingStreetLine;
            streetLineLandingEligible = landingEligible;
            streetLineLandingDeadline = elapsed + 2.1f;
            ridingStreetLine = -1;
            streetLineReleaseReady = false;
        }

        private void ResolveStreetLineLanding(Vector2 position)
        {
            if (landingStreetLine < 0) return;

            int index = landingStreetLine;
            RooftopStreetLineCrossing anchor = streetLines[index];
            landingStreetLine = -1;
            if (position.x <= anchor.Takeoff.x + 0.05f) lastStreetLine = index - 1;
            if (!streetLineLandingEligible || elapsed > streetLineLandingDeadline ||
                !rider.IsOnDeck || !anchor.CatchesLanding(position)) return;

            streetLineWideUntil = elapsed + 0.55f;
            streetLineLandings++;
            comboScore += StreetLinePoints;
            trickText = $"接线落地 · +{StreetLinePoints}";
            trickTimer = 1.65f;
            surfaceFeedback?.PlayRelayBurst(position, rider.HorizontalSpeed);
        }

        private string StreetLineHint(Vector2 position)
        {
            if (ridingStreetLine >= 0)
            {
                streetLineReleaseReady = rider.CanReleaseInto(streetLines[ridingStreetLine]);
                if (streetLineReleaseReady) return "现在松手 · 飞向接板区";
                if (rider.IsHoldingBrake) return "正在放长绳线 · 松开刹车收线";
                return "继续按住跳跃 · 等挂点亮绿";
            }

            int index = FindStreetLine(position, 12f);
            if (index < 0) return null;

            RooftopStreetLineCrossing anchor = streetLines[index];
            if (anchor.InReach(position) && rider.CanCatchStreetLine) return "现在长按跳跃 · 挂线";
            return anchor.Climbs ? "前方高台 · 离地后再长按跳跃" : "前方大断口 · 离地后再长按跳跃";
        }

        private Vector2? StreetLineCameraFocus()
        {
            if (ridingStreetLine >= 0) return streetLines[ridingStreetLine].Pivot;

            int upcoming = FindStreetLine(rider.TrackPosition, 18f);
            return upcoming >= 0 ? streetLines[upcoming].Pivot : (Vector2?)null;
        }

        private bool HoldStreetLineWide => ridingStreetLine >= 0 ||
            landingStreetLine >= 0 && streetLineLandingEligible && elapsed <= streetLineLandingDeadline ||
            elapsed <= streetLineWideUntil;

        private void DrawStreetLines(bool visible)
        {
            if (streetLineEffects == null) return;

            if (!visible)
            {
                streetLineEffects.Hide();
                return;
            }

            Vector2 board = rider.TrackPosition;
            int next = FindStreetLine(board, 17f);
            streetLineEffects.Begin();
            for (int i = 0; i < streetLineArt.Length; i++)
            {
                RooftopStreetLineCrossing anchor = streetLines[i];
                if (Mathf.Abs(board.x - anchor.Pivot.x) > 42f) continue;

                bool live = i == ridingStreetLine;
                bool ready = i == next && rider.CanCatchStreetLine && anchor.InReach(board);
                SpriteRenderer icon = streetLineArt[i];
                Color light = live ? StreetLineLive : ready ? Color.white : StreetLineIdle;
                if (i <= lastStreetLine && !live) light = Opacity(light, 0.48f);
                if (icon.color != light) icon.color = light;

                if (live || ready)
                    streetLineEffects.Ring(anchor.Pivot, Vector2.one * 0.78f, 0.072f,
                        live && !streetLineReleaseReady ? StreetLinePink : Mint);
                if (i == next)
                    streetLineEffects.Chevron(anchor.Takeoff + Vector2.up * 0.82f, new Vector2(0.68f, 0.73f),
                        0.55f, 0.1f, StreetLinePink);
                if (i == next || live || i == landingStreetLine && elapsed <= streetLineLandingDeadline)
                    DrawStreetLineLanding(anchor, live || i == landingStreetLine);
                if (!live) continue;

                DrawStreetLineRope(rider.StreetLineAttachment, anchor.Pivot);
            }
            streetLineEffects.Submit();
        }

        private void DrawStreetLineRope(Vector2 hand, Vector2 pivot)
        {
            float takeUp = rider.StreetLineTakeUp;
            bool payingOut = rider.IsHoldingBrake;
            Color tint = payingOut ? Amber : Color.Lerp(StreetLinePink, StreetLineLive, takeUp * 0.7f);
            Vector2 span = pivot - hand;
            float length = span.magnitude;
            Vector2 direction = span.normalized;
            Vector2 normal = Vector2.Perpendicular(direction);
            float sag = Mathf.Min(1.6f, length * Mathf.Lerp(0.095f, 0.033f, takeUp));
            float sideBend = sag * Mathf.InverseLerp(0.65f, 1f, Mathf.Abs(direction.y)) * 0.35f;
            float flutter = Mathf.Min(0.22f, length * 0.012f) * (1f - takeUp * 0.65f);
            float outerWidth = Mathf.Lerp(0.18f, 0.12f, takeUp);
            float innerWidth = Mathf.Lerp(0.09f, 0.055f, takeUp);
            Vector2 previous = hand;
            for (int i = 1; i <= StreetLineRopeSegments; i++)
            {
                float t = i / (float)StreetLineRopeSegments;
                float bend = 4f * t * (1f - t);
                float wave = Mathf.Sin(t * 7f - elapsed * 12f) * flutter;
                Vector2 point = hand + span * t + (Vector2.down * sag + normal * (sideBend + wave)) * bend;
                float segmentStart = (i - 1) / (float)StreetLineRopeSegments;
                bool pulse = !payingOut && takeUp < 0.98f && t >= takeUp && segmentStart < takeUp + 0.13f;
                streetLineEffects.Stroke(previous, point, outerWidth, Steel);
                streetLineEffects.Stroke(previous, point, innerWidth, pulse ? Pale : tint);
                previous = point;
            }

            streetLineEffects.Ring(hand, Vector2.one * 0.16f, 0.055f, Pale);
        }

        private void DrawStreetLineLanding(RooftopStreetLineCrossing anchor, bool active)
        {
            Vector2 start = anchor.Landing + new Vector2(0.32f, 0.14f);
            Vector2 end = new Vector2(anchor.LandingEndX, start.y);
            Color tint = Opacity(Mint, active ? 0.9f : 0.52f);
            streetLineEffects.Stroke(start, end, 0.13f, Opacity(Steel, 0.86f));
            for (int i = 1; i <= 5; i++)
                streetLineEffects.Chevron(Vector2.Lerp(start, end, i / 6f),
                    Vector2.right, 0.3f, 0.062f, tint);
        }
    }
}
