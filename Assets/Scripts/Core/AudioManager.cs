using System.Collections.Generic;
using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Persistent music + SFX player. Creates itself before the first scene loads,
    /// so nothing has to be wired in the Inspector.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float musicVolume = 0.45f;
        [Range(0f, 1f)] public float sfxVolume = 0.85f;

        AudioSource musicSource;
        AudioSource sfxSource;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        string currentMusic = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("~AudioManager");
            go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume;
        }

        AudioClip Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            AudioClip clip;
            if (cache.TryGetValue(path, out clip)) return clip;
            clip = Resources.Load<AudioClip>(path);
            cache[path] = clip;
            if (clip == null) Debug.LogWarning("[Duskblade] Missing audio clip at Resources/" + path);
            return clip;
        }

        public void PlayMusic(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (currentMusic == path && musicSource.isPlaying) return;

            AudioClip clip = Load(path);
            if (clip == null) return;

            currentMusic = path;
            musicSource.clip = clip;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        public void StopMusic()
        {
            currentMusic = "";
            if (musicSource != null) musicSource.Stop();
        }

        public void PlaySfx(string path)
        {
            PlaySfx(path, 1f);
        }

        public void PlaySfx(string path, float volume)
        {
            AudioClip clip = Load(path);
            if (clip == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume) * sfxVolume);
        }
    }
}
