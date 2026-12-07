using System;
using Cinemachine;
using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopCamera : MonoBehaviour
    {
        internal const float DefaultRiderScreenX = 0.35f;
        internal const float StreetLineLandingSize = 7.8f;
        internal const float HighSpeedZoom = 0.12f;

        [Serializable]
        internal struct Shot
        {
            public float from;
            public float to;
            public float size;
            public float screenY;
            public float forwardRoom;
            public float speedZoom;
            public float verticalDamping;
            public float focusY;
            public float focusWeight;
        }

        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineVirtualCamera virtualCamera;
        [SerializeField] private RooftopSkater rider;
        [SerializeField] private Shot[] shots = Array.Empty<Shot>();
        [Header("Follow")]
        [SerializeField, Range(0.2f, 0.5f)] private float riderScreenX = DefaultRiderScreenX;
        [SerializeField, Range(0f, 0.08f)] private float speedLead = 0.025f;
        [SerializeField, Min(0f)] private float horizontalDamping = 0.12f;

        private CinemachineFramingTransposer framing;
        private Collider2D framingBounds;
        private float zoomVelocity;
        private float horizontalVelocity;
        private float verticalVelocity;
        private Vector3 followOffset;
        private Vector2 focus;
        private Vector2 focusVelocity;

        internal Vector2? StreetLineFocus { get; set; }
        internal bool HoldStreetLineWide { get; set; }

        private void Awake()
        {
            framing = virtualCamera.GetCinemachineComponent<CinemachineFramingTransposer>();
            followOffset = framing.m_TrackedObjectOffset;
            if (virtualCamera.TryGetComponent(out CinemachineConfiner2D confiner))
                framingBounds = confiner.m_BoundingShape2D;
        }

        public void Tick()
        {
            Frame(false);
        }

        public void Warp(Vector3 delta)
        {
            virtualCamera.OnTargetObjectWarped(rider.transform, delta);
            virtualCamera.PreviousStateIsValid = false;
            zoomVelocity = 0f;
            horizontalVelocity = 0f;
            verticalVelocity = 0f;
            focusVelocity = Vector2.zero;
            Frame(true);
        }

        private void Frame(bool snap)
        {
            Vector3 position = rider.transform.position;
            Shot shot = GetShot(position.x);
            float speed = Mathf.InverseLerp(1f, RooftopSkater.TopSpeed, Mathf.Abs(rider.HorizontalSpeed));
            float direction = rider.FacingDirection;
            float shotLead = speedLead * Mathf.InverseLerp(0.1f, 0.3f, shot.forwardRoom);
            float targetX = 0.5f - direction * (0.5f - riderScreenX + shotLead * speed);
            float targetSize = shot.size * (1f + HighSpeedZoom * speed) + shot.speedZoom * speed;
            float screenY = shot.screenY;
            float focusWeight = shot.focusWeight;
            if (StreetLineFocus.HasValue)
            {
                screenY = Mathf.Max(screenY, 0.58f);
                float anchorRoom = (StreetLineFocus.Value.y - position.y + 1.35f) / (2f * screenY);
                targetSize = Mathf.Max(targetSize, Mathf.Min(anchorRoom, 13.5f));
                focusWeight *= 0.45f;
            }
            if (HoldStreetLineWide)
            {
                targetSize = Mathf.Max(targetSize, StreetLineLandingSize);
                targetX = Mathf.Min(targetX, 0.34f);
                focusWeight = 0f;
            }
            float step = CinemachineCore.DeltaTime;
            LensSettings lens = virtualCamera.m_Lens;
            lens.OrthographicSize = snap ? targetSize :
                Mathf.SmoothDamp(lens.OrthographicSize, targetSize, ref zoomVelocity, 0.36f, Mathf.Infinity, step);
            virtualCamera.m_Lens = lens;
            framing.m_ScreenX = snap ? targetX :
                Mathf.SmoothDamp(framing.m_ScreenX, targetX, ref horizontalVelocity, 0.32f, Mathf.Infinity, step);
            framing.m_ScreenY = snap ? screenY :
                Mathf.SmoothDamp(framing.m_ScreenY, screenY, ref verticalVelocity, 0.4f, Mathf.Infinity, step);
            Vector2 desiredFocus = new Vector2(shot.focusY * focusWeight, focusWeight);
            focus = snap ? desiredFocus : Vector2.SmoothDamp(focus, desiredFocus, ref focusVelocity, 0.38f, Mathf.Infinity, step);
            Transform follow = virtualCamera.Follow;
            if (follow != null)
            {
                float followY = follow.position.y + (follow.rotation * followOffset).y;
                float centerY = followY + (framing.m_ScreenY - 0.5f) * lens.OrthographicSize * 2f;
                // Keep the height correction in world space while the board pitches on the track.
                Vector3 correction = Vector3.up * (focus.x - centerY * focus.y);
                framing.m_TrackedObjectOffset = followOffset + Quaternion.Inverse(follow.rotation) * correction;
            }

            framing.m_DeadZoneWidth = 0.015f;
            framing.m_XDamping = horizontalDamping;
            framing.m_YDamping = shot.verticalDamping > 0f ? shot.verticalDamping : 0.75f;
            brain.ManualUpdate();
            if (framingBounds != null) ClampViewportBottom(brain.OutputCamera, framingBounds.bounds.min.y);
        }

        internal static void ClampViewportBottom(Camera camera, float floor)
        {
            if (camera == null || !camera.orthographic) return;

            // Confiner damping and a changing zoom can briefly move the viewport outside the bounds.
            Vector3 center = camera.transform.position;
            float minimumY = floor + camera.orthographicSize;
            if (center.y >= minimumY) return;

            center.y = minimumY;
            camera.transform.position = center;
        }

        private Shot GetShot(float x)
        {
            foreach (Shot shot in shots)
            {
                if (x >= shot.from && x < shot.to) return shot;
            }

            return new Shot { size = 4.25f, screenY = 0.58f, forwardRoom = 0.15f };
        }
    }
}
