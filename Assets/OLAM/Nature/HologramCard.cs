using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Olam.Core;
using Olam.UI;

namespace Olam.Nature
{
    /// <summary>
    /// Визор эко-сканера в духе Horizon Focus: компактная world-space плашка
    /// у объекта + мини-3D голограмма + диктор. Не fullscreen HUD внизу экрана.
    /// </summary>
    public class HologramCard : MonoBehaviour
    {
        public static HologramCard Instance { get; private set; }

        [SerializeField] float followSide = 0.95f;
        [SerializeField] float followUp = 0.55f;
        [SerializeField] float worldScale = 0.00135f;
        [SerializeField] float hideIfLookAwayDeg = 55f;

        Canvas canvas;
        TMP_Text titleText;
        TMP_Text statusText;
        TMP_Text bodyText;
        TMP_Text powerText;
        TMP_Text interactText;
        Button interactButton;
        Image portrait;
        AudioSource audioSource;
        HologramPreview preview;
        Transform focusRoot;
        CanvasGroup group;

        EncyclopediaEntry current;
        ScannableOrganism target;
        ScannableOrganism highlighted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            KillLegacyHud();
            BuildFocusUi();
            HideImmediate();
            if (interactButton != null)
                interactButton.onClick.AddListener(OnInteractPressed);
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
            ClearHighlight();
            if (Instance == this) Instance = null;
        }

        void LateUpdate()
        {
            if (current == null || target == null || focusRoot == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            // якорь у вида — плашка справа от силуэта, лицом к игроку
            var anchor = ResolveAnchor(target);
            var right = cam.transform.right;
            var up = Vector3.up;
            focusRoot.position = anchor + right * followSide + up * followUp;
            var toCam = cam.transform.position - focusRoot.position;
            if (toCam.sqrMagnitude > 0.001f)
                focusRoot.rotation = Quaternion.LookRotation(-toCam.normalized, up);

            // убрали взгляд далеко в сторону — свернуть (как «снял фокус»)
            var toTarget = anchor - cam.transform.position;
            if (toTarget.sqrMagnitude > 0.01f
                && Vector3.Angle(cam.transform.forward, toTarget) > hideIfLookAwayDeg)
                Hide();
        }

        public void Show(EncyclopediaEntry entry, ScannableOrganism organism)
        {
            current = entry;
            target = organism;
            if (focusRoot != null) focusRoot.gameObject.SetActive(true);
            if (canvas != null) canvas.enabled = true;
            if (group != null) group.alpha = 1f;
            Refresh();
            SetHighlight(organism);
            if (preview != null) preview.ShowFrom(organism);

            if (entry == null) return;
            var guide = OlamGuideVoice.Ensure();
            guide.SpeakEntry(entry);
            var clip = entry.GetNarration(Language.Ru) ?? entry.GetNarration();
            if (clip == null) return;
            if (guide != null && guide.GetComponent<AudioSource>() != null
                && guide.GetComponent<AudioSource>().isPlaying)
                return;
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            audioSource.mute = false;
            audioSource.volume = 1f;
            audioSource.Stop();
            audioSource.clip = clip;
            audioSource.Play();
        }

        public void Hide()
        {
            current = null;
            target = null;
            ClearHighlight();
            if (preview != null) preview.Clear();
            HideImmediate();
            if (audioSource != null) audioSource.Stop();
            OlamGuideVoice.Instance?.Stop();
        }

        void HideImmediate()
        {
            if (canvas != null) canvas.enabled = false;
            if (group != null) group.alpha = 0f;
            if (focusRoot != null) focusRoot.gameObject.SetActive(false);
        }

        void Refresh()
        {
            if (current == null) return;
            if (titleText != null)
                titleText.text = current.Title.Get();
            if (statusText != null)
            {
                var sci = current.ScientificName;
                var st = current.StatusLabel();
                statusText.text = string.IsNullOrEmpty(sci) ? st : $"{sci}  ·  {st}";
            }
            if (bodyText != null)
                bodyText.text = Compact(current.Description.Get(), 120);
            if (powerText != null)
            {
                var p = current.PowerFact.Get();
                powerText.text = string.IsNullOrEmpty(p) ? "" : $"⚡ {Compact(p, 80)}";
                powerText.gameObject.SetActive(!string.IsNullOrEmpty(p));
            }
            if (portrait != null)
            {
                bool has = current.Image != null;
                portrait.gameObject.SetActive(has);
                if (has) portrait.sprite = current.Image;
            }
            if (interactText != null)
            {
                var h = current.InteractHint.Get();
                interactText.text = h;
                bool show = !string.IsNullOrEmpty(h) || !string.IsNullOrEmpty(current.InteractActionId);
                if (interactButton != null) interactButton.gameObject.SetActive(show);
                else interactText.gameObject.SetActive(show);
            }
        }

        void OnInteractPressed() => target?.TriggerInteractAction();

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

        static Vector3 ResolveAnchor(ScannableOrganism org)
        {
            var rends = org.GetComponentsInChildren<Renderer>();
            if (rends != null && rends.Length > 0)
            {
                var b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                return b.center + Vector3.up * (b.extents.y * 0.15f);
            }
            return org.transform.position + Vector3.up * 0.9f;
        }

        void SetHighlight(ScannableOrganism org)
        {
            if (highlighted == org) return;
            ClearHighlight();
            highlighted = org;
            highlighted?.SetScanHighlight(true);
        }

        void ClearHighlight()
        {
            if (highlighted != null)
            {
                highlighted.SetScanHighlight(false);
                highlighted = null;
            }
        }

        void KillLegacyHud()
        {
            foreach (var c in GetComponentsInChildren<Canvas>(true))
            {
                // старые overlay/world — пересоберём Focus
                Destroy(c.gameObject);
            }
            titleText = statusText = bodyText = powerText = interactText = null;
            interactButton = null;
            canvas = null;
            portrait = null;
        }

        void BuildFocusUi()
        {
            OlamUiKit.EnsureEventSystem();

            focusRoot = new GameObject("FocusVisor").transform;
            focusRoot.SetParent(transform, false);

            var canvasGo = new GameObject("FocusCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasGo.transform.SetParent(focusRoot, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvas.sortingOrder = 80;
            group = canvasGo.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;
            scaler.referencePixelsPerUnit = 100f;

            var crt = (RectTransform)canvasGo.transform;
            crt.sizeDelta = new Vector2(520f, 340f);
            crt.localScale = Vector3.one * worldScale;
            crt.localPosition = Vector3.zero;

            // полупрозрачная «лазурная» плашка визора
            var card = OlamUiKit.Rect(crt, "Card", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            OlamUiKit.Fill(card, OlamUiKit.Alpha(OlamUiKit.Lapis, 0.82f));
            var edge = OlamUiKit.Rect(card, "Edge", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 3f));
            OlamUiKit.Fill(edge, OlamUiKit.Turquoise);
            var leftBar = OlamUiKit.Rect(card, "LeftBar", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 0f));
            OlamUiKit.Fill(leftBar, OlamUiKit.Alpha(OlamUiKit.Turquoise, 0.85f));

            var tl = new Vector2(0f, 1f);
            titleText = OlamUiKit.Label(card, "Title", tl, tl, new Vector2(18f, -12f),
                new Vector2(340f, 36f), 26f, OlamUiKit.Parchment, TextAlignmentOptions.TopLeft);
            statusText = OlamUiKit.Label(card, "Status", tl, tl, new Vector2(18f, -48f),
                new Vector2(340f, 22f), 15f, OlamUiKit.Turquoise, TextAlignmentOptions.TopLeft);
            statusText.fontStyle = FontStyles.Italic;
            bodyText = OlamUiKit.Label(card, "Body", tl, tl, new Vector2(18f, -74f),
                new Vector2(340f, 110f), 17f, OlamUiKit.Alpha(OlamUiKit.Parchment, 0.92f),
                TextAlignmentOptions.TopLeft);
            powerText = OlamUiKit.Label(card, "Power", tl, tl, new Vector2(18f, -190f),
                new Vector2(340f, 40f), 16f, OlamUiKit.TurquoiseSoft, TextAlignmentOptions.TopLeft);

            // портрет / иллюстрация справа сверху (если есть Sprite в Entry)
            var portRt = OlamUiKit.Rect(card, "Portrait", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(130f, 130f));
            portrait = OlamUiKit.Fill(portRt, Color.white);
            portrait.preserveAspect = true;
            portrait.gameObject.SetActive(false);

            var btn = OlamUiKit.Button(card, "Interact", new Vector2(0f, -140f), new Vector2(220f, 36f),
                OlamUiKit.Turquoise, OlamUiKit.Lapis, 18f, out interactText);
            var btnRt = (RectTransform)btn.transform;
            btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(-60f, 14f);
            interactButton = btn;
            interactButton.gameObject.SetActive(false);

            // 3D-макет слева сверху от плашки (мир, не UI)
            var prevGo = new GameObject("HoloPreview");
            prevGo.transform.SetParent(focusRoot, false);
            prevGo.transform.localPosition = new Vector3(-0.42f, 0.22f, -0.02f);
            preview = prevGo.AddComponent<HologramPreview>();
        }
    }
}
