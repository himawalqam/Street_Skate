using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        internal readonly struct FlightLanding
        {
            internal readonly Vector2 Start;
            internal readonly Vector2 End;
            internal readonly float Charge;
            internal readonly float AlignmentError;
            internal readonly float HorizontalSpeed;
            internal readonly bool OnRoof;

            internal FlightLanding(Vector2 start, Vector2 end, float charge, float alignmentError, float horizontalSpeed, bool onRoof)
            {
                Start = start;
                End = end;
                Charge = charge;
                AlignmentError = alignmentError;
                HorizontalSpeed = horizontalSpeed;
                OnRoof = onRoof;
            }
        }

        [Header("Jump tricks")]
        [SerializeField, Min(0f)] private float trickLandingMargin = 0.055f;
        [SerializeField] private AirTrickDefinition brakeAirTrick =
            new AirTrickDefinition(AirTrick.Backflip, 0.40f, 2.8f, 6.8f, 6f, 1f);

        private const float PredictionHorizon = 1f;
        private const int PredictionSegments = 8;
        private const float AutomaticPredictionHorizon = 1.5f;
        private const int FrontflipMotion = 3;

        private static readonly int AutomaticJumpSpeed = Animator.StringToHash("AutomaticJumpSpeed");
        private static readonly int OllieState = Animator.StringToHash("Base Layer.Ollie");
        private static readonly int Ollie360State = Animator.StringToHash("Base Layer.Ollie360");
        private static readonly int FrontflipState = Animator.StringToHash("Base Layer.Frontflip");
        private static readonly int BackflipState = Animator.StringToHash("Base Layer.Backflip");
        private static readonly int KickflipState = Animator.StringToHash("Base Layer.Kickflip");
        private static readonly int LandState = Animator.StringToHash("Base Layer.Land");
        private static readonly (AirTrick trick, string clipName)[] AutomaticMotions =
        {
            (AirTrick.None, "Ollie"),
            (AirTrick.Kickflip, "Kickflip"),
            (AirTrick.Ollie360, "Ollie 360"),
            (AirTrick.Frontflip, "Frontflip")
        };

        private readonly SkateJumpStateMachine jump = new SkateJumpStateMachine();
        private readonly float[] automaticClipLengths = new float[AutomaticMotions.Length];
        private int availableStandardMotions = 1;
        private int playedStandardMotions;
        private bool previousBrakeHeld;
        private bool hasAirTrickStates;
        private bool hasAutomaticJumpSpeed;
        private bool restartingAirMotion;
        private Vector2 lastSupportedJumpPosition;
        private Vector2 flightStart;
        private float flightCharge = -1f;

        internal event System.Action<FlightLanding> FlightLanded;
        public bool IsCharging => jump.IsCharging;
        public float JumpCharge => jump.GetCharge(Time.time, chargeDuration);

        internal static bool IsPeakCharge(float charge) => Mathf.Abs(charge - ChargePeak) <= ChargePeakTolerance + 0.0001f;

        private Vector2 JumpBoardPosition => trackControls ? TrackPosition :
            new Vector2(body.position.x, footprint.bounds.min.y);

        private void InitializeJumpAnimator()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            hasAirTrickStates = animator.HasState(0, BackflipState);
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == AutomaticJumpSpeed) hasAutomaticJumpSpeed = true;
            }
            if (!hasAutomaticJumpSpeed) return;

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                for (int index = 0; index < AutomaticMotions.Length; index++)
                {
                    if (clip.name != AutomaticMotions[index].clipName || clip.length <= 0f) continue;

                    automaticClipLengths[index] = clip.length;
                    if (index < FrontflipMotion) availableStandardMotions |= 1 << index;
                }
            }
        }

        private bool TryLaunchJump(ref Vector2 velocity, Vector2 normal, bool grounded, float liftSpeed)
        {
            if (!jump.TryConsumeJump(out float charge)) return false;

            float peakStart = ChargePeak - ChargePeakTolerance;
            float peakEnd = ChargePeak + ChargePeakTolerance;
            float power = charge < peakStart
                ? Mathf.SmoothStep(0f, 1f, charge / peakStart)
                : Mathf.SmoothStep(1f, 0f, (charge - peakEnd) / (1f - peakEnd));
            float speed = Mathf.Abs(velocity.x);
            float speedBoost = Mathf.Clamp(speed * jumpSpeedTransfer, 0f, jumpSpeedTransferMax);
            float rampLift = grounded ? Mathf.Clamp(-velocity.x * normal.x / normal.y, 0f, 2.3f) : 0f;
            float jumpVelocity = Mathf.Lerp(shortJump, peakJump, power);
            velocity.y = jumpVelocity * jumpPowerScale + rampLift + speedBoost * jumpPowerScale +
                (grounded ? Mathf.Max(0f, liftSpeed) : 0f);
            if (trickBoard != null)
                velocity.y *= Mathf.Lerp(0.32f, 1f, Mathf.InverseLerp(0.6f, 7.4f, speed));

            flightStart = grounded ? JumpBoardPosition : lastSupportedJumpPosition;
            flightCharge = charge;
            jump.Launch(JumpBoardPosition.y, velocity.y);
            OllieLaunched?.Invoke();
            return true;
        }

        private void UpdateAirTrick(bool canTrick, bool brakeHeld, bool startedAirborne, Vector2 velocity)
        {
            bool takingOff = jump.State == SkateJumpStateMachine.Phase.Takeoff;
            bool requestedBackflip = brakeHeld && (!previousBrakeHeld || startedAirborne);
            previousBrakeHeld = brakeHeld;
            if (!canTrick || !hasAirTrickStates) return;

            if (hasAutomaticJumpSpeed && startedAirborne && !takingOff) animator.SetFloat(AutomaticJumpSpeed, 1f);

            float speed = Mathf.Abs(velocity.x);
            if (requestedBackflip && jump.ActiveTrick != AirTrick.Backflip && brakeAirTrick.Weight > 0f)
            {
                float recoveryPhase = loopFalling ? LoopBackflipStartPhase() : 0f;
                StartAirTrick(AirTrick.Backflip, recoveryPhase);
                if (!loopFalling &&
                    brakeAirTrick.Fits(speed, velocity.y, jump.TakeoffSpeed, PredictTrickTime(velocity), trickBoard != null))
                    ApplyBackflipBoost();
                return;
            }
            if (brakeHeld && !loopFalling && jump.ActiveTrick == AirTrick.None &&
                jump.LastCompletedTrick == AirTrick.Backflip && brakeAirTrick.Weight > 0f && CanRepeatBackflip(velocity))
            {
                StartAirTrick(AirTrick.Backflip);
                return;
            }

            if (takingOff && hasAutomaticJumpSpeed) PlayAutomaticJump(velocity.y);
        }

        private void PlayAutomaticJump(float verticalSpeed)
        {
            int index = SelectAutomaticMotion();
            float airtime = EstimateAutomaticAirtime(verticalSpeed);
            animator.SetFloat(AutomaticJumpSpeed, automaticClipLengths[index] > 0f ? automaticClipLengths[index] / airtime : 1f);

            AirTrick selected = AutomaticMotions[index].trick;
            if (selected != AirTrick.None && automaticClipLengths[index] > 0f)
            {
                StartAirTrick(selected);
            }
            else if (currentPose == Pose.Ollie && animator.isInitialized)
            {
                animator.Play(OllieState, 0, 0f);
            }
        }

        private int SelectAutomaticMotion()
        {
            if (playedStandardMotions == availableStandardMotions && automaticClipLengths[FrontflipMotion] > 0f)
            {
                playedStandardMotions = 0;
                return FrontflipMotion;
            }

            int index;
            int motion;
            do
            {
                index = Random.Range(0, FrontflipMotion);
                motion = 1 << index;
            }
            while ((availableStandardMotions & motion) == 0);

            playedStandardMotions |= motion;
            return index;
        }

        private float EstimateAutomaticAirtime(float verticalSpeed)
        {
            // 用相同的空中重力步进，估算下降到接地探测范围的时间。
            float step = Time.fixedDeltaTime;
            float gravityStep = GravityMagnitude * step;
            float landingHeight = railSchoolMotion ? RailSchoolDeckProbeDistance : DeckProbeDistance;
            float height = 0f;
            for (float time = step; time <= AutomaticPredictionHorizon; time += step)
            {
                verticalSpeed -= gravityStep;
                float nextHeight = height + verticalSpeed * step;
                if (verticalSpeed <= 0f && nextHeight <= landingHeight)
                {
                    float fraction = height > landingHeight ? (height - landingHeight) / (height - nextHeight) : 0f;
                    return Mathf.Max(2f * step, time - step + step * fraction);
                }

                height = nextHeight;
                verticalSpeed += AirGravityBias(verticalSpeed) * step;
            }
            return AutomaticPredictionHorizon;
        }

        private void StartAirTrick(AirTrick trick, float startPhase = 0f)
        {
            jump.StartTrick(trick);
            var motion = GetAirMotion(trick);
            restartingAirMotion = currentPose == motion.pose && animator.isInitialized;
            if (startPhase > 0f && animator.isInitialized)
            {
                const float blendSeconds = 0.065f;
                float sourceDuration = animator.GetCurrentAnimatorStateInfo(0).length;
                animator.CrossFade(motion.state, blendSeconds / Mathf.Max(blendSeconds, sourceDuration), 0, startPhase);
            }
            else if (restartingAirMotion)
            {
                animator.Play(motion.state, 0, 0f);
            }
        }

        private bool CanRepeatBackflip(Vector2 velocity)
        {
            float duration = brakeAirTrick.Duration;
            if (TryGetMotion(BackflipState, out AnimatorStateInfo state))
            {
                float rate = Mathf.Abs(state.speed * state.speedMultiplier * animator.speed);
                if (rate <= 0.01f) return false;

                duration = Mathf.Max(duration, state.length / rate);
            }

            return PredictTrickTime(velocity, allowBelowTakeoff: true) >= duration + Time.fixedDeltaTime;
        }

        private float PredictTrickTime(Vector2 velocity, bool allowBelowTakeoff = false)
        {
            float gravity = GravityMagnitude * Mathf.Max(1f, Mathf.Max(fastFallGravity, Mathf.Max(fallGravity, apexGravity)));
            Vector2 origin = JumpBoardPosition;
            float budget = allowBelowTakeoff ? PredictionHorizon :
                Mathf.Min(AirTrickSelector.TimeToTakeoffHeight(origin.y - jump.TakeoffHeight, velocity.y, gravity), PredictionHorizon);
            if (budget <= trickLandingMargin) return 0f;

            // 连翻可用到低于起跳点的落差，仍须留出最近坡面、平台或栏杆的接板时间。
            PhysicsScene2D physicsScene = gameObject.scene.GetPhysicsScene2D();
            if (!physicsScene.IsValid()) return 0f;

            origin.y += 0.04f;
            Vector2 from = origin;
            float previousTime = 0f;
            for (int segment = 1; segment <= PredictionSegments; segment++)
            {
                float time = budget * segment / PredictionSegments;
                Vector2 to = origin + velocity * time + Vector2.down * (0.5f * gravity * time * time);
                Vector2 delta = to - from;
                float distance = delta.magnitude;
                if (distance > 0.0001f)
                {
                    int count = physicsScene.Raycast(from, delta / distance, distance, groundFilter, groundHits);
                    if (count == groundHits.Length) return Mathf.Max(0f, previousTime - trickLandingMargin);

                    for (int index = 0; index < count; index++)
                    {
                        RaycastHit2D hit = groundHits[index];
                        if (hit.rigidbody == body || hit.distance <= 0f || hit.normal.y < 0.35f) continue;

                        float impactTime = Mathf.Lerp(previousTime, time, hit.fraction);
                        return Mathf.Max(0f, impactTime - trickLandingMargin);
                    }
                }
                from = to;
                previousTime = time;
            }
            return Mathf.Max(0f, budget - trickLandingMargin);
        }

        private void ResolveJumpAnimation()
        {
            AirTrick trick = jump.ActiveTrick;
            bool landing = jump.ShowingLanding;
            if (trick == AirTrick.None && !landing) return;
            if (animator == null || !animator.isInitialized || !animator.isActiveAndEnabled)
            {
                if (landing) jump.CompleteLanding();
                return;
            }

            int expected = landing ? LandState : GetAirMotion(trick).state;
            if (!TryGetMotion(expected, out AnimatorStateInfo state)) return;
            if (landing)
            {
                if (state.normalizedTime >= 1f) jump.CompleteLanding();
                return;
            }

            if (state.normalizedTime < 1f) restartingAirMotion = false;
            else if (!restartingAirMotion) jump.CompleteTrick(body.velocity.y);
        }

        private AirTrick CatchAutomaticTrick()
        {
            AirTrick trick = jump.ActiveTrick;
            if ((trick != AirTrick.Kickflip && trick != AirTrick.Ollie360 && trick != AirTrick.Frontflip) ||
                restartingAirMotion || !animator.isInitialized)
                return AirTrick.None;

            // 接板后只剩恢复姿势，允许它接上连招，原星级计分仍使用完整动作。
            return TryGetMotion(GetAirMotion(trick).state, out AnimatorStateInfo state) && state.normalizedTime >= 0.9f
                ? trick
                : AirTrick.None;
        }

        private bool TryGetMotion(int expected, out AnimatorStateInfo state)
        {
            state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != expected && animator.IsInTransition(0))
                state = animator.GetNextAnimatorStateInfo(0);
            return state.fullPathHash == expected;
        }

        private Pose SelectAirPose()
        {
            AirTrick trick = jump.ActiveTrick != AirTrick.None ? jump.ActiveTrick : jump.LastCompletedTrick;
            return GetAirMotion(trick).pose;
        }

        private static (Pose pose, int state) GetAirMotion(AirTrick trick)
        {
            return trick switch
            {
                AirTrick.Ollie360 => (Pose.Ollie360, Ollie360State),
                AirTrick.Frontflip => (Pose.Frontflip, FrontflipState),
                AirTrick.Backflip => (Pose.Backflip, BackflipState),
                AirTrick.Kickflip => (Pose.Kickflip, KickflipState),
                _ => (Pose.Ollie, OllieState)
            };
        }
    }
}
