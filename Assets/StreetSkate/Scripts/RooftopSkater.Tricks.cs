using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private Transform trickBoard;
        [SerializeField] private Transform trickFrontFoot;
        [SerializeField] private Transform trickBackFoot;

        private enum BoardTrick { Ollie, Kickflip, Heelflip, PopShoveIt, VarialKickflip, TreFlip }

        private BoardTrick boardTrick;
        private BoardTrick previousBoardTrick;
        private float trickElapsed;
        private float trickDuration;
        private bool trickInAir;
        private bool trickPoseApplied;
        private Vector3 deckPosition;
        private Quaternion deckRotation;
        private Vector3 frontFootPosition;
        private Vector3 backFootPosition;

        internal event Action<string, int> BoardTrickLanded;

        private void StartBoardTrick(float speed, float jumpVelocity)
        {
            if (trickBoard == null) return;

            boardTrick = BoardTrick.Ollie;
            if (speed >= 7.4f)
            {
                int previous = (int)previousBoardTrick;
                int candidate = UnityEngine.Random.Range(1, previous == 0 ? 6 : 5);
                if (previous != 0 && candidate >= previous) candidate++;
                boardTrick = (BoardTrick)candidate;
            }

            previousBoardTrick = boardTrick;
            trickElapsed = 0f;
            trickDuration = Mathf.Clamp(jumpVelocity * 0.058f, 0.18f, 0.64f);
            trickInAir = true;
        }

        private void UpdateBoardTrick(bool grounded, float step)
        {
            if (!trickInAir) return;
            if (!grounded)
            {
                trickElapsed += step;
                return;
            }

            trickInAir = false;
            if (boardTrick == BoardTrick.Ollie || trickElapsed < trickDuration) return;

            string name = boardTrick switch
            {
                BoardTrick.Kickflip => "KICKFLIP",
                BoardTrick.Heelflip => "HEELFLIP",
                BoardTrick.PopShoveIt => "POP SHOVE-IT",
                BoardTrick.VarialKickflip => "VARIAL KICKFLIP",
                _ => "TRE FLIP"
            };
            BoardTrickLanded?.Invoke(name, 100 + (int)boardTrick * 30);
        }

        private void LateUpdate()
        {
            if (!trickInAir || trickBoard == null || IsGuided || trickElapsed >= trickDuration) return;

            deckPosition = trickBoard.localPosition;
            deckRotation = trickBoard.localRotation;
            if (trickFrontFoot != null) frontFootPosition = trickFrontFoot.localPosition;
            if (trickBackFoot != null) backFootPosition = trickBackFoot.localPosition;
            trickPoseApplied = true;

            float phase = Mathf.Clamp01(trickElapsed / trickDuration);
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.88f, phase));
            float tuck = Mathf.Sin(phase * Mathf.PI);
            float roll = boardTrick switch
            {
                BoardTrick.Heelflip => -360f,
                BoardTrick.Kickflip or BoardTrick.VarialKickflip or BoardTrick.TreFlip => 360f,
                _ => 0f
            };
            float yaw = boardTrick switch
            {
                BoardTrick.PopShoveIt or BoardTrick.VarialKickflip => 180f,
                BoardTrick.TreFlip => 360f,
                _ => 0f
            };
            float pitch = 16f * Mathf.Sin(phase * Mathf.PI * 2f) * tuck;
            trickBoard.localRotation = deckRotation * Quaternion.Euler(roll * turn, yaw * turn, pitch);
            trickBoard.localPosition = deckPosition + Vector3.up * (0.07f * tuck);
            float flick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase * 1.8f)) * Mathf.Sign(roll);
            if (trickFrontFoot != null)
                trickFrontFoot.localPosition = frontFootPosition + new Vector3(0.07f * tuck + 0.13f * flick, 0.12f * tuck, 0f);
            if (trickBackFoot != null)
                trickBackFoot.localPosition = backFootPosition + new Vector3(yaw > 0f ? -0.14f : -0.04f, 0.16f, 0f) * tuck;
        }

        private void RestoreBoardPose()
        {
            if (!trickPoseApplied) return;

            trickPoseApplied = false;
            trickBoard.localPosition = deckPosition;
            trickBoard.localRotation = deckRotation;
            if (trickFrontFoot != null) trickFrontFoot.localPosition = frontFootPosition;
            if (trickBackFoot != null) trickBackFoot.localPosition = backFootPosition;
        }
    }
}
