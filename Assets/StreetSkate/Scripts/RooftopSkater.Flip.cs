using System;
using UnityEngine;

namespace StreetSkate
{
    /// <summary>
    /// 空翻物理层（v4 · A 案）。
    /// 接地时 LIFT 由 RooftopSkater 映射为 BRAKE；腾空时按住 LIFT 起转，松开进入回正窗口。
    /// 只在起跳后的腾空状态生效，进入圆环/墙面引导、暂停、重生时强制退出，
    /// 不改动重力、速度上限与跳跃冲量，因此 20 关原有落地链不受影响。
    ///
    /// 可复算：g_eff = 9.81 * 2.65 = 25.9965；峰值 Ollie 滞空 0.908s；
    /// SpinRate 420 度/秒 => 峰值跳约 381 度（一周），坡道峰值跳约 456 度。
    /// @trace MECH-001, MECH-002, MECH-004, NUM-004
    /// </summary>
    public sealed partial class RooftopSkater
    {
        public const float SpinRate = 420f;
        private const float CleanAngle = 25f;
        private const float SlipperyAngle = 45f;
        private const float RecoverRate = 720f;

        private bool flipActive;
        private bool flipBailed;
        private float spinDegrees;
        private int completedFlips;
        private float landingSlope;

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
            if (body == null) return;
            body.angularVelocity = 0f;
            if (trackControls) body.rotation = 0f;
        }

        /// <summary>替换旧的 ApplyNoseLift 行为：接地贴坡、腾空受控旋转。</summary>
        private void ApplyAirControl(bool grounded, Collider2D rail, Vector2 normal, float step, bool canLift)
        {
            if (grounded)
            {
                if (flipActive) ResolveFlip(normal);
                flipActive = false;
                noseAngle = Mathf.MoveTowards(noseAngle, 0f, 96f * step);
                float slope = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
                AlignBoard(slope, grounded: true);
                return;
            }

            landingSlope = LandingSlope();
            if (canLift && rail == null && !IsGuided && ReadNoseLift())
            {
                flipActive = true;
                spinDegrees += SpinRate * step;
                body.rotation += SpinRate * step;
                body.angularVelocity = 0f;
                return;
            }

            if (flipActive)
            {
                float nearest = Mathf.Round((body.rotation - landingSlope) / 360f) * 360f + landingSlope;
                body.rotation = Mathf.MoveTowardsAngle(body.rotation, nearest, RecoverRate * step);
                body.angularVelocity = 0f;
            }
            else
            {
                AlignBoard(landingSlope + noseAngle, grounded: false);
            }
        }

        private void ResolveFlip(Vector2 normal)
        {
            float slope = Mathf.Atan2(-normal.x, normal.y) * Mathf.Rad2Deg;
            float nearest = Mathf.Round((body.rotation - slope) / 360f) * 360f + slope;
            float error = Mathf.Abs(Mathf.DeltaAngle(body.rotation, nearest));
            int flips = Mathf.FloorToInt(spinDegrees / 360f);
            string grade = error <= CleanAngle ? "CLEAN" : error <= SlipperyAngle ? "SLIPPERY" : "BAILED";

            if (grade == "BAILED") flipBailed = true;
            else completedFlips += flips;

            body.rotation = slope;
            body.angularVelocity = 0f;
            spinDegrees = 0f;
            if (flips > 0 || error > CleanAngle) FlipResolved?.Invoke(flips, grade);
        }
    }
}
