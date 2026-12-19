using UnityEngine;

namespace Duskblade
{
    /// <summary>Level objectives, HUD updates, respawn point and falling out of the world.</summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Level")]
        public int levelIndex = 0;
        public int totalSigils = 3;
        public bool requiresKey = false;
        public float killY = -14f;

        [Header("Refs (auto-found when empty)")]
        public PlayerHealth player;
        public PlayerController controller;
        public Transform respawnPoint;

        int sigils;

        void Awake()
        {
            GameSession.BeginLevel(levelIndex);
            if (player == null) player = FindObjectOfType<PlayerHealth>();
            if (controller == null) controller = FindObjectOfType<PlayerController>();
        }

        void Start()
        {
            if (player != null && respawnPoint != null)
            {
                player.transform.position = respawnPoint.position;
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.velocity = Vector2.zero;
            }

            RefreshHud();

            if (UIManager.Instance != null) UIManager.Instance.SetLevel(levelIndex + 1, GameConfig.LevelScenes.Length);
            else if (HUD.Instance != null) HUD.Instance.SetLevel(levelIndex + 1, GameConfig.LevelScenes.Length);

            if (HUD.Instance != null)
            {
                HUD.Instance.SetObjective(requiresKey
                    ? "Find the gate key, then reach the sanctum gate"
                    : "Reach the temple gate without raising the alarm");
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMusic(levelIndex == 0 ? GameConfig.Res.MusicCourt : GameConfig.Res.MusicSanctum);
            }
        }

        void Update()
        {
            if (player == null || player.IsDead) return;
            if (player.transform.position.y < killY) OnFellIntoTheDark();
        }

        void OnFellIntoTheDark()
        {
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;

            if (respawnPoint != null) player.transform.position = respawnPoint.position;

            player.TakeDamage(1, player.transform.position + Vector3.up);
            if (HUD.Instance != null) HUD.Instance.ShowToast("You fell into the dark", 1.6f);
        }

        public void AddSigil()
        {
            sigils++;
            GameSession.SigilsThisLevel = sigils;
            GameSession.SigilsTotal++;
            GameSession.Score += 50;
            RefreshHud();
        }

        public void OnKeyTaken()
        {
            GameSession.HasKey = true;
            RefreshHud();
            if (HUD.Instance != null) HUD.Instance.ShowToast("Gate key acquired", 2f);
        }

        void RefreshHud()
        {
            if (HUD.Instance == null) return;
            HUD.Instance.SetSigils(sigils, totalSigils);
            HUD.Instance.SetKey(GameSession.HasKey);
            if (player != null) HUD.Instance.SetHearts(player.hearts, player.maxHearts);
        }
    }
}
