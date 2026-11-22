using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        private const int StampCrossingPoints = 450;
        private readonly List<RooftopStampBridge> stampBridges = new List<RooftopStampBridge>();

        private void BindStampBridges()
        {
            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                if (!(mechanism is RooftopStampBridge bridge)) continue;

                stampBridges.Add(bridge);
                bridge.Cleared += OnStampCrossing;
            }
            if (stampBridges.Count > 0) rider.AirStampPressed += OnAirStamp;
        }

        private void UnbindStampBridges()
        {
            rider.AirStampPressed -= OnAirStamp;
            foreach (RooftopStampBridge bridge in stampBridges) bridge.Cleared -= OnStampCrossing;
        }

        private void OnAirStamp()
        {
            if (!CanRegisterHighlight) return;

            foreach (RooftopStampBridge bridge in stampBridges)
            {
                if (!bridge.TryStamp()) continue;

                surfaceFeedback?.PlayStampBurst(bridge.StampPosition, rider.HorizontalSpeed);
                break;
            }
        }

        private void OnStampCrossing(RooftopStampBridge bridge)
        {
            if (!CanRegisterHighlight) return;

            comboScore += StampCrossingPoints;
            trickText = $"街贴出板   +{StampCrossingPoints}";
            trickTimer = 1.65f;
            surfaceFeedback?.PlayStampBurst(bridge.LandingPosition, rider.HorizontalSpeed);
        }

        private string StampBridgeHint(Vector2 position)
        {
            foreach (RooftopStampBridge bridge in stampBridges)
            {
                string hint = bridge.Hint(position);
                if (hint != null) return hint;
            }

            return null;
        }
    }
}
