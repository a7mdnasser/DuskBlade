using UnityEngine;

namespace Duskblade
{
    /// <summary>Moves a background layer slower than the camera for depth.</summary>
    public class Parallax : MonoBehaviour
    {
        public Transform cameraTransform;
        public float factor = 0.5f;
        public float verticalFactor = 0.25f;

        float startX;
        float startY;
        float camStartX;
        float camStartY;
        bool ready;

        void Start()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            startX = transform.position.x;
            startY = transform.position.y;
            if (cameraTransform != null)
            {
                camStartX = cameraTransform.position.x;
                camStartY = cameraTransform.position.y;
            }
            ready = true;
        }

        void LateUpdate()
        {
            if (!ready || cameraTransform == null) return;

            float dx = (cameraTransform.position.x - camStartX) * factor;
            float dy = (cameraTransform.position.y - camStartY) * verticalFactor;
            transform.position = new Vector3(startX + dx, startY + dy, transform.position.z);
        }
    }
}
