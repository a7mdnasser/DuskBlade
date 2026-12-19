using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Duskblade
{
    /// <summary>
    /// Wall torch: a flickering 2D point light that also tells the stealth system
    /// how bright a position is. Shadowed ground makes the assassin harder to see.
    /// </summary>
    public class Torch : MonoBehaviour
    {
        static readonly List<Torch> active = new List<Torch>();

        [Header("Light")]
        public float radius = 4.5f;
        public float intensity = 1.35f;
        public float flickerSpeed = 5f;
        public float flickerAmount = 0.18f;

        Light2D light2D;
        float seed;

        void Awake()
        {
            light2D = GetComponentInChildren<Light2D>();
            seed = Random.Range(0f, 100f);
        }

        void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
        }

        void OnDisable()
        {
            active.Remove(this);
        }

        void Update()
        {
            if (light2D == null) return;
            float n = Mathf.PerlinNoise(Time.time * flickerSpeed, seed);
            light2D.intensity = intensity * (1f - flickerAmount + flickerAmount * 2f * n);
        }

        /// <summary>0 = pitch dark, 1 = standing right next to a flame.</summary>
        public static float LightLevel(Vector2 position)
        {
            float level = 0f;
            for (int i = 0; i < active.Count; i++)
            {
                Torch t = active[i];
                if (t == null) continue;
                float d = Vector2.Distance(position, t.transform.position);
                if (d < t.radius) level += 1f - (d / t.radius);
            }
            return Mathf.Clamp01(level);
        }
    }
}
