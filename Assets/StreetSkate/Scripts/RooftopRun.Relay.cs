using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        private const int RelaySealPoints = 350;
        private readonly RooftopRelay relay = new RooftopRelay();
        private RelayMove pendingFlightMove;
        private RooftopMechanismEffects relayEffects;
        private Vector2 drawnRelayCenter;
        private int drawnRelayCharge = -1;
        private float drawnRelayTime;
        private bool relayEnabled;
        private int sealedSections;
        private int savedSealedSections;
        private float relayGrindTime;

        private Transform NextRelayMarker
        {
            get
            {
                for (int i = checkpointIndex + 1; i < checkpoints.Length; i++)
                    if (!IsStreetLineCheckpoint(checkpoints[i])) return checkpoints[i];
                return finish;
            }
        }

        private string RelayResult
        {
            get
            {
                if (!relayEnabled) return GantryResult;

                int total = 1;
                foreach (Transform checkpoint in checkpoints)
                    if (!IsStreetLineCheckpoint(checkpoint)) total++;
                string result = $"屋顶信标   /   {sealedSections} / {total}";
                return HasGantryChallenge ? $"{GantryResult}\n{result}" : result;
            }
        }

        private void InitializeRelay()
        {
            relayEnabled = campaign != null && rider.UsesTrackControls && RooftopRelay.EnabledForStage(stageIndex);
            if (!relayEnabled) return;

            SpriteRenderer source = pickups.Length > 0 ? pickups[0].GetComponent<SpriteRenderer>() : skyline;
            if (source != null) relayEffects = new RooftopMechanismEffects(transform, source);
        }

        private void ResetRelay(float startX = float.NegativeInfinity)
        {
            relay.Reset(startX);
            pendingFlightMove = RelayMove.None;
            relayGrindTime = 0f;
            rider.RelayBoost = false;
        }

        private void RegisterRelayMove(RelayMove move)
        {
            if (move == RelayMove.None || !relayEnabled || !CanRegisterHighlight) return;

            int before = relay.Charge;
            bool boosted = relay.Register(move, rider.TrackPosition.x, elapsed);
            if (boosted)
            {
                trickText = relay.Charge == 2 && before < 2 ? "连招冲刺 · 信标充满" : "连招冲刺";
                trickTimer = 1.4f;
                surfaceFeedback?.PlayRelayBurst(rider.TrackPosition, rider.HorizontalSpeed);
            }
            else if (relay.Charge > before)
            {
                trickText = relay.Charge == 2 ? "信标充满" : "信标 1/2";
                trickTimer = 1.4f;
            }
        }

        private void SealRelaySection(Transform marker, bool atFinish = false)
        {
            if (!relayEnabled || IsStreetLineCheckpoint(marker) || !relay.SealSection(marker.position.x)) return;

            sealedSections++;
            comboScore += RelaySealPoints;
            if (!atFinish) surfaceFeedback?.PlayRelayBurst(RelayLightPosition(marker, false), 0f);
            trickText = $"信标点亮   +{RelaySealPoints}";
            trickTimer = 1.8f;
        }

        private void DrawRelayMarker(bool visible)
        {
            if (relayEffects == null) return;

            if (!visible)
            {
                relayEffects.Hide();
                return;
            }

            Transform marker = NextRelayMarker;
            Vector2 center = RelayLightPosition(marker, marker == finish);
            if (Mathf.Abs(center.x - 0.27f - rider.TrackPosition.x) > 32f)
            {
                relayEffects.Hide();
                return;
            }

            int charge = relay.Charge;
            if (center.Equals(drawnRelayCenter) && charge == drawnRelayCharge && (charge != 2 || elapsed == drawnRelayTime))
            {
                relayEffects.Show();
                return;
            }
            drawnRelayCenter = center;
            drawnRelayCharge = charge;
            drawnRelayTime = elapsed;

            Color live = charge == 2 ? Mint : Amber;
            relayEffects.Begin();
            for (int i = 0; i < 2; i++)
            {
                Vector2 pip = center + Vector2.right * ((i - 0.5f) * 0.47f);
                relayEffects.Ring(pip, new Vector2(0.205f, 0.255f), 0.12f, Steel, 4);
                if (i < charge)
                {
                    relayEffects.Ring(pip, new Vector2(0.205f, 0.255f), 0.069f, live, 4);
                    relayEffects.Stroke(pip + Vector2.down * 0.095f, pip + Vector2.up * 0.095f, 0.07f, Pale);
                }
                else
                {
                    relayEffects.Ring(pip, new Vector2(0.205f, 0.255f), 0.04f, Opacity(Amber, 0.68f), 4);
                }
            }
            if (charge == 2)
            {
                float pulse = Mathf.Repeat(elapsed * 1.7f, 1f);
                relayEffects.Ring(center, new Vector2(0.54f + pulse * 0.38f, 0.32f + pulse * 0.22f),
                    0.045f, Opacity(Mint, (1f - pulse) * 0.76f));
            }
            relayEffects.Submit();
        }

        private static Vector2 RelayLightPosition(Transform marker, bool atFinish) =>
            (Vector2)marker.position + new Vector2(0.27f, atFinish ? 3.4f : 2.35f);
    }
}
