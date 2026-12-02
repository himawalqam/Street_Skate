using UnityEngine;
using Effect = StreetSkate.RooftopWorkshopCatalog.Effect;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        private float equippedTopSpeed = TopSpeed;
        private float jumpPowerScale = 1f;
        private float railSupportScale = 1f;
        private float accelerationScale = 1f;
        private float coastDragScale = 1f;
        private float airControlScale = 1f;
        private float reboundHeightScale = 1f;
        private float crouchRecoveryScale = 1f;
        private float swingControlScale = 1f;
        private float crouchRecoveryRemaining;

        private bool RecoveringFromCrouch => crouchRecoveryRemaining > 0f && !crouching;

        private void ApplyWorkshopEquipment()
        {
            if (visual == null || !RooftopWorkshopSave.HasCustomEquipment) return;

            RooftopWorkshopCatalog catalog = RooftopWorkshopCatalog.Load();
            if (catalog == null) return;

            var rider = RooftopWorkshopSave.Equipped(catalog.Riders, false);
            var deck = RooftopWorkshopSave.Equipped(catalog.Decks, true);
            equippedTopSpeed = TopSpeed * deck.Multiplier(Effect.Speed);
            jumpPowerScale = deck.Multiplier(Effect.Jump);
            railSupportScale = deck.Multiplier(Effect.RailSupport);
            accelerationScale = deck.Multiplier(Effect.Acceleration);
            coastDragScale = deck.Multiplier(Effect.CoastDrag);
            airControlScale = rider.Multiplier(Effect.AirControl);
            reboundHeightScale = rider.Multiplier(Effect.Rebound);
            crouchRecoveryScale = rider.Multiplier(Effect.CrouchRecovery);
            swingControlScale = rider.Multiplier(Effect.SwingControl);
            jump.BufferScale = rider.Multiplier(Effect.JumpBuffer);

            if (rider.UnlockedByDefault && deck.UnlockedByDefault) return;

            foreach (SpriteRenderer part in visual.GetComponentsInChildren<SpriteRenderer>(true))
                part.sprite = deck.ResolveSprite(rider.ResolveSprite(part.sprite));
        }

        private void UpdateCrouchRecovery(float step)
        {
            if (crouchRecoveryScale == 1f) return;

            if (!IsOnDeck || braking || IsGuided)
                crouchRecoveryRemaining = 0f;
            else if ((crouching || IsCharging || speedTuck) && currentPose == Pose.Crouch)
                crouchRecoveryRemaining = lowPoseReleaseGrace * crouchRecoveryScale;
            else
                crouchRecoveryRemaining = Mathf.Max(0f, crouchRecoveryRemaining - step);
        }
    }
}
