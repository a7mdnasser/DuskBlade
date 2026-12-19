using UnityEngine;

namespace Duskblade
{
    /// <summary>The sanctum gate key. Required to finish level 2.</summary>
    public class GateKey : MonoBehaviour
    {
        public GameObject collectEffect;
        public float bobSpeed = 2.6f;
        public float bobAmount = 0.2f;

        Vector3 startPos;
        bool taken;

        void Start()
        {
            startPos = transform.position;
        }

        void Update()
        {
            transform.position = startPos + new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobAmount, 0f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || other == null) return;
            if (other.GetComponentInParent<PlayerStealth>() == null) return;

            taken = true;

            LevelManager lm = FindObjectOfType<LevelManager>();
            if (lm != null) lm.OnKeyTaken();

            if (collectEffect != null) Instantiate(collectEffect, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Key);

            Destroy(gameObject);
        }
    }
}
