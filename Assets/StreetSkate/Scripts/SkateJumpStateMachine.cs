using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    internal sealed class SkateJumpStateMachine
    {
        internal enum Phase { Grounded, Takeoff, Rising, Falling, Trick, Landing }
        internal enum TakeoffStyle { Ollie, Nollie, FakieOllie }

        private const float GroundGraceDuration = 0.16f;
        private const float JumpBufferDuration = 0.18f;

        private readonly List<AirTrick> completedTricks = new List<AirTrick>(2);
        private bool jumpHeld;
        private bool trickRequested;
        private float? chargeStart;
        private float jumpBuffer;
        private float bufferedCharge;
        private float groundGrace;
        private float landingTime;
        private AirTrickDefinition activeTrick;
        private float trickTime;

        internal Phase State { get; private set; }
        internal TakeoffStyle Style { get; private set; }
        internal float AirTime { get; private set; }
        internal float TakeoffHeight { get; private set; }
        internal float TakeoffSpeed { get; private set; }
        internal float OllieDuration { get; private set; }
        internal float OllieTweak { get; private set; }
        internal bool StanceReversed { get; private set; }
        internal bool IsAirborne => State == Phase.Takeoff || State == Phase.Rising ||
            State == Phase.Falling || State == Phase.Trick;
        internal bool IsCharging => chargeStart.HasValue;
        internal bool HasBufferedJump => jumpBuffer > 0f;
        internal bool ShowingLanding => State == Phase.Landing && landingTime > 0f;
        internal AirTrick ActiveTrick => State == Phase.Trick ? activeTrick.Kind : AirTrick.None;
        internal float TrickProgress => State == Phase.Trick ? Mathf.Clamp01(trickTime / activeTrick.Duration) : 0f;

        internal float GetCharge(float now, float duration)
        {
            return chargeStart.HasValue ? Mathf.Clamp01((now - chargeStart.Value) / duration) : 0f;
        }

        internal void SetJumpHeld(bool held, float now, float chargeDuration, bool guided)
        {
            if (jumpHeld == held) return;

            jumpHeld = held;
            if (held)
            {
                if (guided) return;
                if (IsAirborne || (HasBufferedJump && groundGrace > 0f))
                {
                    if (State != Phase.Trick) trickRequested = true;
                }
                else
                {
                    chargeStart = now;
                }
                return;
            }

            if (!chargeStart.HasValue) return;

            bufferedCharge = GetCharge(now, chargeDuration);
            chargeStart = null;
            jumpBuffer = JumpBufferDuration;
        }

        internal bool ConsumeTrickRequest()
        {
            bool requested = trickRequested;
            trickRequested = false;
            return requested && IsAirborne && State != Phase.Trick;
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
            float landingRecovery, float step)
        {
            groundGrace = !allowJump ? 0f : grounded ? GroundGraceDuration : Mathf.Max(0f, groundGrace - step);
            if (!allowJump) jumpBuffer = 0f;

            if (grounded)
            {
                if (IsAirborne)
                {
                    EndFlight();
                    landingTime = landingRecovery;
                    State = Phase.Landing;
                }
                else if (State == Phase.Landing)
                {
                    landingTime = Mathf.Max(0f, landingTime - step);
                    if (landingTime <= 0f) State = Phase.Grounded;
                }
                return;
            }

            if (!IsAirborne)
            {
                TakeoffHeight = height;
                TakeoffSpeed = Mathf.Max(0f, verticalSpeed);
                Style = TakeoffStyle.Ollie;
            }
            AirTime += step;

            if (State == Phase.Trick)
            {
                trickTime += step;
                if (trickTime < activeTrick.Duration) return;

                completedTricks.Add(activeTrick.Kind);
                if (activeTrick.Kind == AirTrick.Fs180 || activeTrick.Kind == AirTrick.Bs180)
                    StanceReversed = !StanceReversed;
            }
            State = verticalSpeed > 0f ? Phase.Rising : Phase.Falling;
        }

        internal void AgeJumpBuffer(float step)
        {
            jumpBuffer = Mathf.Max(0f, jumpBuffer - step);
        }

        internal void Launch(float height, float verticalSpeed, float ollieDuration, TakeoffStyle style, float ollieTweak)
        {
            TakeoffHeight = height;
            TakeoffSpeed = verticalSpeed;
            OllieDuration = ollieDuration;
            OllieTweak = ollieTweak;
            AirTime = 0f;
            Style = style;
            State = Phase.Takeoff;
        }

        internal void StartTrick(AirTrickDefinition definition)
        {
            if (!IsAirborne || State == Phase.Trick || definition.Duration <= 0f) return;

            activeTrick = definition;
            trickTime = 0f;
            State = Phase.Trick;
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
            State = Phase.Grounded;
        }

        internal void Reset()
        {
            YieldToTrack();
            ClearInput();
            StanceReversed = false;
        }

        private void EndFlight()
        {
            trickRequested = false;
            AirTime = 0f;
            OllieDuration = 0f;
            TakeoffSpeed = 0f;
        }
    }
}
