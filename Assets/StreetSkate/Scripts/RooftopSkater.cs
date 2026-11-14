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

        public const float TopSpeed = 11.28f;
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
        [SerializeField, Min(0f), Tooltip("离地超过此秒数才算真实落地，避免坡折抖动触发落地损速")]
        private float slopeLandingGrace = 0.12f;
        [SerializeField, Tooltip("上坡重力损失平滑系数（越小响应越慢）")]
        private float uphillSmoothRate = 5f;

        [Header("Ground feel")]
        [SerializeField, Min(0f)] private float momentumDrag = 0.45f;
        [SerializeField, Min(0f)] private float tuckDrag = 0.09f;
        [SerializeField, Min(0f)] private float pushLaunchAccel = 19f;
        [SerializeField, Min(0f)] private float pushCruiseAccel = 7.5f;
        [SerializeField, Range(0f, 1.5f)] private float uphillAssist = 0.9f;
        [SerializeField, Min(0f)] private float rollingAirDrag = 0.003f;

        [Header("Braking")]
        [SerializeField, Min(0f)] private float brakeLow = 9f;
        [SerializeField, Min(0f)] private float brakeHigh = 18f;

        [Header("Coasting drag")]
        [SerializeField, Min(0f)] private float coastDragBase = 0.42f;
        [SerializeField, Min(0f)] private float coastDragQuad = 0.008f;
        [SerializeField, Range(0f, 1f)] private float coastDragCrouchMult = 0.4f;

        [Header("Rail / grind")]
        [SerializeField, Min(0f)] private float grindDrag = 0.15f;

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

        [Header("Air gravity (multipliers)")]
        [SerializeField, Min(0f)] private float apexBand = 2f;
        [SerializeField, Min(0.1f)] private float apexGravity = 0.8f;
        [SerializeField, Min(0.1f)] private float fallGravity = 1.2f;
        [SerializeField, Min(0.1f)] private float fastFallGravity = 1.45f;
        private const float JumpBufferDuration = 0.18f;
        private const float QuietOllieSpeed = 3f;
        private const float TuckEnterSpeed = 8.25f;
        private const float TuckExitSpeed = 7.4f;
        private static readonly int PoseParameter = Animator.StringToHash("Pose");
        private static readonly int OllieTimeParameter = Animator.StringToHash("OllieTime");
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
        private float smoothedUphillLoss;
        private Vector2 smoothedNormal = Vector2.up;
        private bool slopeSettled;
        private float airborneTime;
        private float ollieDuration;
        private bool suppressOllieShake;
        private bool hasOllieTimeParameter;
        private Vector2 approachVelocity;
        private int hurdleIndex;
        private int driveDirection;
        private bool wasGrounded;
        private bool braking;
        private bool crouching;
        private bool speedTuck;
        private bool touchLeft;
        private bool touchRight;
        private bool touchJump;
        private bool keyboardJump;
        private bool jumpHeld;
        private bool forwardFlipHeld;
        private bool acceptingInput;
        private bool paused;
        private float landingSquash;
        private Pose currentPose;
        private Vector3 visualScale;

        internal event System.Action<float> Impact;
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
            ConfigureBody();
            groundFilter = new ContactFilter2D { useTriggers = false };
            InitializeLoops();
            if (visual == null && animator != null && animator.transform.childCount > 0)
            {
                visual = animator.transform.GetChild(0);
            }

            if (visual != null) visualScale = visual.localScale;
            if (animator != null)
            {
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    if (parameter.nameHash == OllieTimeParameter) hasOllieTimeParameter = true;
            }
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
            RestoreBoardPose();
            trickInAir = false;
            IsRiding = false;
            paused = false;
            body.simulated = false;
            SetRailSchoolGroundHull(false);
            ConfigureBody();
            smoothedNormal = Vector2.up;
            slopeSettled = false;
            airborneTime = 0f;
            ollieDuration = 0f;
            suppressOllieShake = false;
            approachVelocity = Vector2.zero;
            ResetTrackMotion();
            spawn -= trackBoardOffset;
            hurdleIndex = 0;
            while (hurdleIndex < barriers.Length &&
                (barriers[hurdleIndex] == null || barriers[hurdleIndex].transform.position.x + 1f < spawn.x)) hurdleIndex++;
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
            smoothedUphillLoss = 0f;
            railSchoolBrake = 0f;
            wasGrounded = false;
            HitBarrier = false;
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
            RestoreBoardPose();
            trickInAir = false;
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
                        jumpHeld = false;
                        forwardFlipHeld = false;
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
            RestoreBoardPose();
            if (!acceptingInput || paused || HitBarrier) return;

            driveDirection = ReadDirection();
            braking = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || ReadNoseLift();
            crouching = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            keyboardJump = Input.GetKey(KeyCode.Space);
            ReadJumpInput(touchJump || keyboardJump, Time.unscaledTime);
            ApplyLandingSquash(Time.deltaTime);
        }

        /// <summary>落地瞬间的轻微压扁回弹，给玩家一个可感知的“踩实了”反馈。</summary>
        private void ApplyLandingSquash(float step)
        {
            landingSquash = Mathf.Max(0f, landingSquash - step);
            if (visual == null) return;

            float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(landingSquash / 0.12f));
            float width = 1f + 0.22f * amount;
            float height = 1f - 0.30f * amount;
            visual.localScale = new Vector3(
                Mathf.Abs(visualScale.x) * FacingDirection * width,
                visualScale.y * height,
                visualScale.z);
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
            if (jumpHeld == held) return;

            jumpHeld = held;
            if (held)
            {
                // Launched ollies use the second press for rotation instead of a new charge.
                forwardFlipHeld = !IsGuided && (ollieDuration > 0f || jumpBuffer > 0f && groundGrace > 0f);
                if (forwardFlipHeld) return;

                IsCharging = true;
                chargeStart = now;
                return;
            }

            forwardFlipHeld = false;
            if (!IsCharging) return;

            IsCharging = false;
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
            jumpHeld = false;
            forwardFlipHeld = false;
            braking = false;
            crouching = false;
            speedTuck = false;
            IsCharging = false;
            jumpBuffer = 0f;
        }

        private void FixedUpdate()
        {
            if (!IsRiding || paused || HitBarrier || flipBailed) return;

            RooftopLoopTrack loopApproach = trackControls ? FindLoopApproach() : null;
            RooftopWallTrack wall = trackControls ? FindWallTrack() : null;
            if (trackControls) UseApproachHull(loopApproach, wall);
            int contactCount = body.GetContacts(contacts);
            if (trackControls && RideLoop(loopApproach, contactCount))
            {
                RouteSampled?.Invoke(TrackPosition);
                return;
            }

            if (HasBarrierImpact(contactCount))
            {
                HitBarrier = true;
                ReportImpact(0.85f);
                return;
            }

            float step = Time.fixedDeltaTime;
            Vector2 velocity = body.velocity;
            Collider2D rail = FindRail(contactCount, out Vector2 rawNormal);
            RooftopLift lift = null;
            bool supported = rail == null && (railSchoolMotion
                ? FindRailSchoolDeck(contactCount, out rawNormal)
                : FindDeck(out rawNormal, out lift, wall?.Surface));

            // ── 坡面法线时间平滑 ──
            // 赛道坡道由 0.28 单位一段的折线构成，逐段法线是离散跳变的；旧代码每帧
            // 直接换 tangent 并硬性重定向速度，坡顶 / 坡底就像压过一次减速带。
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

            float liftSpeed = lift != null ? lift.VerticalSpeed : 0f;
            float supportSpeed = trackControls ? Vector2.Dot(velocity, normal) : velocity.y;
            // 下坡时水平速度在新法线上有正的离地分量，旧阈值 0.15 会把角色误判为腾空，
            // 下一帧又立刻「落地」触发冲击损速 —— 这是减速带感的第二个来源。
            float supportTolerance = groundSupportTolerance
                + Mathf.Abs(normal.x) * Mathf.Abs(velocity.x) * 0.85f;
            // 第二关的离地宽限只用于缓冲起跳，实际失去支撑时进入空中状态。
            bool hasSupport = supported || (!railSchoolMotion && wasGrounded && groundGrace > 0f && jumpBuffer <= 0f);
            bool grounded = rail != null || hasSupport &&
                (wasGrounded || supportSpeed <= liftSpeed + supportTolerance);

            // 只有真正离地一段时间才算落地：坡折处 1–2 帧的接触抖动不再扣速度、不切落地动画。
            bool freshLanding = grounded && !wasGrounded && airborneTime >= slopeLandingGrace;
            float impactSpeed = freshLanding ? Mathf.Max(0f, -Vector2.Dot(approachVelocity, normal)) : 0f;
            if (freshLanding)
            {
                landingSquash = 0.12f;
                if (impactSpeed > 2.5f) ReportImpact(Mathf.Lerp(0.20f, 0.80f, Mathf.InverseLerp(2.5f, 15f, impactSpeed)));
            }
            if (railSchoolMotion && CheckBodyFirstImpact(contactCount)) return;
            if (grounded && (flipActive || trackControls && freshLanding))
            {
                // 先用当前接触面的法线判定姿态，再处理缓冲起跳和回正。
                float landingAngle = Mathf.Atan2(-rawNormal.x, rawNormal.y) * Mathf.Rad2Deg;
                FinishFlip(landingAngle);
                if (flipBailed) return;
            }
            if (freshLanding && impactSpeed > 1f) BoardLanded?.Invoke(impactSpeed);
            UpdateBoardTrick(grounded, step);

            Vector2 tangent = trackControls || rail != null ? new Vector2(normal.y, -normal.x) : Vector2.right;
            float speedAlongSurface = Vector2.Dot(velocity, tangent);
            GrindingRail = Mathf.Abs(speedAlongSurface) > 0.7f ? rail : null;
            IsOnDeck = grounded && rail == null;
            CheckHurdleClearance(grounded);
            groundGrace = wall != null ? 0f : grounded ? 0.16f : Mathf.Max(0f, groundGrace - step);

            landingTime = impactSpeed > 2.5f ? 0.2f : Mathf.Max(0f, landingTime - step);
            airborneTime = grounded ? 0f : airborneTime + step;
            if (grounded)
            {
                // A queued takeoff can receive its second press before the next physics step.
                if (ollieDuration > 0f) forwardFlipHeld = false;
                ollieDuration = 0f;
                suppressOllieShake = false;
            }
            wasGrounded = grounded;

            bool turning = wall == null && driveDirection != 0 && velocity.x * driveDirection < -0.15f;
            // v7：刹车起刹延迟全关统一（原来只有 02 关有）。
            float targetBrake = grounded && (braking || turning) ? 1f : 0f;
            railSchoolBrake = Mathf.MoveTowards(railSchoolBrake, targetBrake,
                step * (targetBrake > 0f ? 4.5f : 8f));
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
                    float lost = Mathf.Max(0f, speedAlongSurface) * totalLoss;
                    velocity -= tangent * lost;
                    speedAlongSurface -= lost;

                    // 严重歪斜 + 高速 => 触发失衡标记，让上层判定摔倒
                    if (totalLoss >= landingBailThreshold && impactSpeed > landingBailImpact)
                    {
                        HitBarrier = true;
                    }
                }

                if (wall == null || braking)
                {
                    // 沿坡重力：指数平滑，坡折处不再一帧跳到新补偿值。
                    float instantUphillLoss = Mathf.Max(0f, -GravityMagnitude * normal.x);
                    smoothedUphillLoss = Mathf.Lerp(smoothedUphillLoss, instantUphillLoss,
                        1f - Mathf.Exp(-uphillSmoothRate * step));
                    float targetSpeed = GroundSpeedAlongSurface(speedAlongSurface, step,
                        loopApproach != null, smoothedUphillLoss);
                    velocity += tangent * (targetSpeed - speedAlongSurface);

                    // 坡折时速度仍沿旧方向，会在新法线上留下离地分量；
                    // 渐进吸收（而非一帧清零）让贴坡连续，不再「咯噔」一下。
                    float leavingSpeed = Vector2.Dot(velocity, normal);
                    if (leavingSpeed > 0f)
                    {
                        velocity -= normal * leavingSpeed * Mathf.Clamp01(slopeNormalAbsorb * step);
                    }
                }

                if (lift != null) velocity.y = liftSpeed;
            }
            else if (wall == null && !braking && driveDirection != 0 && velocity.x * driveDirection < 3.8f)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, driveDirection * 3.8f, 8f * step);
            }

            if (jumpBuffer > 0f && groundGrace > 0f)
            {
                railSchoolOllie = true;
                suppressOllieShake = Mathf.Abs(velocity.x) < QuietOllieSpeed;
                // 起跳时把水平速度的一小部分换算为额外冲量，让高速起跳弧度更饱满
                float speedBoost = Mathf.Clamp(Mathf.Abs(velocity.x) * jumpSpeedTransfer, 0f, jumpSpeedTransferMax);
                float rampLift = grounded ? Mathf.Clamp(-velocity.x * normal.x / normal.y, 0f, 2.3f) : 0f;
                velocity.y = bufferedJump + rampLift + speedBoost + (grounded ? Mathf.Max(0f, liftSpeed) : 0f);
                if (trickBoard != null)
                {
                    float jumpSpeed = Mathf.Abs(velocity.x);
                    float heightScale = Mathf.Lerp(0.32f, 1f, Mathf.InverseLerp(0.6f, 7.4f, jumpSpeed));
                    velocity.y *= heightScale;
                    StartBoardTrick(jumpSpeed, velocity.y);
                }
                ollieDuration = Mathf.Max(0.2f, velocity.y * 2f / GravityMagnitude);
                OllieLaunched?.Invoke();
                airborneTime = 0f;
                GrindingRail = null;
                IsOnDeck = false;
                jumpBuffer = 0f;
                groundGrace = 0f;
                grounded = false;
                wasGrounded = false;
            }

            if (!grounded && wall == null && !IsGuided) velocity.y += AirGravityBias(velocity.y) * step;

            jumpBuffer = wall != null ? 0f : Mathf.Max(0f, jumpBuffer - step);
            if (railSchoolMotion) SetRailSchoolGroundHull(grounded && rail == null && (loopHull == null || !loopHull.enabled));
            body.velocity = velocity;
            approachVelocity = velocity;
            if (grounded && loopApproach != null) BoostLoopApproach(loopApproach, step);
            bool canLift = wall == null || body.position.x >= wall.LaunchLip.x;
            ApplyNoseLift(grounded, rail, normal, step, canLift);
            approachSpeed = velocity.x;
            if (!trackControls && Mathf.Abs(velocity.x) > 0.18f) Face(Mathf.Sign(velocity.x));
            float speed = Mathf.Abs(velocity.x);
            speedTuck = speed >= (speedTuck ? TuckExitSpeed : TuckEnterSpeed);
            SetPose(SelectPose(grounded, speed, turning));
            if (hasOllieTimeParameter && !grounded)
            {
                float phase = ollieDuration > 0f ? airborneTime / ollieDuration : 0.65f + airborneTime * 1.2f;
                animator.SetFloat(OllieTimeParameter, Mathf.Clamp01(phase));
            }
            RouteSampled?.Invoke(TrackPosition);
        }

        private void CheckHurdleClearance(bool grounded)
        {
            Vector2 board = TrackPosition;
            while (hurdleIndex < barriers.Length)
            {
                Collider2D barrier = barriers[hurdleIndex];
                if (barrier == null || !barrier.enabled)
                {
                    // A timed gate can re-enable its blocker later in the run.
                    if (barrier != null && board.x < barrier.transform.position.x + 1f) return;
                    hurdleIndex++;
                    continue;
                }

                Bounds bounds = barrier.bounds;
                if (board.x < bounds.max.x + 0.10f) return;

                hurdleIndex++;
                if (!grounded && board.x <= bounds.max.x + 1.1f && board.y >= bounds.max.y - 0.05f)
                    ReportImpact(0.24f);
            }
        }

        private void ReportImpact(float strength)
        {
            if (!suppressOllieShake) Impact?.Invoke(strength);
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
                multiplier = crouching ? fastFallGravity : fallGravity;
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
            int count = SupportHull.Cast(Vector2.down, groundFilter, groundHits, 0.095f);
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
                bool deckAboveContact = TrackPosition.y >= contact.point.y - 0.09f;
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
