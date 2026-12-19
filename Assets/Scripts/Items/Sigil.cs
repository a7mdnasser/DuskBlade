using UnityEngine;

namespace Duskblade
{
    /// <summary>Collectible temple sigil. Optional score, shown on the HUD.</summary>
    public class Sigil : MonoBehaviour
    {
        public GameObject collectEffect;
        public float bobSpeed = 2.2f;
        public float bobAmount = 0.16f;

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
            if (lm != null) lm.AddSigil();

            if (collectEffect != null) Instantiate(collectEffect, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Sigil);

            Destroy(gameObject);
        }
    }
}
