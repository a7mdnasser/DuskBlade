using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Works out how easy the assassin is to spot: crouching and standing in shadow
    /// both shrink the range at which guards can notice him.
    /// </summary>
    public class PlayerStealth : MonoBehaviour
    {
        public PlayerController controller;

        [Header("Detection modifiers")]
        public float crouchScale = 0.8f;
        public float shadowScale = 0.55f;
        public float shadowThreshold = 0.3f;

        public bool IsCrouching { get { return controller != null && controller.IsCrouching; } }
        public bool IsInShadow { get; private set; }
        public float LightLevel { get; private set; }
        public float DetectionRangeScale { get; private set; }

        void Awake()
        {
            if (controller == null) controller = GetComponent<PlayerController>();
            DetectionRangeScale = 1f;
        }

        void Update()
        {
            LightLevel = Torch.LightLevel(transform.position);
            IsInShadow = LightLevel < shadowThreshold;

            float scale = 1f;
            if (IsCrouching) scale *= crouchScale;
            if (IsInShadow) scale *= shadowScale;
            DetectionRangeScale = Mathf.Clamp(scale, 0.2f, 1f);
        }
    }
}
