using UnityEngine;

namespace Tumble.Presentation
{
    // Values live on the asset. The Start column in docs/game-feel.md is the reference.
    [CreateAssetMenu(menuName = "Tumble/Camera Profile", fileName = "CameraProfile")]
    public sealed class CameraProfile : ScriptableObject
    {
        [Header("Framing")]
        public float cameraDistance = 6.2f;
        public float cameraHeight = 1.35f;
        public float defaultPitch = 20f;
        [Tooltip("Degrees")]
        public float cameraFov = 62f;

        [Header("Follow")]
        public float cameraPositionDamp = 0.045f;
        public float verticalDeadzone = 0.55f;
        public float verticalFollowDamp = 0.08f;
        public float airZoomOut = 1.6f;
        public float airPitchBias = 10f;

        [Header("Auto-chase & Recenter")]
        [Tooltip("Degrees per second when strafing without moving the camera.")]
        public float autoFollowSpeed = 55f;
        [Tooltip("Seconds after manual camera input before auto-follow resumes.")]
        public float autoFollowDelay = 0.45f;
        public float recenterDuration = 0.18f;

        [Header("Dive")]
        public float diveFovKick = 6f;
        public float diveFovDuration = 0.25f;
    }
}
