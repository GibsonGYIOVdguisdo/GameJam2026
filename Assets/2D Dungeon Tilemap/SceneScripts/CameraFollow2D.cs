using UnityEngine;

namespace SceneScript
{
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target to follow (e.g., the player)")]
        public Transform target;

        [Header("Camera offset (optional)")]
        public Vector3 offset = new Vector3(0, 0, -10);
        // Keeps the camera positioned correctly along the Z-axis, especially in 2D

        [Header("Follow smoothness")]
        public float smoothSpeed = 5f;
        // Higher values result in snappier movement; lower values make it smoother and more gradual

        private float shakeTimeRemaining;
        private float shakeDuration;
        private float shakeMagnitude;
        private Vector3 lastAppliedShakeOffset;

        public void Shake(float duration, float magnitude)
        {
            if (duration <= 0f || magnitude <= 0f) return;
            shakeDuration = Mathf.Max(shakeDuration, duration);
            shakeTimeRemaining = Mathf.Max(shakeTimeRemaining, duration);
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        }

        void LateUpdate()
        {
            // Remove previous frame's shake before computing follow position
            transform.position -= lastAppliedShakeOffset;
            lastAppliedShakeOffset = Vector3.zero;

            // Make sure a target has been assigned
            if (target != null)
            {
                // Calculate the desired camera position based on the target’s position and offset
                Vector3 desiredPosition = target.position + offset;

                // Smoothly interpolate from the current position to the desired position
                Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

                // Update the camera's position
                transform.position = smoothedPosition;
            }

            if (shakeTimeRemaining > 0f)
            {
                shakeTimeRemaining = Mathf.Max(0f, shakeTimeRemaining - Time.unscaledDeltaTime);
                float t = shakeDuration > 0f ? shakeTimeRemaining / shakeDuration : 0f;
                float currentMag = shakeMagnitude * t * t;
                Vector2 rand = Random.insideUnitCircle * currentMag;
                lastAppliedShakeOffset = new Vector3(rand.x, rand.y, 0f);
                transform.position += lastAppliedShakeOffset;
            }
        }
    }
}