using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    internal sealed class SkateJumpStateMachine
    {
        internal enum Phase { Grounded, Takeoff, Rising, Falling, Trick, Landing }

        private const float GroundGraceDuration = 0.16f;
        private const float JumpBufferDuration = 0.18f;

        private readonly List<AirTrick> completedTricks = new List<AirTrick>(2);
        private bool jumpHeld;
        private bool trickRequested;
        private float? chargeStart;
        private float? stabilizedCharge;
        private float jumpBuffer;
        private float bufferedCharge;
        private float groundGrace;
        private bool showLanding;
        private AirTrick activeTrick;

        internal Phase State { get; private set; }
        internal float AirTime { get; private set; }
        internal float TakeoffHeight { get; private set; }
        internal float TakeoffSpeed { get; private set; }
        internal bool LaunchedOllie { get; private set; }
        internal bool IsAirborne => State == Phase.Takeoff || State == Phase.Rising ||
            State == Phase.Falling || State == Phase.Trick;
        internal bool IsCharging => chargeStart.HasValue;
        internal bool HasBufferedJump => jumpBuffer > 0f;
        internal bool ShowingLanding => State == Phase.Landing && showLanding;
        internal AirTrick ActiveTrick => State == Phase.Trick ? activeTrick : AirTrick.None;
        private bool CanRequestFrontflip => ActiveTrick == AirTrick.None ||
            ActiveTrick == AirTrick.Kickflip || ActiveTrick == AirTrick.Ollie360;
        internal AirTrick LastCompletedTrick => completedTricks.Count > 0
            ? completedTricks[completedTricks.Count - 1]
            : AirTrick.None;

        internal float GetCharge(float now, float duration)
        {
            return chargeStart.HasValue ? stabilizedCharge ?? Mathf.Clamp01((now - chargeStart.Value) / duration) : 0f;
        }

        internal void StabilizeCharge(float value)
        {
            if (IsCharging) stabilizedCharge = value;
        }

        internal void SetJumpHeld(bool held, float now, float chargeDuration, bool guided)
        {
            if (jumpHeld == held) return;

            jumpHeld = held;
            if (held)
            {
                if (guided) return;
                trickRequested = CanRequestFrontflip;
                if (IsAirborne || (HasBufferedJump && groundGrace > 0f))
                {
                    return;
                }

                stabilizedCharge = null;
                chargeStart = now;
                return;
            }

            if (!chargeStart.HasValue) return;

            bufferedCharge = GetCharge(now, chargeDuration);
            stabilizedCharge = null;
            chargeStart = null;
            jumpBuffer = JumpBufferDuration;
        }

        internal bool ConsumeTrickRequest(bool freeAir)
        {
            bool requested = trickRequested && freeAir && CanRequestFrontflip;
            trickRequested = false;
            if (requested)
            {
                chargeStart = null;
                jumpBuffer = 0f;
            }

            return requested;
        }

        internal bool TryConsumeJump(out float charge)
        {
            charge = bufferedCharge;
            if (!HasBufferedJump || groundGrace <= 0f) return false;

            groundGrace = 0f;
            jumpBuffer = 0f;
            return true;
        }

        internal void UpdateSupport(bool grounded, bool allowJump, float height, float verticalSpeed,
            bool playLanding, float step)
        {
            groundGrace = !allowJump ? 0f : grounded ? GroundGraceDuration : Mathf.Max(0f, groundGrace - step);
            if (!allowJump) jumpBuffer = 0f;

            if (grounded)
            {
                if (IsAirborne)
                {
                    EndFlight();
                    showLanding = playLanding;
                    State = Phase.Landing;
                }
                else if (State == Phase.Landing && !showLanding)
                {
                    CompleteLanding();
                }
                return;
            }

            if (!IsAirborne)
            {
                TakeoffHeight = height;
                TakeoffSpeed = Mathf.Max(0f, verticalSpeed);
            }
            AirTime += step;

            if (State != Phase.Trick) State = verticalSpeed > 0f ? Phase.Rising : Phase.Falling;
        }

        internal void AgeJumpBuffer(float step)
        {
            jumpBuffer = Mathf.Max(0f, jumpBuffer - step);
        }

        internal void Launch(float height, float verticalSpeed)
        {
            TakeoffHeight = height;
            TakeoffSpeed = verticalSpeed;
            LaunchedOllie = true;
            AirTime = 0f;
            State = Phase.Takeoff;
        }

        internal void StartTrick(AirTrick trick)
        {
            if (!IsAirborne || trick == AirTrick.None) return;

            activeTrick = trick;
            State = Phase.Trick;
        }

        internal void CompleteTrick(float verticalSpeed)
        {
            if (State != Phase.Trick) return;

            completedTricks.Add(activeTrick);
            State = verticalSpeed > 0f ? Phase.Rising : Phase.Falling;
        }

        internal void CompleteLanding()
        {
            if (State != Phase.Landing) return;

            showLanding = false;
            State = Phase.Grounded;
        }

        internal void ResolveLanding(Action<AirTrick> landed)
        {
            if (State != Phase.Landing) return;

            foreach (AirTrick trick in completedTricks)
            {
                landed(trick);
            }
            completedTricks.Clear();
        }

        internal void ClearInput()
        {
            jumpHeld = false;
            chargeStart = null;
            jumpBuffer = 0f;
            trickRequested = false;
        }

        internal void YieldToTrack()
        {
            EndFlight();
            completedTricks.Clear();
            chargeStart = null;
            jumpBuffer = 0f;
            groundGrace = 0f;
            showLanding = false;
            State = Phase.Grounded;
        }

        internal void Reset()
        {
            YieldToTrack();
            ClearInput();
        }

        private void EndFlight()
        {
            trickRequested = false;
            AirTime = 0f;
            LaunchedOllie = false;
            TakeoffSpeed = 0f;
        }
    }
}
