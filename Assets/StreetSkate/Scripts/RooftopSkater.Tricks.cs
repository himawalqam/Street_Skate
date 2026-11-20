using System;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [SerializeField] private Transform trickBoard;
        private Vector3 visualScale;

        internal event Action<string, int> BoardTrickLanded;
        internal event Action<string, int> BoardTrickCaught;
        internal event Action SomersaultLanded;

        private void InitializeTrickVisuals()
        {
            if (visual == transform) visual = null;
            if (visual == null) return;

            visualScale = visual.localScale;
            manualRestRotation = visual.localRotation;
        }

        private void LateUpdate()
        {
            ApplyVisualFacing();
        }

        private void ApplyVisualFacing()
        {
            if (visual == null) return;

            visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * FacingDirection, visualScale.y, visualScale.z);
            ApplyManualPose();
        }

        private void ScoreAirTrick(AirTrick trick)
        {
            ReportAirTrick(trick, BoardTrickLanded);
            if (trick == AirTrick.Frontflip || trick == AirTrick.Backflip) SomersaultLanded?.Invoke();
        }

        private static void ReportAirTrick(AirTrick trick, Action<string, int> report)
        {
            if (report == null || trick == AirTrick.None) return;

            (string name, int points) = trick switch
            {
                AirTrick.Ollie360 => ("360 Ollie", 280),
                AirTrick.Frontflip => ("前空翻", 300),
                AirTrick.Backflip => ("后空翻", 300),
                AirTrick.Kickflip => ("脚尖翻板", 130),
                _ => (null, 0)
            };
            if (points > 0) report(name, points);
        }
    }
}
