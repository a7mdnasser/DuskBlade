using UnityEngine;

namespace Duskblade
{
    /// <summary>Smooth follow camera clamped to the level bounds.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.16f;
        public Vector2 offset = new Vector2(0f, 1.4f);

        [Header("Bounds")]
        public bool useBounds = true;
        public Vector2 minBounds = new Vector2(-50f, -20f);
        public Vector2 maxBounds = new Vector2(50f, 20f);

        [Header("Shake")]
        Camera cam;
        Vector3 velocity;
        float shakeTime;
        float shakeMagnitude;

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (target == null)
            {
                PlayerController p = FindObjectOfType<PlayerController>();
                if (p != null) target = p.transform;
            }
        }

        public void Shake(float duration, float magnitude)
        {
            shakeTime = Mathf.Max(shakeTime, duration);
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        }

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);

            if (useBounds && cam != null)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                float minX = minBounds.x + halfW;
                float maxX = maxBounds.x - halfW;
                float minY = minBounds.y + halfH;
                float maxY = maxBounds.y - halfH;

                if (minX <= maxX) desired.x = Mathf.Clamp(desired.x, minX, maxX);
                else desired.x = (minBounds.x + maxBounds.x) * 0.5f;

                if (minY <= maxY) desired.y = Mathf.Clamp(desired.y, minY, maxY);
                else desired.y = (minBounds.y + maxBounds.y) * 0.5f;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

            // Shake is applied on top of the smoothed follow so it is actually felt.
            if (shakeTime > 0f)
            {
                shakeTime -= Time.unscaledDeltaTime;
                float amount = shakeMagnitude * Mathf.Clamp01(shakeTime * 3f);
                transform.position += (Vector3)(Random.insideUnitCircle * amount);
            }
        }
    }
}
