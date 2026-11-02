using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Olam.Core
{
    /// <summary>
    /// Фоновый BGM — тот же тёплый саундтрек, что в промо (Resources/Music/OLAM_bgm_warm).
    /// Живёт на отдельном DontDestroyOnLoad-объекте (не на OLAM_Systems!).
    /// Во время речи диктора громкость плавно уходит вниз (duck).
    /// </summary>
    public class OlamAmbientMusic : MonoBehaviour
    {
        public static OlamAmbientMusic Instance { get; private set; }

        [SerializeField] AudioClip clip;
        [SerializeField] AudioSource source;
        [SerializeField] [Range(0f, 1f)] float volume = 0.26f;
        [Tooltip("Громкость BGM, пока говорит диктор / narration.")]
        [SerializeField] [Range(0.02f, 0.25f)] float duckedVolume = 0.07f;
        [SerializeField] float duckFadeSec = 0.35f;
        [SerializeField] string resourcesPath = "Music/OLAM_bgm_warm";
        [SerializeField] bool playOnStart = true;

        float targetVol;
        Coroutine fadeCo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("OLAM_AmbientMusic");
            go.AddComponent<OlamAmbientMusic>();
        }

        /// <summary>Гарантирует отдельный синглтон (не на OLAM_Systems).</summary>
        public static OlamAmbientMusic Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("OLAM_AmbientMusic");
            return go.AddComponent<OlamAmbientMusic>();
        }

        void Awake()
        {
            // Дубликат на OLAM_Systems / повторный Bootstrap — только компонент, НЕ весь объект!
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            // Если повесили на общий хаб сцен — переезжаем на свой GO, иначе DDOL утащит EcoScanner/GuideVoice
            if (IsSharedHub())
            {
                var host = new GameObject("OLAM_AmbientMusic");
                var neu = host.AddComponent<OlamAmbientMusic>();
                neu.clip = clip;
                neu.volume = volume;
                neu.duckedVolume = duckedVolume;
                neu.duckFadeSec = duckFadeSec;
                neu.resourcesPath = resourcesPath;
                neu.playOnStart = playOnStart;
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 180;
            source.volume = volume;
            targetVol = volume;

            if (clip == null)
                clip = Resources.Load<AudioClip>(resourcesPath);
            if (clip != null)
                source.clip = clip;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        bool IsSharedHub()
        {
            if (gameObject.name == "OLAM_AmbientMusic") return false;
            // строковые имена — Core не ссылается на Nature-сборку
            return GetComponent<OlamGuideVoice>() != null
                   || GetComponent<Localization>() != null
                   || GetComponent("EcoScanner") != null
                   || GetComponent("GazeScanner") != null
                   || GetComponent("QuestManager") != null;
        }

        void Start()
        {
            if (playOnStart) Play();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (playOnStart) Play();
        }

        public void Play()
        {
            if (source == null) return;
            if (source.clip == null && clip != null) source.clip = clip;
            if (source.clip == null)
            {
                clip = Resources.Load<AudioClip>(resourcesPath);
                source.clip = clip;
            }
            if (source.clip == null) return;
            if (!source.isPlaying) source.Play();
        }

        public void Stop()
        {
            if (source != null && source.isPlaying) source.Stop();
        }

        public void SetVolume(float v)
        {
            volume = Mathf.Clamp01(v);
            if (source != null && fadeCo == null)
                source.volume = volume;
            targetVol = volume;
        }

        /// <summary>Приглушить под речь диктора.</summary>
        public void Duck()
        {
            FadeTo(duckedVolume);
        }

        /// <summary>Вернуть нормальную громкость после речи.</summary>
        public void Unduck()
        {
            FadeTo(volume);
        }

        void FadeTo(float v)
        {
            targetVol = Mathf.Clamp01(v);
            if (!isActiveAndEnabled)
            {
                if (source != null) source.volume = targetVol;
                return;
            }
            if (fadeCo != null) StopCoroutine(fadeCo);
            fadeCo = StartCoroutine(FadeRoutine(targetVol));
        }

        IEnumerator FadeRoutine(float to)
        {
            if (source == null) yield break;
            float from = source.volume;
            float t = 0f;
            float dur = Mathf.Max(0.05f, duckFadeSec);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(from, to, t / dur);
                yield return null;
            }
            source.volume = to;
            fadeCo = null;
        }
    }
}
