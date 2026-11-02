using UnityEngine;
using UnityEngine.SceneManagement;

namespace Olam.Core
{
    /// <summary>
    /// Сопровождение Дмитрия: narration карточек + cue на действия.
    /// Cue: Resources/Guide/{cueId}_ru.mp3. Голос гида всегда RU (Dmitry).
    /// </summary>
    public class OlamGuideVoice : MonoBehaviour
    {
        public static OlamGuideVoice Instance { get; private set; }

        [SerializeField] AudioSource source;
        [SerializeField] bool playSceneWelcome = true;
        [SerializeField] float welcomeDelay = 0.85f;
        [SerializeField] [Range(0f, 1f)] float volume = 1f;
        [SerializeField] [Range(1f, 4f)] float telemostGain = 2.8f;
        [SerializeField] bool duckOthers = true;
        [SerializeField] [Range(0.03f, 0.4f)] float duckLevel = 0.08f;

        string lastWelcomeScene;
        float appliedGain = 1f;
        AudioSource[] ducked;
        float[] duckedVolumes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            Ensure();
        }

        public static OlamGuideVoice Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("OLAM_GuideVoice");
            DontDestroyOnLoad(go);
            return go.AddComponent<OlamGuideVoice>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            // не утаскивать OLAM_Systems — переезд на свой объект
            if (gameObject.name != "OLAM_GuideVoice"
                && (GetComponent<Localization>() != null
                    || GetComponent("EcoScanner") != null
                    || GetComponent("GazeScanner") != null
                    || GetComponent("QuestManager") != null))
            {
                var host = new GameObject("OLAM_GuideVoice");
                DontDestroyOnLoad(host);
                var neu = host.AddComponent<OlamGuideVoice>();
                neu.playSceneWelcome = playSceneWelcome;
                neu.welcomeDelay = welcomeDelay;
                neu.volume = volume;
                neu.telemostGain = telemostGain;
                neu.duckOthers = duckOthers;
                neu.duckLevel = duckLevel;
                Destroy(this);
                return;
            }

            Instance = this;
            if (gameObject.name == "OLAM_GuideVoice")
                DontDestroyOnLoad(gameObject);

            EnsureSource();
            appliedGain = telemostGain;
            OlamAmbientMusic.Ensure();

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void EnsureSource()
        {
            if (source == null) source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.mute = false;
            source.enabled = true;
            source.volume = volume;
            source.outputAudioMixerGroup = null;
        }

        void Start()
        {
            if (playSceneWelcome)
                Invoke(nameof(PlaySceneWelcome), welcomeDelay);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!playSceneWelcome) return;
            CancelInvoke(nameof(PlaySceneWelcome));
            Invoke(nameof(PlaySceneWelcome), welcomeDelay);
        }

        void Update()
        {
            if (ducked != null && (source == null || !source.isPlaying))
                Unduck();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Unduck();
            if (Instance == this) Instance = null;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            var g = appliedGain;
            if (g <= 1.001f) return;
            for (int i = 0; i < data.Length; i++)
            {
                var s = data[i] * g;
                if (s > 0.97f) s = 0.97f;
                else if (s < -0.97f) s = -0.97f;
                data[i] = s;
            }
        }

        public void SpeakEntry(EncyclopediaEntry entry)
        {
            if (entry == null) return;
            var clip = entry.GetNarration(Language.Ru);
            if (clip == null) clip = entry.GetNarration();
            if (clip == null)
            {
                Debug.LogWarning($"OLAM GuideVoice: нет narration для '{entry.Id}'");
                return;
            }
            Speak(clip);
        }

        public void SpeakCue(string cueId)
        {
            if (string.IsNullOrEmpty(cueId)) return;
            var clip = Resources.Load<AudioClip>($"Guide/{cueId}_ru");
            if (clip == null)
            {
                Debug.LogWarning($"OLAM GuideVoice: нет cue Resources/Guide/{cueId}_ru");
                return;
            }
            Speak(clip);
        }

        public void Speak(AudioClip clip)
        {
            if (clip == null) return;
            EnsureSource();
            if (source == null) return;
            if (clip.length > 0f && clip.length < 0.05f)
            {
                Debug.LogWarning($"OLAM GuideVoice: клип '{clip.name}' слишком короткий ({clip.length:F3}s)");
                return;
            }

            // всегда перебиваем предыдущую реплику (welcome не блокирует скан)
            source.Stop();
            source.spatialBlend = 0f;
            source.mute = false;
            source.volume = volume;
            appliedGain = telemostGain;
            if (duckOthers) DuckOthers();
            source.clip = clip;
            source.time = 0f;
            source.Play();
            if (!source.isPlaying)
            {
                // запас: OneShot, если Play молчит (иногда после Stop)
                source.PlayOneShot(clip, volume);
            }
            Debug.Log($"OLAM GuideVoice: play '{clip.name}' len={clip.length:F1}s");
        }

        public void Stop()
        {
            if (source != null) source.Stop();
            Unduck();
        }

        public void PlaySceneWelcome()
        {
            var name = SceneManager.GetActiveScene().name;
            if (name == lastWelcomeScene && source != null && source.isPlaying)
                return;
            lastWelcomeScene = name;
            var cue = name switch
            {
                "NatureDome" => "welcome_naturedome",
                "Biome_Desert" => "welcome_desert",
                "Biome_Adyr" => "welcome_adyr",
                "Biome_Mountains" => "welcome_mountains",
                "Biome_Tugai" => "welcome_tugai",
                "ChatkalNightTrail" => "welcome_chatkal",
                "ToprakKala" => "welcome_toprak",
                "Tandoor" => "welcome_tandoor",
                "OlamHub" => "welcome_hub",
                _ => null
            };
            if (cue != null) SpeakCue(cue);
        }

        void DuckOthers()
        {
            Unduck();
            OlamAmbientMusic.Instance?.Duck();
            var ambientSrc = OlamAmbientMusic.Instance != null
                ? OlamAmbientMusic.Instance.GetComponent<AudioSource>()
                : null;
            var all = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var list = new System.Collections.Generic.List<AudioSource>();
            var vols = new System.Collections.Generic.List<float>();
            foreach (var a in all)
            {
                if (a == null || a == source) continue;
                if (a == ambientSrc) continue;
                if (!a.isPlaying) continue;
                list.Add(a);
                vols.Add(a.volume);
                a.volume = Mathf.Min(a.volume * 0.3f, duckLevel);
            }
            if (list.Count == 0) return;
            ducked = list.ToArray();
            duckedVolumes = vols.ToArray();
        }

        void Unduck()
        {
            OlamAmbientMusic.Instance?.Unduck();
            if (ducked == null) return;
            for (int i = 0; i < ducked.Length; i++)
            {
                if (ducked[i] != null)
                    ducked[i].volume = duckedVolumes[i];
            }
            ducked = null;
            duckedVolumes = null;
        }
    }
}
