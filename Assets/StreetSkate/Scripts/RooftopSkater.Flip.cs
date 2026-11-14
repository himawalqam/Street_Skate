using System;
using UnityEngine;

namespace StreetSkate
{
    /// <summary>
    /// 地面按住 Left 减速，腾空按住 Left 施加旋转扭矩，松开后逐渐对齐落地角。
    /// </summary>
    public sealed partial class RooftopSkater
    {
        /// <summary>名义旋转角速度（度/秒），保留供 HUD / 外部参考；实际目标见 spinTargetOmega。</summary>
        public const float SpinRate = 420f;

        [Header("Spin — rigidbody")]
        [SerializeField, Min(0f), Tooltip("旋转空气阻力（Rigidbody2D.angularDrag），越大越「黏」")]
        private float spinAngularDrag = 2.2f;
        [SerializeField, Tooltip("缺少 RotationPos 时使用的局部旋转中心")]
        private Vector2 riderCenterOfMass = new Vector2(0f, 0.8f);

        [Header("Spin — drive")]
        [SerializeField, Min(0f), Tooltip("起转爆发初速（deg/s），刻意压低以保留发力过程")]
        private float spinBurst = 35f;
        [SerializeField, Min(0f), Tooltip("持转目标角速度（deg/s），实际转速受角阻力影响")]
        private float spinTargetOmega = 465f;
        [SerializeField, Min(0f), Tooltip("PD 比例系数：越小起转越慢")]
        private float spinDriveFactor = 5.5f;
        [SerializeField, Min(0f), Tooltip("PD 最大角加速度（deg/s²）")]
        private float spinDriveLimit = 1450f;

        [Header("Spin — 45° launch")]
        [SerializeField, Min(0f), Tooltip("起转冲量：前方分量（m/s）")]
        private float flipLaunchForward = 2.2f;
        [SerializeField, Min(0f), Tooltip("起转冲量：上方分量（m/s）。与前方相等时为 45°")]
        private float flipLaunchUpward = 2.2f;
        [SerializeField, Range(0f, 1f), Tooltip("高速时冲量衰减比例，防止把人弹出赛道")]
        private float flipLaunchSpeedFalloff = 0.4f;

        [Header("Spin — settle (收势)")]
        [SerializeField, Min(0f), Tooltip("松开后预测落地所用的角速度前瞻时间（秒）")]
        private float spinCoastLookAhead = 0.18f;
        [SerializeField, Min(0f), Tooltip("收势弹簧刚度（越小越靠惯性滑入）")]
        private float spinSettleStiffness = 36f;
        [SerializeField, Min(0f), Tooltip("收势阻尼")]
        private float spinSettleDamping = 13f;
        [SerializeField, Min(0f), Tooltip("收势最大角加速度")]
        private float spinSettleLimit = 1300f;

        [Header("Spin — air align (未起转时板面对齐)")]
        [SerializeField] private float airAlignStiffness = 78f;
        [SerializeField] private float airAlignDamping = 15f;
        [SerializeField] private float airAlignLimit = 2000f;

        [Header("Spin — ground align (落地回正)")]
        [SerializeField] private float groundAlignStiffness = 130f;
        [SerializeField] private float groundAlignDamping = 19f;
        [SerializeField] private float groundAlignLimit = 3400f;

        [Header("Spin — landing grade")]
        [SerializeField, Min(0f), Tooltip("安全落地时，累计旋转达到此角度才参与评级")]
        private float spinCommitAngle = 150f;
        [SerializeField, Min(0f), Tooltip("CLEAN 判定的最大角度误差（deg）")]
        private float spinCleanAngle = 28f;
        [SerializeField, Min(0f), Tooltip("CLEAN 判定的最大角速度（deg/s）")]
        private float spinCleanMaxOmega = 260f;
        [SerializeField, Min(0f), Tooltip("SLIPPERY 判定的最大角度误差（deg）")]
        private float spinSlipperyAngle = 60f;
        [SerializeField, Min(0f), Tooltip("SLIPPERY 判定的最大角速度（deg/s）")]
        private float spinSlipperyMaxOmega = 500f;

        private bool flipActive;
        private bool flipBailed;
        private float spinDegrees;
        private int completedFlips;
        private float landingSlope;
        private float flipStartAngle;
        private float previousSpinAngle;
        private float flipLandingTurn;
        private bool flipReleasing;
        private bool railSchoolOllie;
        private bool forwardFlip;

        public bool FlipBailed => flipBailed;
        public int CompletedFlips => completedFlips;
        public float SpinProgress => spinDegrees / 360f;

        internal event Action<int, string> FlipResolved;

        private void ResetFlip()
        {
            flipActive = false;
            flipBailed = false;
            spinDegrees = 0f;
            completedFlips = 0;
            landingSlope = 0f;
            flipStartAngle = 0f;
            previousSpinAngle = 0f;
            flipLandingTurn = 0f;
            flipReleasing = false;
            railSchoolOllie = false;
            forwardFlip = false;
            if (body == null) return;
            body.angularVelocity = 0f;
            if (trackControls) body.rotation = 0f;
        }

        /// <summary>把所有关卡的旋转统一到这一条路径上（原 ApplyRailSchoolAirControl）。</summary>
        private void ApplySpinPhysics(bool grounded, Collider2D rail, Vector2 normal, float step, bool canLift)
        {
            float angle = body.rotation;
            float angularSpeed = body.angularVelocity;

            if (grounded)
            {
                railSchoolOllie = false;
                float slope = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;

                // 落地后柔和弹簧回正，不硬设角度、不清零（保留一点余震）
                float alignForce = Mathf.DeltaAngle(angle, slope) * groundAlignStiffness - angularSpeed * groundAlignDamping;
                ApplyAngularAcceleration(alignForce, groundAlignLimit);
                return;
            }

            if (flipActive)
            {
                spinDegrees += Mathf.DeltaAngle(previousSpinAngle, angle);
                previousSpinAngle = angle;
            }

            landingSlope = LandingSlope();
            bool canSpin = canLift && rail == null && !IsGuided;
            if (!flipActive && canSpin && ollieDuration > 0f && forwardFlipHeld)
            {
                flipActive = true;
                forwardFlip = true;
                flipStartAngle = previousSpinAngle = angle;
                body.angularVelocity = -500f * FacingDirection;
                return;
            }

            if (forwardFlip && flipActive)
            {
                float remaining = -360f * FacingDirection + Mathf.DeltaAngle(flipStartAngle, landingSlope) - spinDegrees;
                float targetOmega = Mathf.Clamp(remaining * 13f, -820f, 820f);
                ApplyAngularAcceleration((targetOmega - angularSpeed) * 24f, 7500f);
                return;
            }

            bool wantSpin = canSpin && (!railSchoolMotion || railSchoolOllie) && ReadNoseLift();

            if (wantSpin)
            {
                if (!flipActive)
                {
                    flipActive = true;
                    flipStartAngle = angle;
                    previousSpinAngle = angle;
                    body.angularVelocity = Mathf.Max(angularSpeed, spinBurst);
                    ApplyFlipLaunch();
                }

                flipReleasing = false;
                // 受限 PD 扭矩 + Rigidbody2D.angularDrag 共同作用：
                // 起转有过程、持转有稳态上限、松手有惯性衰减。
                float spinForce = (spinTargetOmega - angularSpeed) * spinDriveFactor;
                ApplyAngularAcceleration(spinForce, spinDriveLimit);
            }
            else if (flipActive)
            {
                // 收势：不再强拉，先让角阻力自然衰减，再用弱弹簧软导向最近的整数圈落地角。
                if (!flipReleasing)
                {
                    float slopeOffset = Mathf.DeltaAngle(flipStartAngle, landingSlope);
                    float projected = spinDegrees + angularSpeed * spinCoastLookAhead - slopeOffset;
                    flipLandingTurn = Mathf.Abs(projected) < spinCommitAngle
                        ? 0f
                        : Mathf.Round(projected / 360f) * 360f;
                    flipReleasing = true;
                }

                float slopeOff = Mathf.DeltaAngle(flipStartAngle, landingSlope);
                float remaining = flipLandingTurn + slopeOff - spinDegrees;
                float settleForce = remaining * spinSettleStiffness - angularSpeed * spinSettleDamping;
                ApplyAngularAcceleration(settleForce, spinSettleLimit);
            }
            else
            {
                // 普通腾空：板面跟随预测落地坡面，柔和对齐。
                float alignForce = Mathf.DeltaAngle(angle, landingSlope + noseAngle) * airAlignStiffness
                    - angularSpeed * airAlignDamping;
                ApplyAngularAcceleration(alignForce, airAlignLimit);
            }
        }

        /// <summary>起转瞬间的 45° 斜向冲量：前方与上方分量相等。</summary>
        private void ApplyFlipLaunch()
        {
            float speed = Mathf.Abs(body.velocity.x);
            float forwardDir = speed < 0.5f ? FacingDirection : Mathf.Sign(body.velocity.x);
            float falloff = Mathf.Lerp(1f, 1f - flipLaunchSpeedFalloff, Mathf.Clamp01(speed / TopSpeed));
            // 起跳后主动翻转给全额；自然腾空（坡顶飞出）略减，避免推开赛道设计跨度。
            float launchScale = railSchoolOllie ? 1f : 0.75f;
            Vector2 boost = new Vector2(forwardDir * flipLaunchForward, flipLaunchUpward) * falloff * launchScale;
            body.AddForce(boost * body.mass, ForceMode2D.Impulse);
        }

        private void FinishFlip(float slope)
        {
            float error = Mathf.Abs(Mathf.DeltaAngle(body.rotation, slope));
            if (!flipActive)
            {
                if (error >= 90f) RecordFlip(0, error, "BAILED");
                return;
            }

            float travelled = Mathf.Abs(spinDegrees + Mathf.DeltaAngle(previousSpinAngle, body.rotation));
            body.angularVelocity *= 0.4f;

            if (travelled < spinCommitAngle && error <= spinSlipperyAngle)
            {
                // 板面仍在安全角度内，轻微转动只需回正。
                spinDegrees = 0f;
                flipActive = false;
                flipReleasing = false;
                forwardFlip = false;
                return;
            }

            int flips = Mathf.Max(0, Mathf.RoundToInt(travelled / 360f));
            float speed = Mathf.Abs(body.angularVelocity);
            string grade = error <= spinCleanAngle && speed <= spinCleanMaxOmega ? "CLEAN" :
                error <= spinSlipperyAngle && speed <= spinSlipperyMaxOmega ? "SLIPPERY" : "BAILED";
            RecordFlip(flips, error, grade);
        }

        private bool CheckBodyFirstImpact(int contactCount)
        {
            if (!footprint.enabled) return false;

            for (int index = 0; index < contactCount; index++)
            {
                ContactPoint2D contact = contacts[index];
                if (contact.normal.y < 0.35f) continue;

                float slope = Mathf.Atan2(-contact.normal.x, contact.normal.y) * Mathf.Rad2Deg;
                float pitch = Mathf.DeltaAngle(slope, body.rotation);
                float error = Mathf.Abs(pitch);
                float heightOnRider = Vector2.Dot(body.GetRelativeVector(Vector2.up), contact.point - body.position);
                bool bodyFirst = error >= 58f && heightOnRider >= trackBoardOffset.y + 0.48f;
                bool noseFirst = pitch * FacingDirection <= -65f;
                if (!bodyFirst && !noseFirst) continue;

                RecordFlip(0, error, "BAILED");
                return true;
            }

            return false;
        }

        private void ApplyAngularAcceleration(float acceleration, float limit)
        {
            body.AddTorque(Mathf.Clamp(acceleration, -limit, limit) * Mathf.Deg2Rad * body.inertia);
        }

        private void RecordFlip(int flips, float error, string grade)
        {
            if (grade == "BAILED")
            {
                flipBailed = true;
                ReportImpact(0.92f);
            }
            else completedFlips += flips;

            spinDegrees = 0f;
            flipActive = false;
            flipReleasing = false;
            forwardFlip = false;
            if (flips > 0 || error > spinCleanAngle || grade != "CLEAN") FlipResolved?.Invoke(flips, grade);
        }
    }
}
