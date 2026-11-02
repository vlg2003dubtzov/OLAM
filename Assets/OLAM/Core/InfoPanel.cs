using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Olam.UI;

namespace Olam.Core
{
    /// <summary>
    /// Карточка энциклопедии — компактная синяя плашка на экране (как миссия), не World Space.
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        public static InfoPanel Instance { get; private set; }

        [SerializeField] Canvas canvas;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text scientificText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] Image image;
        [SerializeField] AudioSource narrationSource;

        EncyclopediaEntry current;
        CanvasGroup group;
        float hideAt;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            KillLegacyWorldCanvas();
            BuildHud();
            HideImmediate();
        }

        void OnEnable()
        {
            if (Localization.Instance != null)
                Localization.Instance.Changed += Refresh;
        }

        void OnDisable()
        {
            if (Localization.Instance != null)
                Localization.Instance.Changed -= Refresh;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (group == null || current == null) return;
            if (hideAt > 0f && Time.unscaledTime >= hideAt)
                Hide();
        }

        public void Show(EncyclopediaEntry entry, bool playNarration = true)
        {
            current = entry;
            if (canvas != null) canvas.enabled = true;
            if (group != null) group.alpha = 1f;
            hideAt = Time.unscaledTime + 14f;
            Refresh();

            if (!playNarration || entry == null) return;
            if (OlamGuideVoice.Instance != null)
                OlamGuideVoice.Instance.SpeakEntry(entry);
            else if (narrationSource != null)
            {
                var clip = entry.GetNarration();
                if (clip == null) return;
                narrationSource.clip = clip;
                narrationSource.Play();
            }
        }

        public void Hide()
        {
            current = null;
            HideImmediate();
            if (narrationSource != null) narrationSource.Stop();
            OlamGuideVoice.Instance?.Stop();
        }

        void HideImmediate()
        {
            if (canvas != null) canvas.enabled = false;
            if (group != null) group.alpha = 0f;
        }

        void Refresh()
        {
            if (current == null) return;
            if (titleText != null) titleText.text = current.Title.Get();
            if (scientificText != null) scientificText.text = current.ScientificName;
            if (bodyText != null) bodyText.text = Compact(current.Description.Get(), 160);
            if (image != null)
            {
                image.sprite = current.Image;
                image.enabled = current.Image != null;
                image.gameObject.SetActive(current.Image != null);
            }
        }

        static string Compact(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            if (s.Length <= max) return s;
            var cut = s.Substring(0, max);
            var sp = cut.LastIndexOf(' ');
            if (sp > max / 2) cut = cut.Substring(0, sp);
            return cut.TrimEnd('.', ',', ';', ' ') + "…";
        }

        void KillLegacyWorldCanvas()
        {
            // старый World Space InfoPanel из builders — гасим целиком
            foreach (var c in GetComponentsInChildren<Canvas>(true))
            {
                if (c.renderMode == RenderMode.WorldSpace)
                {
                    c.enabled = false;
                    c.gameObject.SetActive(false);
                }
            }
        }

        void BuildHud()
        {
            OlamUiKit.EnsureEventSystem();
            canvas = OlamUiKit.Overlay("OLAM_InfoCard", 210, transform);
            group = canvas.GetComponent<CanvasGroup>();
            var root = canvas.transform;

            // внизу по центру — компактный синий квадрат, рядом с карточками миссии
            var bottom = new Vector2(0.5f, 0f);
            var card = OlamUiKit.Rect(root, "Card", bottom, bottom, bottom,
                new Vector2(0f, 36f), new Vector2(720f, 200f));
            OlamUiKit.Fill(card, OlamUiKit.Alpha(OlamUiKit.Lapis, 0.92f));
            OlamUiKit.Fill(OlamUiKit.Rect(card, "Line", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 4f)), OlamUiKit.Turquoise);

            var topLeft = new Vector2(0f, 1f);
            titleText = OlamUiKit.Label(card, "Title", topLeft, topLeft, new Vector2(24f, -16f),
                new Vector2(670f, 36f), 28f, OlamUiKit.Parchment, TextAlignmentOptions.TopLeft);
            scientificText = OlamUiKit.Label(card, "Scientific", topLeft, topLeft, new Vector2(24f, -50f),
                new Vector2(670f, 26f), 18f, OlamUiKit.Turquoise, TextAlignmentOptions.TopLeft);
            scientificText.fontStyle = FontStyles.Italic;
            bodyText = OlamUiKit.Label(card, "Body", topLeft, topLeft, new Vector2(24f, -80f),
                new Vector2(670f, 100f), 20f, OlamUiKit.Alpha(OlamUiKit.Parchment, 0.9f), TextAlignmentOptions.TopLeft);

            var imgRt = OlamUiKit.Rect(card, "Image", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -16f), new Vector2(72f, 72f));
            image = imgRt.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;

            if (narrationSource == null)
                narrationSource = gameObject.GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            narrationSource.playOnAwake = false;
            narrationSource.spatialBlend = 0f;
            narrationSource.volume = 1f;
            narrationSource.priority = 0;
        }
    }
}
