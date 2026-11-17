using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private Transform trickBoard;
        [SerializeField] private Transform trickFrontFoot;
        [SerializeField] private Transform trickBackFoot;
        [SerializeField] private Vector2 trickVisualPivot = new Vector2(0f, 0.85f);

        private Vector3 visualPosition;
        private Quaternion visualRotation;
        private Vector3 visualScale;
        private bool boardPoseApplied;
        private Vector3 deckPosition;
        private Quaternion deckRotation;
        private Vector3 frontFootPosition;
        private Vector3 backFootPosition;
        private float landingSquash;

        internal event Action<string, int> BoardTrickLanded;

        private void InitializeTrickVisuals()
        {
            if (visual == transform) visual = null;
            if (visual == null) return;

            visualPosition = visual.localPosition;
            visualRotation = visual.localRotation;
            visualScale = visual.localScale;
        }

        private void LateUpdate()
        {
            RestoreBoardPose();
            if (visual == null) return;

            AirTrick trick = jump.ActiveTrick;
            float phase = jump.TrickProgress;
            float turn = Mathf.SmoothStep(0f, 1f, phase);
            float tuck = Mathf.Sin(phase * Mathf.PI);
            float travelDirection = Mathf.Abs(body.velocity.x) > 0.5f ? Mathf.Sign(body.velocity.x) : FacingDirection;
            float yaw = trick switch
            {
                AirTrick.Fs180 => 180f * turn * StanceDirection,
                AirTrick.Bs180 => -180f * turn * StanceDirection,
                AirTrick.Ollie360 => 360f * turn * StanceDirection,
                _ => 0f
            };
            float pitch = trick switch
            {
                AirTrick.Frontflip => -360f * turn * travelDirection,
                AirTrick.Backflip => 360f * turn * travelDirection,
                _ => 0f
            };
            float popPhase = Mathf.Clamp01(jump.AirTime / 0.2f);
            float pop = jump.IsAirborne && jump.OllieDuration > 0f
                ? Mathf.Sin(popPhase * Mathf.PI)
                : 0f;
            float stancePop = jump.Style switch
            {
                SkateJumpStateMachine.TakeoffStyle.Nollie => -16f * pop,
                SkateJumpStateMachine.TakeoffStyle.FakieOllie => 9f * pop,
                _ => 0f
            };
            float ollieTweak = trick == AirTrick.None ? jump.OllieTweak * 22f * pop : 0f;
            float airTuck = trick == AirTrick.None ? pop : tuck;
            float yawRadians = yaw * Mathf.Deg2Rad;
            // 侧视精灵用缩短轮廓和错开脚位表现水平转体。
            float profile = Mathf.Cos(yawRadians);
            float projectedWidth = Mathf.Sign(profile) * Mathf.Max(0.27f, Mathf.Abs(profile));
            float turnOffset = Mathf.Sin(yawRadians);

            float squash = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(landingSquash / 0.12f));
            visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * StanceDirection * projectedWidth * (1f + 0.22f * squash),
                visualScale.y * (1f - 0.30f * squash - 0.06f * airTuck), visualScale.z);
            float roll = pitch + loopDropRoll + 8f * turnOffset + ollieTweak * StanceDirection +
                (trickBoard == null ? stancePop * StanceDirection : 0f);
            Quaternion rotation = visualRotation * Quaternion.AngleAxis(roll, Vector3.forward);
            Vector3 pivot = Vector3.Scale(trickVisualPivot, visual.localScale);
            visual.localPosition = visualPosition + visualRotation * pivot - rotation * pivot;
            visual.localRotation = rotation;

            if (trickBoard != null && (trick != AirTrick.None || pop > 0f))
                ApplyBoardPose(trick, turn, airTuck, stancePop + 0.4f * ollieTweak, turnOffset);
        }

        private void ApplyBoardPose(AirTrick trick, float turn, float tuck, float stancePop, float turnOffset)
        {
            deckPosition = trickBoard.localPosition;
            deckRotation = trickBoard.localRotation;
            if (trickFrontFoot != null) frontFootPosition = trickFrontFoot.localPosition;
            if (trickBackFoot != null) backFootPosition = trickBackFoot.localPosition;
            boardPoseApplied = true;

            float boardRoll = trick switch
            {
                AirTrick.Heelflip => -360f,
                AirTrick.Kickflip or AirTrick.VarialKickflip or AirTrick.TreFlip => 360f,
                _ => 0f
            };
            float boardYaw = trick switch
            {
                AirTrick.PopShoveIt or AirTrick.VarialKickflip => 180f,
                AirTrick.TreFlip => 360f,
                _ => 0f
            };
            float deckPitch = stancePop + 10f * Mathf.Sin(turn * Mathf.PI * 2f) * tuck;
            trickBoard.localRotation = deckRotation * Quaternion.Euler(boardRoll * turn, boardYaw * turn, deckPitch);
            trickBoard.localPosition = deckPosition + Vector3.up * (0.07f * tuck);
            float flick = Mathf.Sign(boardRoll) * 0.13f * tuck;
            float frontLift = Mathf.Max(0f, stancePop) * 0.006f;
            float backLift = Mathf.Max(0f, -stancePop) * 0.006f;
            if (trickFrontFoot != null)
                trickFrontFoot.localPosition = frontFootPosition +
                    new Vector3(flick + 0.09f * turnOffset, 0.1f * tuck + frontLift, 0f);
            if (trickBackFoot != null)
                trickBackFoot.localPosition = backFootPosition +
                    new Vector3(-0.06f * tuck - 0.09f * turnOffset, 0.14f * tuck + backLift, 0f);
        }

        private void RestoreBoardPose()
        {
            if (!boardPoseApplied) return;

            boardPoseApplied = false;
            if (trickBoard != null)
            {
                trickBoard.localPosition = deckPosition;
                trickBoard.localRotation = deckRotation;
            }
            if (trickFrontFoot != null) trickFrontFoot.localPosition = frontFootPosition;
            if (trickBackFoot != null) trickBackFoot.localPosition = backFootPosition;
        }

        private void ResetTrickVisuals()
        {
            RestoreBoardPose();
            landingSquash = 0f;
            if (visual == null) return;

            visual.localPosition = visualPosition;
            visual.localRotation = visualRotation;
            visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * StanceDirection, visualScale.y, visualScale.z);
        }

        private void ScoreAirTrick(AirTrick trick)
        {
            (string name, int points) = trick switch
            {
                AirTrick.Fs180 => ("FS 180", 160),
                AirTrick.Bs180 => ("BS 180", 160),
                AirTrick.Ollie360 => ("360 Ollie", 280),
                AirTrick.Frontflip => ("前空翻", 300),
                AirTrick.Backflip => ("后空翻", 300),
                AirTrick.Kickflip => ("脚尖翻板", 130),
                AirTrick.Heelflip => ("脚跟翻板", 160),
                AirTrick.PopShoveIt => ("弹板转体", 190),
                AirTrick.VarialKickflip => ("转体脚尖翻板", 220),
                AirTrick.TreFlip => ("三百六十度翻板", 250),
                _ => (null, 0)
            };
            if (points > 0) BoardTrickLanded?.Invoke(name, points);
        }
    }
}
