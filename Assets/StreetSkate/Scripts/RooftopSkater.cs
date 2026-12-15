using UnityEngine;

namespace StreetSkate
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed partial class RooftopSkater : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visual;
        [SerializeField] private Collider2D[] rails = System.Array.Empty<Collider2D>();
        [SerializeField] private Collider2D[] transferRails = System.Array.Empty<Collider2D>();
        [SerializeField] private Collider2D[] barriers = System.Array.Empty<Collider2D>();
        [SerializeField, Min(0.1f)] private float chargeDuration = 0.7f;
        [SerializeField, Min(0.1f)] private float shortJump = 6.6f;
        [SerializeField, Min(0.1f)] private float peakJump = 11.8f;

        public const float ChargePeak = 0.8f;
        public const float ChargePeakTolerance = 0.07f;

        public enum Control { Left, Right, Jump, Manual }

        private enum Pose { Coast, Push, Crouch, Ollie, Land, Brake, Fall, Grind, Ollie360, Frontflip, Backflip, Kickflip }

        internal const float SkatePace = 1.3f;
        public const float TopSpeed = 11.28f * SkatePace;
        [Header("Jump")]
        [SerializeField, Min(0f)] private float jumpSpeedTransfer = 0.06f;
        [SerializeField, Min(0f)] private float jumpSpeedTransferMax = 1.4f;

        [Header("Slope smoothing")]
        [SerializeField, Tooltip("坡面法线时间平滑系数（越小过渡越柔）")]
        private float slopeNormalSmoothing = 8f;
        [SerializeField, Tooltip("坡折处法向速度的渐进吸收系数")]
        private float slopeNormalAbsorb = 7f;
        [SerializeField, Tooltip("下坡时允许沿法线离地的速度容差，防止被误判腾空")]
        private float groundSupportTolerance = 1.8f;
        [SerializeField, Min(0f), Tooltip("离地超过此秒数才算真实落地，避免坡折抖动触发落地反馈")]
        private float slopeLandingGrace = 0.12f;

        [Header("Ground feel")]
        [SerializeField, Min(0f)] private float momentumDrag = 0.45f;
        [SerializeField, Min(0f)] private float tuckDrag = 0.09f;
        [SerializeField, Min(0f)] private float pushLaunchAccel = 19f;
        [SerializeField, Min(0f)] private float pushCruiseAccel = 7.5f;
        [SerializeField, Range(0f, 1f), Tooltip("按住推蹬时，抵消沿上坡方向的重力比例")]
        private float uphillAssist = 1f;
        [SerializeField, Min(0f)] private float rollingAirDrag = 0.003f;

        [Header("Braking")]
        [SerializeField, Min(0f)] private float brakeLow = 9f;
        [SerializeField, Min(0f)] private float brakeHigh = 18f;

        [Header("Coasting drag")]
        [SerializeField, Min(0f)] private float coastDragBase = 0.42f;
        [SerializeField, Min(0f)] private float coastDragQuad = 0.008f;
        [SerializeField, Range(0f, 1f)] private float coastDragCrouchMult = 0.4f;

        [Header("Landing")]
        [SerializeField, Min(0f)] private float landingSoftSpeed = 7f;
        [SerializeField, Range(0f, 0.5f)] private float landingMaxLoss = 0.09f;
        [SerializeField, Range(0f, 1f)] private float landingMaxLossCap = 0.3f;
        [SerializeField, Range(0f, 1f)] private float landingCrouchAbsorb = 0.22f;
        [SerializeField, Tooltip("板面偏角超过此值（度）时落地损速最大")]
        private float landingAngleCutoff = 85f;
        [SerializeField, Range(0f, 0.5f), Tooltip("角度对齐差时额外损速比例")]
        private float landingAnglePenalty = 0.12f;
        [SerializeField, Range(0f, 1f), Tooltip("总损速比例超过此值时触发失衡")]
        private float landingBailThreshold = 0.42f;
        [SerializeField, Min(0f), Tooltip("触发失衡所需的最低下落速度")]
        private float landingBailImpact = 10f;
        [SerializeField, Min(0.1f), Tooltip("以离地支撑点到着陆点的高度差计算")]
        private float reboundMinDrop = 1.4f;
        [SerializeField, Min(0.1f)] private float reboundFullDrop = 4f;
        [SerializeField, Range(0f, 0.3f)] private float reboundMaxHeight = 0.16f;

        [Header("Hurtbox (damage queries only - never touches physics colliders)")]
        [SerializeField, Range(0.4f, 1f), Tooltip("站立受击高度基准，默认等于地面碰撞体高度")]
        private float standingHurtHeight = 2.038f;
        [SerializeField, Range(0.4f, 0.8f), Tooltip("主动下蹲 / 蓄力下蹲时的受击高度比例")]
        private float crouchHurtHeightRatio = 0.6f;
        [SerializeField, Range(0.4f, 0.9f)] private float chargeHurtHeightRatio = 0.6f;
        [SerializeField, Range(0.4f, 0.9f)] private float tuckHurtHeightRatio = 0.72f;
        [SerializeField, Range(0.4f, 1f)] private float airHurtHeightRatio = 0.9f;
        [SerializeField, Range(0.4f, 1f)] private float grindHurtHeightRatio = 0.78f;
        [SerializeField, Range(0.4f, 1f)] private float transitionHurtHeightRatio = 0.85f;
        [SerializeField, Range(0.85f, 1f)] private float hurtboxWidthRatio = 0.96f;
        [SerializeField, Range(0f, 0.25f), Tooltip("松开下蹲后仍保持低姿态的时间，处理输入/动画/物理更新的时间差")]
        private float lowPoseReleaseGrace = 0.12f;

        [Header("Air gravity (multipliers)")]
        [SerializeField, Min(0f)] private float apexBand = 2f;
        [SerializeField, Min(0.1f)] private float apexGravity = 0.8f;
        [SerializeField, Min(0.1f)] private float fallGravity = 1.2f;
        [SerializeField, Min(0.1f)] private float fastFallGravity = 1.45f;
        private const float TuckEnterSpeed = 8.25f * SkatePace;
        private const float TuckExitSpeed = 7.4f * SkatePace;
        private static readonly int PoseParameter = Animator.StringToHash("Pose");
        private static readonly int CoastState = Animator.StringToHash("Base Layer.Coast");

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
        private Rigidbody2D body;
        private BoxCollider2D footprint;
        private ContactFilter2D groundFilter;
        private float approachSpeed;
        private Vector2 smoothedNormal = Vector2.up;
        private bool slopeSettled;
        private Vector2 approachVelocity;
        private float lastDeckHeight;
        private bool hasDeckHeight;
        private bool landingRebound;
        private float assistedLandingSpeed;
        private int driveDirection;
        private bool wasGrounded;
        private bool braking;
        private bool crouching;
        private bool speedTuck;
        private bool touchLeft;
        private bool touchRight;
        private bool touchJump;
        private bool keyboardJump;
        private bool jumpButtonHeld;
        private bool acceptingInput;
        private bool paused;
        private Pose currentPose;
        private float lowPoseHold;
        private bool brakeTutorialPaused;

        internal enum HurtPose { Standing, Crouch, Charge, Tuck, Air, Grind, Transition }

        internal event System.Action<Vector2> RouteSampled;
        internal event System.Action OllieLaunched;
        internal event System.Action<float> BoardLanded;

        public float Speed => trackControls ? body.velocity.magnitude : Mathf.Abs(body.velocity.x);
        public bool UsesTrackControls => trackControls;
        public bool IsGuided => activeLoop != null || loopFalling;
        public Vector2 PickupCenter => trackControls
            ? body.GetRelativePoint(trackBoardOffset + Vector2.up * 0.56f)
            : (Vector2)transform.position + Vector2.up * 0.56f;
        public Vector2 TrackPosition => body.GetRelativePoint(trackBoardOffset);
        public float FacingDirection { get; private set; } = 1f;
        public Collider2D GrindingRail { get; private set; }
        public bool IsGrinding => GrindingRail != null;
        public bool IsOnDeck { get; private set; }
        internal RooftopDistrictArt DistrictArt { get; set; }
        internal RooftopSurface CurrentSurface { get; private set; }
        internal bool RelayBoost { get; set; }
        internal float HorizontalSpeed => body.velocity.x;
        public bool IsRiding { get; private set; }
        public bool HitBarrier { get; private set; }

        internal bool IsHoldingBrake => braking;
        internal bool IsHoldingJump => jumpButtonHeld;

        private Vector2 pendingSpringLaunch;

        internal void QueueSpringLaunch(Vector2 launchVelocity)
        {
            pendingSpringLaunch = launchVelocity;
        }

        private bool TryLaunchSpring(ref Vector2 velocity)
        {
            if (pendingSpringLaunch.y <= 0f) return false;

            velocity = pendingSpringLaunch;
            pendingSpringLaunch = Vector2.zero;
            jump.ClearInput();
            return true;
        }

        internal void ApplyWind(Vector2 acceleration)
        {
            body.AddForce(acceleration * body.mass);
        }

        internal void StabilizeJumpCharge()
        {
            jump.StabilizeCharge(ChargePeak);
        }

        internal void TripHazard()
        {
            HitBarrier = true;
        }

        /// <summary>
        /// 统一的低姿态查询：主动下蹲、蓄力下蹲、高速压低与短暂释放缓冲都算合法低姿态。
        /// 只用于决定受击范围与通道净空，绝不作为免伤开关。
        /// </summary>
        internal bool LowPoseInput => crouching || IsCharging || speedTuck || currentPose == Pose.Crouch;
        internal bool IsLowPose => LowPoseInput || lowPoseHold > 0f;

        internal HurtPose CurrentHurtPose
        {
            get
            {
                if (jump.IsAirborne) return HurtPose.Air;
                if (IsGrinding) return HurtPose.Grind;
                if (IsCharging) return HurtPose.Charge;
                if (crouching || lowPoseHold > 0f) return HurtPose.Crouch;
                if (speedTuck) return HurtPose.Tuck;
                if (currentPose == Pose.Land || currentPose == Pose.Fall || !IsOnDeck) return HurtPose.Transition;
                return HurtPose.Standing;
            }
        }

        internal float HurtboxHeightScale => CurrentHurtPose switch
        {
            HurtPose.Crouch => crouchHurtHeightRatio,
            HurtPose.Charge => chargeHurtHeightRatio,
            HurtPose.Tuck => tuckHurtHeightRatio,
            HurtPose.Air => airHurtHeightRatio,
            HurtPose.Grind => grindHurtHeightRatio,
            HurtPose.Transition => transitionHurtHeightRatio,
            _ => 1f
        };

        /// <summary>
        /// 机关伤害专用的世界 AABB。以脚底（旋转后的最低点）为锚点向上生长，
        /// 下蹲时不会被"从身体中心等比缩放"抬离地面；不读写任何物理碰撞体。
        /// </summary>
        internal Rect Hurtbox
        {
            get
            {
                Vector2 center = body.GetRelativePoint(footprint.offset);
                Vector2 x = body.GetRelativeVector(Vector2.right * (footprint.size.x * 0.5f));
                Vector2 y = body.GetRelativeVector(Vector2.up * (footprint.size.y * 0.5f));
                Vector2 extent = new Vector2(Mathf.Abs(x.x) + Mathf.Abs(y.x), Mathf.Abs(x.y) + Mathf.Abs(y.y));
                float bottom = center.y - extent.y;
                float width = extent.x * 2f * hurtboxWidthRatio;
                float height = standingHurtHeight * HurtboxHeightScale;
                return Rect.MinMaxRect(center.x - width * 0.5f, bottom,
                    center.x + width * 0.5f, bottom + height);
            }
        }

        internal bool IntersectsOverhead(Bounds obstacle)
        {
            Rect box = Hurtbox;
            return box.yMax > obstacle.min.y && box.yMin < obstacle.max.y;
        }

#if UNITY_EDITOR
        public Rect DebugHurtbox => Hurtbox;
        public bool DebugLowPose => IsLowPose;
        public string DebugHurtPose => CurrentHurtPose.ToString();
#endif

        public bool WantsToRide => ReadDirection() != 0 || trackControls && ReadNoseLift() ||
            IsCharging || jump.HasBufferedJump || Input.GetKey(KeyCode.Space);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            footprint = GetComponent<BoxCollider2D>();
            ConfigureBody();
            groundFilter = new ContactFilter2D { useTriggers = false };
            InitializeLoops();
            if (visual == null && animator != null && animator.transform.childCount > 0)
            {
                visual = animator.transform.GetChild(0);
            }

            InitializeTrickVisuals();
            InitializeJumpAnimator();
            ApplyRiderPalette();
            ApplyWorkshopEquipment();
        }

        private void ApplyRiderPalette()
        {
            if (visual == null) return;
            // Keep the rear limbs in shadow even on bright roofs. No material instances.
            void Tint(string part, Color32 tint)
            {
                if (visual.Find(part)?.GetComponent<SpriteRenderer>() is SpriteRenderer sprite)
                    sprite.color = tint;
            }
            var jacket = new Color32(255, 201, 160, 255);
            Tint("Shirt", jacket);
            Tint("Front upper", jacket);
            Tint("Back upper", new Color32(199, 146, 137, 255));
            Tint("Back shoe", new Color32(154, 175, 204, 255));
            Tint("Front shoe", new Color32(255, 252, 238, 255));
            Tint("Deck", new Color32(255, 239, 174, 255));
        }

        /// <summary>
        /// 切换碰撞体后恢复对应的质心与旋转设置。
        /// </summary>
        private void ConfigureBody()
        {
            if (body == null) return;
            Transform rotationPos = transform.Find("RotationPos");
            Vector2 airCenter = rotationPos != null ? (Vector2)rotationPos.localPosition : riderCenterOfMass;
            // 圆形接地碰撞体的法向力穿过圆心，坡面折点不会把板头撬起。
            body.centerOfMass = railSchoolGroundHull != null && railSchoolGroundHull.enabled
                ? railSchoolGroundHull.offset
                : airCenter;
            if (railSchoolMotion && loopHull != null && loopHull.enabled) body.centerOfMass = loopHull.offset;
            body.angularDrag = spinAngularDrag;
            // 非轨道场景沿用 prefab 的 FreezeRotation，避免改变它们的既有行为。
            if (trackControls) body.freezeRotation = false;
        }

        public void ResetRider(Vector2 spawn)
        {
            jump.Reset();
            playedStandardMotions = 0;
            lastSupportedJumpPosition = spawn;
            flightStart = spawn;
            flightCharge = -1f;
            IsRiding = false;
            paused = false;
            body.simulated = false;
            SetRailSchoolGroundHull(false);
            ConfigureBody();
            smoothedNormal = Vector2.up;
            slopeSettled = false;
            approachVelocity = Vector2.zero;
            ResetTrackMotion();
            spawn -= trackBoardOffset;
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
            body.angularVelocity = 0f;
            GrindingRail = null;
            IsOnDeck = false;
            CurrentSurface = RooftopSurface.Dry;
            approachSpeed = 0f;
            hasDeckHeight = false;
            landingRebound = false;
            assistedLandingSpeed = 0f;
            railSchoolBrake = 0f;
            wasGrounded = false;
            HitBarrier = false;
            pendingSpringLaunch = Vector2.zero;
            FlipBailed = false;
            CancelControls();
            acceptingInput = true;
            FacingDirection = 1f;
            ApplyVisualFacing();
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
            jump.YieldToTrack();
            loopFalling = false;
            assistedLandingSpeed = 0f;
            ApplyVisualFacing();
            IsRiding = false;
            acceptingInput = false;
            CancelControls();
            body.velocity = Vector2.zero;
            body.simulated = false;
            ReleaseLoop();
            SetLoopHull(false);
            GrindingRail = null;
            IsOnDeck = false;
            CurrentSurface = RooftopSurface.Dry;
            SetPose(fell ? Pose.Fall : Pose.Coast);
        }

        public void SetPaused(bool value)
        {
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
                    braking = ReadBrake();
                    break;
                case Control.Right:
                    touchRight = held;
                    driveDirection = ReadDirection();
                    break;
                case Control.Manual:
                    SetManualInput(held, touch: true);
                    break;
                case Control.Jump:
                    touchJump = held;
                    if (cancelled && !keyboardJump)
                    {
                        jumpButtonHeld = false;
                        CancelStreetLineInput();
                        jump.ClearInput();
                    }
                    else
                    {
                        SetJumpInput();
                    }
                    break;
            }
        }

        private void Update()
        {
            ReadControls();
            // 松开下蹲后短暂保持低姿态，覆盖输入采样 / 动画过渡 / FixedUpdate 之间的时间差。
            // 按住时立即生效（零延迟）；松开后最多保持 lowPoseReleaseGrace 秒，不构成免伤。
            lowPoseHold = LowPoseInput ? lowPoseReleaseGrace : Mathf.Max(0f, lowPoseHold - Time.deltaTime);
        }

        private void ReadControls()
        {
            if (!acceptingInput || paused || HitBarrier) return;
            driveDirection = ReadDirection();
            braking = ReadBrake();
            crouching = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            keyboardJump = Input.GetKey(KeyCode.Space);
            if (ManualSurface != null) SetManualInput(Input.GetKey(KeyCode.E), touch: false);
            SetJumpInput();
        }

        private void SetJumpInput()
        {
            bool held = touchJump || keyboardJump;
            bool pressed = held && !jumpButtonHeld;
            jumpButtonHeld = held;
            if (pressed && CanCatchStreetLine) streetLineArmed = true;
            if (!held && (streetLineArmed || OnStreetLine))
            {
                streetLineArmed = false;
                ReleaseStreetLine(true, true);
            }
            jump.SetJumpHeld(held, Time.time, chargeDuration, IsGuided || OnStreetLine, body.velocity.y < 0f);
        }

        internal void BeginDuctTutorialCharge()
        {
            if (!jumpButtonHeld || (jump.IsCharging && !jump.HasBufferedJump)) return;

            // A release during the tutorial can queue an ollie while physics is paused.
            jump.ClearInput();
            SetJumpInput();
        }

        internal void StopOnTutorialPad(float boardX)
        {
            body.position += Vector2.right * (boardX - TrackPosition.x);
            body.velocity = Vector2.zero;
            approachVelocity = Vector2.zero;
            approachSpeed = 0f;
            speedTuck = false;
            SetPose(Pose.Coast);
        }

        internal void SetBrakeTutorialPaused(bool value)
        {
            brakeTutorialPaused = value;
            jump.ClearInput();
        }

        private int ReadDirection()
        {
            bool right = touchRight || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            // v4 A 案：LEFT / LIFT 不再用于反向滑行，统一映射为 BRAKE。
            // @trace MECH-004
            return right ? 1 : 0;
        }

        private bool ReadBrake()
        {
            return ReadNoseLift() || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelControls();
        }

        private void OnApplicationPause(bool suspended)
        {
            if (suspended) CancelControls();
        }

        private void OnDisable()
        {
            if (body == null) return;

            jump.YieldToTrack();
            CancelControls();
            ApplyVisualFacing();
        }

        private void CancelControls()
        {
            driveDirection = 0;
            touchLeft = false;
            touchRight = false;
            touchJump = false;
            keyboardJump = false;
            jumpButtonHeld = false;
            previousBrakeHeld = false;
            braking = false;
            crouching = false;
            speedTuck = false;
            lowPoseHold = 0f;
            ResetManual();
            CancelStreetLineInput();
            jump.ClearInput();
        }

        private void FixedUpdate()
        {
            if (!IsRiding || paused || brakeTutorialPaused || HitBarrier || FlipBailed || LoopFallImpact) return;

            float step = Time.fixedDeltaTime;
            if (HandleStreetLine(step)) return;

            SupportedDeck = null;
            ResolveJumpAnimation();
            bool brakeHeld = ReadBrake();
            bool wasLoopFalling = loopFalling;
            RooftopLoopTrack loopApproach = trackControls ? FindLoopApproach() : null;
            RooftopWallTrack wall = trackControls ? FindWallTrack() : null;
            if (trackControls) UseApproachHull(loopApproach, wall);
            int contactCount = body.GetContacts(contacts);
            if (trackControls && RideLoop(loopApproach, contactCount, brakeHeld))
            {
                hasDeckHeight = false;
                landingRebound = false;
                CurrentSurface = RooftopSurface.Dry;
                if (loopFalling)
                {
                    jump.UpdateSupport(false, false, JumpBoardPosition.y, body.velocity.y, false, step);
                    UpdateAirTrick(!LoopFallImpact, brakeHeld, !wasLoopFalling, body.velocity);
                    SetPose(SelectAirPose());
                }
                else
                {
                    jump.YieldToTrack();
                    previousBrakeHeld = brakeHeld;
                }
                RouteSampled?.Invoke(TrackPosition);
                return;
            }

            if (HasBarrierImpact(contactCount))
            {
                HitBarrier = true;
                jump.YieldToTrack();
                ApplyVisualFacing();
                return;
            }

            Vector2 velocity = body.velocity;
            Collider2D rail = FindRail(contactCount, out Vector2 rawNormal);
            if (GrindingRail != null && rail == null) fallingFromRail = true;

            RooftopLift lift = null;
            Collider2D deck = null;
            bool supported = rail == null && (railSchoolMotion
                ? FindRailSchoolDeck(contactCount, step, out rawNormal, out deck)
                : FindDeck(out rawNormal, out lift, wall?.Surface));

            // ── 坡面法线时间平滑 ──
            // 赛道坡道由 0.28 单位一段的折线构成，逐段法线是离散跳变的；旧代码每帧
            // 直接换 tangent 并硬性重定向速度，坡顶 / 坡底就像压过一次减速带。
            Vector2 previousNormal = smoothedNormal;
            Vector2 normal = rawNormal;
            if (rail != null || supported)
            {
                float blend = slopeSettled ? 1f - Mathf.Exp(-slopeNormalSmoothing * step) : 1f;
                smoothedNormal = Vector2.Lerp(smoothedNormal, rawNormal, blend).normalized;
                if (smoothedNormal.sqrMagnitude < 0.01f) smoothedNormal = Vector2.up;
                slopeSettled = true;
                normal = smoothedNormal;
            }
            else
            {
                slopeSettled = false;
                smoothedNormal = Vector2.up;
            }

            if (deck is BoxCollider2D) deck.TryGetComponent(out lift);
            float liftSpeed = lift != null ? lift.VerticalSpeed : 0f;
            float supportSpeed = trackControls ? Vector2.Dot(velocity, normal) : velocity.y;
            // 下坡时水平速度在新法线上有正的离地分量，旧阈值 0.15 会把角色误判为腾空，
            // 下一帧又立刻「落地」触发冲击损速 —— 这是减速带感的第二个来源。
            float supportTolerance = groundSupportTolerance
                + Mathf.Abs(normal.x) * Mathf.Abs(velocity.x) * 0.85f;
            // 离地宽限用于缓冲起跳，失去支撑时进入空中状态。
            // 起跳后探针短暂仍能扫到原地面，沿法线远离地面时继续起跳。
            bool leavingOllie = jump.LaunchedOllie && jump.AirTime < 0.1f && supportSpeed > liftSpeed + 0.05f;
            bool leavingRebound = landingRebound && Vector2.Dot(velocity, rawNormal) > liftSpeed + 0.05f;
            bool leavingLaunch = assistedLandingSpeed > 0f && velocity.y > 0f;
            bool leavingDeck = leavingOllie || leavingRebound || leavingLaunch;
            bool grounded = rail != null || supported && !leavingDeck &&
                (wasGrounded || supportSpeed <= liftSpeed + supportTolerance);
            if (grounded) fallingFromRail = false;

            // 只有真正离地一段时间才算落地：坡折处 1–2 帧的接触抖动不再扣速度、不切落地动画。
            bool wasAirborne = jump.IsAirborne;
            bool landed = grounded && wasAirborne;
            bool launchedOllie = jump.LaunchedOllie;
            float flightTime = jump.AirTime;
            Vector2 jumpPosition = JumpBoardPosition;
            if (grounded)
            {
                lastSupportedJumpPosition = jumpPosition;
            }
            else if (!wasAirborne && !landingRebound)
            {
                flightStart = lastSupportedJumpPosition;
                flightCharge = -1f;
            }
            bool freshLanding = grounded && !wasGrounded && !landingRebound && jump.AirTime >= slopeLandingGrace;
            float impactSpeed = freshLanding ? Mathf.Max(0f, -Vector2.Dot(approachVelocity, normal)) : 0f;
            float deckHeight = JumpBoardPosition.y;
            float drop = hasDeckHeight ? lastDeckHeight - deckHeight : 0f;
            bool highLanding = freshLanding && impactSpeed > 2.5f && approachVelocity.y < 0f &&
                drop >= reboundMinDrop && rail == null && wall == null && lift == null && !wasLoopFalling;
            if (railSchoolMotion && CheckBodyFirstImpact(contactCount)) return;
            if (landed && !wasLoopFalling && IsBackflipPose && IsLandingMisaligned(rawNormal))
            {
                ReportBadLanding();
                return;
            }
            if (trackControls && freshLanding)
            {
                float landingAngle = Mathf.Atan2(-rawNormal.x, rawNormal.y) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(body.rotation, landingAngle)) >= 90f)
                {
                    ReportBadLanding();
                    return;
                }
            }
            if (freshLanding && impactSpeed > 1f) BoardLanded?.Invoke(impactSpeed);
            AirTrick caughtTrick = landed ? CatchAutomaticTrick() : AirTrick.None;

            bool turning = wall == null && driveDirection != 0 && velocity.x * driveDirection < -0.15f;
            float targetBrake = grounded && (braking || turning) ? 1f : 0f;
            railSchoolBrake = Mathf.MoveTowards(railSchoolBrake, targetBrake, step * (targetBrake > 0f ? 10f : 20f));

            Vector2 tangent = trackControls || rail != null ? new Vector2(normal.y, -normal.x) : Vector2.right;
            float speedAlongSurface = Vector2.Dot(velocity, tangent);
            if (rail != null && railSchoolBrake <= 0f)
            {
                // Keep entry momentum through the contact solve and carry it along inclined rails.
                Vector2 previousTangent = new Vector2(previousNormal.y, -previousNormal.x);
                bool wasOnRail = wasGrounded && !IsOnDeck;
                float carriedSpeed = wasOnRail ? Vector2.Dot(approachVelocity, previousTangent) : approachVelocity.x;
                if (Mathf.Abs(carriedSpeed) > Mathf.Abs(speedAlongSurface) && carriedSpeed * speedAlongSurface >= 0f)
                {
                    velocity += tangent * (carriedSpeed - speedAlongSurface);
                    speedAlongSurface = carriedSpeed;
                }
            }

            GrindingRail = Mathf.Abs(speedAlongSurface) > 0.7f ? rail : null;
            IsOnDeck = grounded && rail == null;
            SupportedDeck = IsOnDeck ? deck : null;
            CurrentSurface = IsOnDeck && wall == null && DistrictArt != null
                ? DistrictArt.SurfaceAt(TrackPosition)
                : RooftopSurface.Dry;
            if (grounded)
            {
                landingRebound = false;
                hasDeckHeight = true;
                lastDeckHeight = deckHeight;
            }
            bool playLanding = landed && (impactSpeed > 2.5f || jump.LaunchedOllie || wasLoopFalling) &&
                animator != null && animator.HasState(0, LandState);
            jump.UpdateSupport(grounded || landingRebound, wall == null, deckHeight, velocity.y, playLanding, step);
            bool alreadyGrounded = wasGrounded;
            wasGrounded = grounded;

            if (grounded)
            {
                if (wall == null && impactSpeed > landingSoftSpeed)
                {
                    // 落地缓冲：综合下落速度 + 板面与坡面的对齐角度。
                    // 对齐越好（angleError 小）保留越多速度；歪了多损速。
                    float slopeDeg = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
                    float angleError = Mathf.Abs(Mathf.DeltaAngle(body.rotation, slopeDeg));
                    float alignFactor = Mathf.Clamp01(1f - angleError / landingAngleCutoff);
                    // 下蹲/蓄力姿态吸收冲击，站直硬着陆损速更多
                    float absorb = crouching || IsCharging ? landingCrouchAbsorb : 1f;
                    float impactLoss = Mathf.Clamp01((impactSpeed - landingSoftSpeed) / 10f) * landingMaxLoss * absorb;
                    // 对齐差的部分叠加额外损速
                    float angleLoss = (1f - alignFactor) * landingAnglePenalty;
                    float totalLoss = Mathf.Min(impactLoss + angleLoss, landingMaxLossCap);
                    if (!highLanding && rail == null)
                    {
                        float lost = Mathf.Max(0f, speedAlongSurface) * totalLoss;
                        velocity -= tangent * lost;
                        speedAlongSurface -= lost;
                    }

                    // 严重歪斜 + 高速 => 触发失衡标记，让上层判定摔倒
                    if (totalLoss >= landingBailThreshold && impactSpeed > landingBailImpact)
                    {
                        HitBarrier = true;
                    }
                }

                if (highLanding && !HitBarrier)
                {
                    // 恢复碰撞解算前的水平速度，沿实际坡面接续滑行。
                    velocity = new Vector2(approachVelocity.x, -approachVelocity.x * rawNormal.x / rawNormal.y);
                }
                else if (wall == null || braking)
                {
                    float targetSpeed = GroundSpeedAlongSurface(speedAlongSurface, step, loopApproach != null,
                        wall == null && lift == null, rail != null);
                    velocity += tangent * (targetSpeed - speedAlongSurface);

                    // 坡折时速度仍沿旧方向，会在新法线上留下离地分量；
                    // 渐进吸收（而非一帧清零）让贴坡连续，不再「咯噔」一下。
                    float leavingSpeed = Vector2.Dot(velocity, normal);
                    if (leavingSpeed > 0f)
                    {
                        velocity -= normal * leavingSpeed * Mathf.Clamp01(slopeNormalAbsorb * step);
                    }
                }

                if (wall != null && wall.LaunchReady && wall.BoostSpeed > 0f && driveDirection > 0 && !braking)
                {
                    Vector2 boostTangent = new Vector2(rawNormal.y, -rawNormal.x);
                    float speedOnRamp = Vector2.Dot(velocity, boostTangent);
                    float boosted = Mathf.MoveTowards(speedOnRamp, wall.BoostSpeed, 32f * step);
                    velocity += boostTangent * (boosted - speedOnRamp);
                }

                if (lift != null) velocity.y = liftSpeed;
            }
            else if (wall == null && !braking && driveDirection != 0 && velocity.x * driveDirection < 3.8f)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, driveDirection * 3.8f, 8f * step);
            }

            if (landed && !HitBarrier)
            {
                if (assistedLandingSpeed > 0f)
                {
                    if (rail == null) velocity.x = Mathf.Min(velocity.x, assistedLandingSpeed);
                    assistedLandingSpeed = 0f;
                    highLanding = false;
                }

                jump.ResolveLanding(ScoreAirTrick);
                if (caughtTrick == AirTrick.Frontflip) ScoreAirTrick(caughtTrick);
                else ReportAirTrick(caughtTrick, BoardTrickCaught);
                float alignment = Mathf.Atan2(-rawNormal.x, rawNormal.y) * Mathf.Rad2Deg;
                float alignmentError = Mathf.Abs(Mathf.DeltaAngle(body.rotation, alignment));
                bool onRoof = rail == null && wall == null && !wasLoopFalling && flightTime >= 0.25f;
                FlightLanded?.Invoke(new FlightLanding(flightStart, jumpPosition, launchedOllie ? flightCharge : -1f,
                    alignmentError, Mathf.Abs(velocity.x), onRoof));
            }

            bool launchedThisStep = !HitBarrier &&
                (TryLaunchSpring(ref velocity) || TryAssistedLaunch(wall, SupportedDeck, step, ref velocity) ||
                    TryLaunchJump(ref velocity, normal, grounded, liftSpeed));
            if (launchedThisStep || highLanding && !HitBarrier && reboundMaxHeight > 0f)
            {
                landingRebound = !launchedThisStep;
                if (landingRebound)
                {
                    float rebound = Mathf.InverseLerp(reboundMinDrop, Mathf.Max(reboundMinDrop + 0.01f, reboundFullDrop), drop);
                    float height = reboundMaxHeight * Mathf.Lerp(0.45f, 1f, rebound);
                    velocity.y += Mathf.Sqrt(2f * GravityMagnitude * height);
                }
                GrindingRail = null;
                IsOnDeck = false;
                SupportedDeck = null;
                CurrentSurface = RooftopSurface.Dry;
                grounded = false;
                wasGrounded = false;
            }

            if (grounded && alreadyGrounded && wall == null && lift == null && rail == null && !IsGuided)
            {
                AssistUphill(ref velocity, rawNormal, contactCount);
                if (railSchoolMotion) FollowUphillCurve(ref velocity, rawNormal, contactCount, step);
            }

            if (!grounded && wall == null && !IsGuided)
            {
                velocity.y += AirGravityBias(velocity.y) * step;
                // 允许原地起跳后再按前进，保留高速飞渡和机关发射的惯性。
                if (jump.LaunchedOllie && driveDirection > 0 && !brakeHeld && assistedLandingSpeed <= 0f)
                {
                    float airCap = equippedTopSpeed * 0.75f;
                    if (velocity.x < airCap)
                    {
                        velocity.x = Mathf.MoveTowards(velocity.x, airCap, pushLaunchAccel * accelerationScale * 0.55f * step);
                    }
                }
            }

            UpdateManual(step, velocity.x);
            jump.AgeJumpBuffer(step);
            if (railSchoolMotion)
                SetRailSchoolGroundHull((grounded || landingRebound) && rail == null && (loopHull == null || !loopHull.enabled));
            body.velocity = velocity;
            approachVelocity = velocity;
            if (grounded && loopApproach != null) BoostLoopApproach(loopApproach, step);
            bool freeAir = !grounded && !landingRebound && !IsGuided;
            UpdateAirTrick(freeAir && assistedLandingSpeed <= 0f, brakeHeld, !wasAirborne, velocity);
            ApplyBoardAlignment(grounded, normal, rawNormal, step);
            approachSpeed = velocity.x;
            if (!trackControls && Mathf.Abs(velocity.x) > 0.18f) FacingDirection = Mathf.Sign(velocity.x);
            float speed = Mathf.Abs(velocity.x);
            speedTuck = speed >= (speedTuck ? TuckExitSpeed : TuckEnterSpeed);
            SetPose(SelectPose(speed, turning));
            RouteSampled?.Invoke(TrackPosition);
        }

        /// <summary>
        /// 空中重力偏置：顶点悬停 + 下落加重 + 下蹲速降。
        /// 参数按峰值跳（0.908s 滞空）校准，总滞空时间与旧模型相差约 1%，关卡缺口跨度不变。
        /// </summary>
        private float AirGravityBias(float verticalSpeed)
        {
            float multiplier;
            if (Mathf.Abs(verticalSpeed) < apexBand)
            {
                multiplier = apexGravity;
            }
            else if (verticalSpeed < 0f)
            {
                multiplier = crouching && assistedLandingSpeed <= 0f ? fastFallGravity : fallGravity;
            }
            else
            {
                multiplier = 1f;
            }

            return -GravityMagnitude * (multiplier - 1f);
        }

        private bool FindDeck(out Vector2 normal, out RooftopLift lift, Collider2D wallSurface = null)
        {
            lift = null;
            int count = SupportHull.Cast(Vector2.down, groundFilter, groundHits, DeckProbeDistance);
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
            Vector2 board = TrackPosition;
            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                // Contacts from the effector can include the rider's sides while passing underneath.
                bool deckAboveContact = board.y >= contact.point.y - 0.09f;
                if (deckAboveContact && contact.normal.y >= 0.65f && System.Array.IndexOf(rails, contact.collider) >= 0)
                {
                    normal = contact.normal;
                    return contact.collider;
                }
            }

            // Keep an established transfer grind stable through a brief contact gap.
            if (GrindingRail != null && body.velocity.y < 1f && System.Array.IndexOf(transferRails, GrindingRail) >= 0)
            {
                PhysicsScene2D physics = gameObject.scene.GetPhysicsScene2D();
                int hitCount = physics.Raycast(board + Vector2.up * 0.05f, Vector2.down, 0.16f * railSupportScale,
                    groundFilter, groundHits);
                for (int index = 0; index < hitCount; index++)
                {
                    RaycastHit2D hit = groundHits[index];
                    if (hit.collider != GrindingRail || hit.distance <= 0f || hit.normal.y < 0.65f) continue;

                    normal = hit.normal;
                    return GrindingRail;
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

        private Pose SelectPose(float speed, bool turning)
        {
            if (IsGrinding) return Pose.Grind;
            if (jump.IsAirborne) return SelectAirPose();
            if (jump.ShowingLanding) return Pose.Land;
            if ((braking || turning) && speed > 0.2f) return Pose.Brake;
            if (IsCharging || crouching || speedTuck) return Pose.Crouch;
            return driveDirection != 0 && speed < equippedTopSpeed - 0.05f ? Pose.Push : Pose.Coast;
        }

        private void SetPose(Pose pose)
        {
            if (currentPose == pose) return;

            currentPose = pose;
            if (animator != null && animator.isInitialized) animator.SetInteger(PoseParameter, (int)pose);
        }
    }
}
