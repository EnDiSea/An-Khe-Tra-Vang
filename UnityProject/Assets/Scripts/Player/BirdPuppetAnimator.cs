using UnityEngine;

namespace AnKhe
{
    public sealed class BirdPuppetAnimator : MonoBehaviour
    {
        public Transform bodyVisual;
        public Transform wingFront;
        public Transform wingBack;
        public Transform anchorHead;
        public Transform anchorBag;
        public Transform anchorWingTip;
        public ParticleSystem feathers;

        private Vector3 frontShoulder;
        private Vector3 backShoulder;
        private float pitch;
        private float flapTime = 1f;

        private void Awake()
        {
            frontShoulder = wingFront.localPosition;
            backShoulder = wingBack.localPosition;
        }

        public void Flap()
        {
            flapTime = 0f;
            feathers.Emit(5);
        }

        public void ResetPose()
        {
            pitch = 0f;
            flapTime = 1f;
            feathers.Clear();
            ApplyPose(12f, 12f);
        }

        public void Pose(float verticalSpeed)
        {
            flapTime += Time.deltaTime;
            float targetPitch = verticalSpeed >= 0f
                ? Mathf.Lerp(0f, 20f, verticalSpeed / 7.2f)
                : Mathf.Lerp(0f, -32f, -verticalSpeed / 9.5f);
            pitch = Mathf.LerpAngle(pitch, targetPitch, Time.deltaTime * 7f);
            float front = Sweep(32f, -42f, flapTime);
            float back = Sweep(25f, -35f, Mathf.Max(0, flapTime - 0.018f));
            ApplyPose(front, back);
        }

        private static float Sweep(float up, float down, float elapsed)
        {
            return elapsed <= 0.16f
                ? Mathf.SmoothStep(up, down, elapsed / 0.16f)
                : Mathf.SmoothStep(down, 12f, (elapsed - 0.16f) / 0.12f);
        }

        private void ApplyPose(float front, float back)
        {
            Quaternion tilt = Quaternion.Euler(0, 0, pitch);
            bodyVisual.localRotation = tilt;
            wingFront.SetLocalPositionAndRotation(tilt * frontShoulder, Quaternion.Euler(0, 0, pitch + front));
            wingBack.SetLocalPositionAndRotation(tilt * backShoulder, Quaternion.Euler(0, 0, pitch + back));
        }
    }
}
