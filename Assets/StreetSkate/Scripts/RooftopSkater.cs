using UnityEngine;

namespace StreetSkate
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed partial class RooftopSkater : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visual;
        [SerializeField] private Collider2D[] rails = System.Array.Empty<Collider2D>();
        [SerializeField] private Collider2D[] barriers = System.Array.Empty<Collider2D>();
        [SerializeField, Min(0.1f)] private float chargeDuration = 0.7f;
        [SerializeField, Min(0.1f)] private float shortJump = 6.6f;
        [SerializeField, Min(0.1f)] private float peakJump = 11.8f;

        public const float ChargePeak = 0.8f;
        public const float ChargePeakTolerance = 0.07f;

        public enum Control { Left, Right, Jump }

        private enum Pose { Coast, Push, Crouch, Ollie, Land, Brake, Fall, Grind }

        private const float TopSpeed = 9.4f;
        private const float MomentumDrag = 0.6f;
        private const float JumpBufferDuration = 0.16f;
        private const float TuckEnterSpeed = 8.25f;
        private const float TuckExitSpeed = 7.4f;
        private static readonly int PoseParameter = Animator.StringToHash("Pose");
        private static readonly int CoastState = Animator.StringToHash("Base Layer.Coast");

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
        private Rigidbody2D body;
        private BoxCollider2D footprint;
        private ContactFilter2D groundFilter;
        private float jumpBuffer;
        private float bufferedJump;
        private float chargeStart;
        private float groundGrace;
        private float landingTime;
        private float approachSpeed;
        private int driveDirection;
        private bool wasGrounded;
        private bool braking;
        private bool crouching;
        private bool speedTuck;
        private bool touchLeft;
        private bool touchRight;
        private bool touchJump;
        private bool keyboardJump;
        private bool acceptingInput;
        private bool paused;
        private Pose currentPose;
        private Vector3 visualScale;

        public float Speed => trackControls ? body.velocity.magnitude : Mathf.Abs(body.velocity.x);
        public bool UsesTrackControls => trackControls;
        public bool IsGuided => activeLoop != null || loopFalling;
        public Vector2 PickupCenter => trackControls
            ? (Vector2)transform.TransformPoint(new Vector3(0f, 0.56f))
            : (Vector2)transform.position + Vector2.up * 0.56f;
        public float FacingDirection { get; private set; } = 1f;
        public Collider2D GrindingRail { get; private set; }
        public bool IsGrinding => GrindingRail != null;
        public bool IsOnDeck { get; private set; }
        public bool IsRiding { get; private set; }
        public bool HitBarrier { get; private set; }
        public bool IsCharging { get; private set; }
        public float JumpCharge => IsCharging ? Mathf.Clamp01((Time.unscaledTime - chargeStart) / chargeDuration) : 0f;
        public bool WantsToRide => ReadDirection() != 0 || trackControls && ReadNoseLift() ||
            IsCharging || jumpBuffer > 0f || Input.GetKey(KeyCode.Space);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            footprint = GetComponent<BoxCollider2D>();
            groundFilter = new ContactFilter2D { useTriggers = false };
            InitializeLoops();
            if (visual == null && animator != null && animator.transform.childCount > 0)
            {
                visual = animator.transform.GetChild(0);
            }

            if (visual != null) visualScale = visual.localScale;
        }

        public void ResetRider(Vector2 spawn)
        {
            IsRiding = false;
            paused = false;
            body.simulated = false;
            ResetTrackMotion();
            body.position = spawn;
            if (trackControls)
            {
                transform.SetPositionAndRotation(spawn, Quaternion.identity);
            }
            else
            {
                transform.position = spawn;
            }
            body.velocity = Vector2.zero;
            GrindingRail = null;
            IsOnDeck = false;
            groundGrace = 0f;
            landingTime = 0f;
            approachSpeed = 0f;
            wasGrounded = false;
            HitBarrier = false;
            ResetRouteMotion();
            ResetFlip();
            CancelControls();
            acceptingInput = true;
            Face(1f);
            SetPose(Pose.Coast);
            if (animator != null && animator.isInitialized) animator.Play(CoastState, 0, 0f);
        }

        public void BeginRide()
        {
            IsRiding = true;
            body.simulated = !paused;
        }

        public void StopRide(bool fell)
        {
            IsRiding = false;
            acceptingInput = false;
            CancelControls();
            body.velocity = Vector2.zero;
            body.simulated = false;
            ReleaseLoop();
            SetLoopHull(false);
            GrindingRail = null;
            IsOnDeck = false;
            SetPose(fell ? Pose.Fall : Pose.Coast);
        }

        public void SetPaused(bool value)
        {
            if (value && !paused && !routeAirborne) routeHasSupport = false;
            paused = value;
            body.simulated = IsRiding && !paused;
            if (paused) CancelControls();
        }

        public void SetTouch(Control control, bool held, bool cancelled = false)
        {
            if (!acceptingInput || paused) return;

            switch (control)
            {
                case Control.Left:
                    touchLeft = held;
                    break;
                case Control.Right:
                    touchRight = held;
                    break;
                case Control.Jump:
                    touchJump = held;
                    if (cancelled && !keyboardJump)
                    {
                        IsCharging = false;
                        jumpBuffer = 0f;
                    }
                    else
                    {
                        ReadJumpInput(touchJump || keyboardJump, Time.unscaledTime);
                    }
                    break;
            }
        }

        private void Update()
        {
            if (!acceptingInput || paused || HitBarrier) return;

            driveDirection = ReadDirection();
            braking = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || ReadNoseLift();
            crouching = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            keyboardJump = Input.GetKey(KeyCode.Space);
            ReadJumpInput(touchJump || keyboardJump, Time.unscaledTime);
        }

        private int ReadDirection()
        {
            bool right = touchRight || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            // v4 A 案：LEFT / LIFT 不再用于反向滑行，统一映射为 BRAKE。
            // @trace MECH-004
            return right ? 1 : 0;
        }

        private void ReadJumpInput(bool held, float now)
        {
            if (IsCharging == held) return;

            IsCharging = held;
            if (held)
            {
                chargeStart = now;
                return;
            }

            QueueJump((now - chargeStart) / chargeDuration);
        }

        private void QueueJump(float charge)
        {
            float peakStart = ChargePeak - ChargePeakTolerance;
            float peakEnd = ChargePeak + ChargePeakTolerance;
            float power = charge < peakStart
                ? Mathf.SmoothStep(0f, 1f, charge / peakStart)
                : Mathf.SmoothStep(1f, 0f, (charge - peakEnd) / (1f - peakEnd));
            bufferedJump = Mathf.Lerp(shortJump, peakJump, power);
            jumpBuffer = JumpBufferDuration;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelControls();
        }

        private void OnApplicationPause(bool suspended)
        {
            if (suspended) CancelControls();
        }

        private void CancelControls()
        {
            driveDirection = 0;
            touchLeft = false;
            touchRight = false;
            touchJump = false;
            keyboardJump = false;
            braking = false;
            crouching = false;
            speedTuck = false;
            IsCharging = false;
            jumpBuffer = 0f;
        }

        private void FixedUpdate()
        {
            if (!IsRiding || paused || HitBarrier) return;

            RooftopLoopTrack loopApproach = trackControls ? FindLoopApproach() : null;
            RooftopWallTrack wall = trackControls ? FindWallTrack() : null;
            if (trackControls) UseApproachHull(loopApproach, wall);
            int contactCount = body.GetContacts(contacts);
            if (trackControls && RideLoop(loopApproach, contactCount))
            {
                ObserveGuidedRoute();
                return;
            }

            if (HasBarrierImpact(contactCount))
            {
                HitBarrier = true;
                return;
            }

            float step = Time.fixedDeltaTime;
            Vector2 velocity = body.velocity;
            Collider2D rail = FindRail(contactCount, out Vector2 normal);
            RooftopLift lift = null;
            bool supported = rail == null && FindDeck(out normal, out lift, wall?.Surface);
            float liftSpeed = lift != null ? lift.VerticalSpeed : 0f;
            float supportSpeed = trackControls ? Vector2.Dot(velocity, normal) : velocity.y;
            bool grounded = rail != null || supported && (wasGrounded || supportSpeed <= liftSpeed + 0.15f);
            Vector2 tangent = trackControls || rail != null ? new Vector2(normal.y, -normal.x) : Vector2.right;
            float speedAlongSurface = Vector2.Dot(velocity, tangent);
            GrindingRail = Mathf.Abs(speedAlongSurface) > 0.7f ? rail : null;
            IsOnDeck = grounded && rail == null;
            ObserveRouteMotion(grounded, rail, wall?.Surface, contactCount);
            groundGrace = wall != null ? 0f : grounded ? 0.11f : Mathf.Max(0f, groundGrace - step);
            landingTime = grounded && !wasGrounded && velocity.y < -1f ? 0.2f : Mathf.Max(0f, landingTime - step);
            wasGrounded = grounded;

            bool turning = wall == null && driveDirection != 0 && velocity.x * driveDirection < -0.15f;
            if (grounded)
            {
                if (wall == null || braking)
                {
                    float targetSpeed = GroundSpeed(speedAlongSurface, step, turning, loopApproach != null);
                    velocity += tangent * (targetSpeed - speedAlongSurface);
                }

                if (lift != null) velocity.y = liftSpeed;
            }
            else if (wall == null && !braking && driveDirection != 0 && velocity.x * driveDirection < 3.8f)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, driveDirection * 3.8f, 8f * step);
            }

            if (jumpBuffer > 0f && groundGrace > 0f)
            {
                ObserveRouteOllie();
                float rampLift = grounded ? Mathf.Clamp(-velocity.x * normal.x / normal.y, 0f, 2.3f) : 0f;
                velocity.y = bufferedJump + rampLift + (grounded ? Mathf.Max(0f, liftSpeed) : 0f);
                GrindingRail = null;
                IsOnDeck = false;
                jumpBuffer = 0f;
                groundGrace = 0f;
                grounded = false;
                wasGrounded = false;
            }

            jumpBuffer = wall != null ? 0f : Mathf.Max(0f, jumpBuffer - step);
            body.velocity = velocity;
            if (grounded && loopApproach != null) BoostLoopApproach(loopApproach, step);
            bool canLift = wall == null || body.position.x >= wall.LaunchLip.x;
            if (trackControls) ApplyNoseLift(grounded, rail, normal, step, canLift);
            approachSpeed = velocity.x;
            if (!trackControls && Mathf.Abs(velocity.x) > 0.18f) Face(Mathf.Sign(velocity.x));
            float speed = Mathf.Abs(velocity.x);
            speedTuck = speed >= (speedTuck ? TuckExitSpeed : TuckEnterSpeed);
            SetPose(SelectPose(grounded, speed, turning));
            RouteSampled?.Invoke(body.position);
        }

        private float GroundSpeed(float speed, float step, bool turning, bool carryLoopSpeed)
        {
            if (braking || turning) return Mathf.MoveTowards(speed, 0f, 17f * step);
            if (IsGrinding) return Mathf.MoveTowards(speed, 0f, 0.18f * step);
            if (driveDirection != 0)
            {
                float targetSpeed = driveDirection * TopSpeed;
                if (speed * driveDirection > TopSpeed)
                {
                    // Pushing sustains cruising speed without erasing momentum from a slope or a loop.
                    return carryLoopSpeed ? speed : Mathf.MoveTowards(speed, targetSpeed, MomentumDrag * step);
                }

                return Mathf.MoveTowards(speed, targetSpeed, 15.5f * step);
            }
            return Mathf.MoveTowards(speed, 0f, (crouching ? 0.38f : 0.72f) * step);
        }

        private bool FindDeck(out Vector2 normal, out RooftopLift lift, Collider2D wallSurface = null)
        {
            lift = null;
            Collider2D supportShape = loopHull != null && loopHull.enabled ? loopHull : footprint;
            int count = supportShape.Cast(Vector2.down, groundFilter, groundHits, 0.095f);
            for (int index = 0; index < count; index++)
            {
                RaycastHit2D hit = groundHits[index];
                float minimumUp = hit.collider == wallSurface ? 0.3f : 0.55f;
                if (hit.normal.y < minimumUp || System.Array.IndexOf(rails, hit.collider) >= 0) continue;

                normal = hit.normal;
                Rigidbody2D support = hit.rigidbody;
                if (support != null && support.bodyType == RigidbodyType2D.Kinematic)
                {
                    support.TryGetComponent(out lift);
                }
                return true;
            }

            normal = Vector2.up;
            return false;
        }

        private Collider2D FindRail(int contactCount, out Vector2 normal)
        {
            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                // Contacts from the effector can include the rider's sides while passing underneath.
                bool deckAboveContact = body.position.y >= contact.point.y - 0.09f;
                if (deckAboveContact && contact.normal.y >= 0.65f && System.Array.IndexOf(rails, contact.collider) >= 0)
                {
                    normal = contact.normal;
                    return contact.collider;
                }
            }

            normal = Vector2.up;
            return null;
        }

        private bool HasBarrierImpact(int contactCount)
        {
            if (Mathf.Abs(approachSpeed) < 2.5f) return false;

            // The solver may zero horizontal velocity on impact, so use the preceding step's approach speed.
            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                if (contact.normal.x * Mathf.Sign(approachSpeed) < -0.55f &&
                    System.Array.IndexOf(barriers, contact.collider) >= 0) return true;
            }

            return false;
        }

        private Pose SelectPose(bool grounded, float speed, bool turning)
        {
            if (IsGrinding) return Pose.Grind;
            if (!grounded) return Pose.Ollie;
            if (landingTime > 0f) return Pose.Land;
            if ((braking || turning) && speed > 0.2f) return Pose.Brake;
            if (IsCharging || crouching || speedTuck) return Pose.Crouch;
            return driveDirection != 0 && speed < TopSpeed - 0.05f ? Pose.Push : Pose.Coast;
        }

        private void Face(float direction)
        {
            FacingDirection = direction;
            if (visual == null) return;

            visual.localScale = new Vector3(Mathf.Abs(visualScale.x) * direction, visualScale.y, visualScale.z);
        }

        private void SetPose(Pose pose)
        {
            if (currentPose == pose) return;

            currentPose = pose;
            if (animator != null && animator.isInitialized) animator.SetInteger(PoseParameter, (int)pose);
        }
    }
}
