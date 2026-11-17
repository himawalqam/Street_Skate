using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        [Header("Jump tricks")]
        [SerializeField, Min(0f)] private float nollieMinimumSpeed = 1.5f;
        [SerializeField, Min(0f)] private float fakieMinimumSpeed = 0.8f;
        [SerializeField, Min(0f)] private float advancedTrickWeightBoost = 2f;
        [SerializeField, Min(0f)] private float trickLandingMargin = 0.055f;
        [SerializeField] private AirTrickDefinition[] airTricks =
        {
            new AirTrickDefinition(AirTrick.Fs180, 0.32f, 2.8f, 4.5f, 8f, 3f),
            new AirTrickDefinition(AirTrick.Bs180, 0.32f, 2.8f, 4.5f, 8f, 3f),
            new AirTrickDefinition(AirTrick.Ollie360, 0.51f, 7f, 8.4f, 5f, 0.85f),
            new AirTrickDefinition(AirTrick.Frontflip, 0.36f, 2.2f, 6.7f, 6f, 2.6f),
            new AirTrickDefinition(AirTrick.Kickflip, 0.32f, 6f, 5.5f, 8f, 0.65f),
            new AirTrickDefinition(AirTrick.Heelflip, 0.34f, 6f, 5.5f, 8f, 0.65f),
            new AirTrickDefinition(AirTrick.PopShoveIt, 0.31f, 5.5f, 5f, 8f, 0.65f),
            new AirTrickDefinition(AirTrick.VarialKickflip, 0.41f, 7f, 7f, 6f, 0.45f),
            new AirTrickDefinition(AirTrick.TreFlip, 0.47f, 7.4f, 7.6f, 6f, 0.35f)
        };
        [SerializeField] private AirTrickDefinition brakeAirTrick =
            new AirTrickDefinition(AirTrick.Backflip, 0.38f, 2.8f, 6.8f, 6f, 1f);

        private const float PredictionHorizon = 1f;
        private const int PredictionSegments = 8;
        private const float QuietOllieSpeed = 3f;

        private readonly SkateJumpStateMachine jump = new SkateJumpStateMachine();
        private bool previousNoseLift;
        private bool suppressOllieShake;

        public bool IsCharging => jump.IsCharging;
        public float JumpCharge => jump.GetCharge(Time.unscaledTime, chargeDuration);

        private float StanceDirection => jump.StanceReversed ? -FacingDirection : FacingDirection;
        private Vector2 JumpBoardPosition => trackControls ? TrackPosition :
            new Vector2(body.position.x, footprint.bounds.min.y);

        private bool TryLaunchJump(ref Vector2 velocity, Vector2 normal, bool grounded, float liftSpeed, bool noseLift)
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
            velocity.y = Mathf.Lerp(shortJump, peakJump, power) + rampLift + speedBoost +
                (grounded ? Mathf.Max(0f, liftSpeed) : 0f);
            if (trickBoard != null)
                velocity.y *= Mathf.Lerp(0.32f, 1f, Mathf.InverseLerp(0.6f, 7.4f, speed));

            float stanceSpeed = velocity.x * StanceDirection;
            SkateJumpStateMachine.TakeoffStyle style = SkateJumpStateMachine.TakeoffStyle.Ollie;
            if (stanceSpeed < -fakieMinimumSpeed)
                style = SkateJumpStateMachine.TakeoffStyle.FakieOllie;
            else if (noseLift && stanceSpeed >= nollieMinimumSpeed)
                style = SkateJumpStateMachine.TakeoffStyle.Nollie;

            suppressOllieShake = speed < QuietOllieSpeed;
            float duration = Mathf.Max(0.2f, velocity.y * 2f / Mathf.Max(0.01f, GravityMagnitude));
            jump.Launch(JumpBoardPosition.y, velocity.y, duration, style, Random.Range(-1f, 1f));
            OllieLaunched?.Invoke();
            return true;
        }

        private void UpdateAirTrick(bool canTrick, bool noseLift, Vector2 velocity)
        {
            bool requested = jump.ConsumeTrickRequest();
            bool takingOff = jump.State == SkateJumpStateMachine.Phase.Takeoff;
            bool brakePressed = noseLift && !previousNoseLift;
            previousNoseLift = noseLift;
            bool requestedBackflip = brakePressed && !takingOff &&
                (!railSchoolMotion || jump.OllieDuration > 0f);
            if (!canTrick || jump.ActiveTrick != AirTrick.None || (!takingOff && !requested && !requestedBackflip)) return;

            float speed = Mathf.Abs(velocity.x);
            float timeAvailable = PredictTrickTime(velocity);
            if (requested)
            {
                foreach (AirTrickDefinition definition in airTricks)
                {
                    if (definition.Kind != AirTrick.Frontflip || definition.Weight <= 0f ||
                        !definition.Fits(speed, velocity.y, jump.TakeoffSpeed, timeAvailable, trickBoard != null)) continue;

                    jump.StartTrick(definition);
                    return;
                }
            }
            if (takingOff || requested)
            {
                AirTrickDefinition? selected = AirTrickSelector.Select(airTricks, speed, velocity.y, jump.TakeoffSpeed,
                    timeAvailable, trickBoard != null, advancedTrickWeightBoost, Random.value);
                if (selected.HasValue) jump.StartTrick(selected.Value);
                return;
            }

            if (brakeAirTrick.Kind != AirTrick.Backflip || brakeAirTrick.Weight <= 0f ||
                !brakeAirTrick.Fits(speed, velocity.y, jump.TakeoffSpeed, timeAvailable, trickBoard != null)) return;

            jump.StartTrick(brakeAirTrick);
            ApplyBackflipBoost();
        }

        private float PredictTrickTime(Vector2 velocity)
        {
            float gravity = GravityMagnitude * Mathf.Max(1f, Mathf.Max(fastFallGravity, Mathf.Max(fallGravity, apexGravity)));
            Vector2 origin = JumpBoardPosition;
            float budget = AirTrickSelector.TimeToTakeoffHeight(origin.y - jump.TakeoffHeight, velocity.y, gravity);
            budget = Mathf.Min(budget, PredictionHorizon);
            if (budget <= trickLandingMargin) return 0f;

            // 下方落差只会延长坠落，估算上限仍取回到起跳高度的时间。
            // 沿轨迹查找更早出现的坡面、平台和栏杆。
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

        private void AnimateJump()
        {
            if (!hasOllieTimeParameter || !animator.isInitialized || !jump.IsAirborne) return;

            float phase = jump.OllieDuration > 0f ? jump.AirTime / jump.OllieDuration : 0.65f + jump.AirTime * 1.2f;
            animator.SetFloat(OllieTimeParameter, Mathf.Clamp01(phase));
        }
    }
}
