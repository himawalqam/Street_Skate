using System;
using Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

namespace StreetSkate
{
    public sealed class RooftopCamera : MonoBehaviour
    {
        [Serializable]
        private struct Shot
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

        private CinemachineFramingTransposer framing;
        private float zoomVelocity;
        private float horizontalVelocity;
        private float verticalVelocity;
        private Vector3 followOffset;
        private Vector2 focus;
        private Vector2 focusVelocity;

        private void Awake()
        {
            framing = virtualCamera.GetCinemachineComponent<CinemachineFramingTransposer>();
            followOffset = framing.m_TrackedObjectOffset;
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
            float speed = Mathf.InverseLerp(1f, RooftopSkater.TopSpeed, rider.Speed);
            float direction = rider.FacingDirection;
            float targetX = 0.5f - direction * shot.forwardRoom * Mathf.Lerp(0.48f, 1f, speed);
            float targetSize = shot.size + shot.speedZoom * speed;
            float step = CinemachineCore.DeltaTime;
            LensSettings lens = virtualCamera.m_Lens;
            lens.OrthographicSize = snap ? targetSize :
                Mathf.SmoothDamp(lens.OrthographicSize, targetSize, ref zoomVelocity, 0.36f, Mathf.Infinity, step);
            virtualCamera.m_Lens = lens;
            framing.m_ScreenX = snap ? targetX :
                Mathf.SmoothDamp(framing.m_ScreenX, targetX, ref horizontalVelocity, 0.32f, Mathf.Infinity, step);
            framing.m_ScreenY = snap ? shot.screenY :
                Mathf.SmoothDamp(framing.m_ScreenY, shot.screenY, ref verticalVelocity, 0.4f, Mathf.Infinity, step);
            Vector2 desiredFocus = new Vector2(shot.focusY * shot.focusWeight, shot.focusWeight);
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

            framing.m_YDamping = shot.verticalDamping > 0f ? shot.verticalDamping : 0.75f;
            brain.ManualUpdate();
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
