using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// The visible field of view drawn in front of a guard.
    /// The cone sprite is 4 units long at scale 1 and 56 degrees wide,
    /// so it is scaled by distance/4 to line up with the guard's real view.
    /// </summary>
    public class VisionCone : MonoBehaviour
    {
        public SpriteRenderer coneRenderer;

        public Color calmColor = new Color(1f, 0.94f, 0.72f, 0.6f);
        public Color suspiciousColor = new Color(1f, 0.72f, 0.25f, 0.78f);
        public Color alertColor = new Color(1f, 0.28f, 0.24f, 0.92f);

        public void Configure(float distance, float angleDegrees)
        {
            float scale = Mathf.Max(0.1f, distance / 4f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        public void SetFacing(int facing)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, facing >= 0 ? 0f : 180f);
        }

        public void SetState(int state)
        {
            if (coneRenderer == null) return;
            if (state == 2) coneRenderer.color = alertColor;
            else if (state == 1) coneRenderer.color = suspiciousColor;
            else coneRenderer.color = calmColor;
        }
    }
}
