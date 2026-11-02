using System.Text;
using Olam.UI;
using TMPro;
using UnityEngine;

namespace Olam.Core
{
    /// <summary>
    /// Полевой дневник ученика: вопрос урока + чеклист находок.
    /// Рисуется как экранная плашка (HUD), не мировым TMP в воздухе.
    /// </summary>
    public class FieldNotebook : MonoBehaviour
    {
        public static FieldNotebook Instance { get; private set; }

        [System.Serializable]
        public class Item
        {
            public string id;
            public LText title;
            public EncyclopediaEntry entry;
            [HideInInspector] public bool found;
        }

        [SerializeField] LText lessonQuestion = new LText(
            "Как узнать снежного барса по следу и что растёт рядом?",
            "Qor qoplonini izidan qanday bilamiz va yonida nima o‘sadi?",
            "How do we recognize a snow leopard by its track, and what grows nearby?");

        [SerializeField] Item[] items;
        [SerializeField] TMP_Text questionText;
        [SerializeField] TMP_Text listText;
        [SerializeField] Canvas canvas;

        static readonly LText NotebookKicker = new("Полевой дневник", "Dala daftari", "Field notebook");

        void Awake()
        {
            Instance = this;
            EnsureHud();
        }

        void OnEnable()
        {
            if (Localization.Instance != null)
                Localization.Instance.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (Localization.Instance != null)
                Localization.Instance.Changed -= Refresh;
        }

        public void MarkFound(string id)
        {
            if (items == null) return;
            foreach (var item in items)
            {
                if (item == null || item.found || item.id != id) continue;
                item.found = true;
                if (item.entry != null)
                    InfoPanel.Instance?.Show(item.entry);
                Refresh();
                CheckComplete();
                return;
            }
        }

        public void MarkFound(EncyclopediaEntry entry)
        {
            if (entry == null) return;
            MarkFound(entry.Id);
        }

        void CheckComplete()
        {
            foreach (var item in items)
                if (item != null && !item.found) return;
            QuestManager.Instance?.Report("field_notebook");
        }

        /// <summary>Убирает мировой холст и собирает читаемую плашку слева снизу.</summary>
        void EnsureHud()
        {
            // старые мировые подписи / холст в сцене — выключить
            foreach (var c in GetComponentsInChildren<Canvas>(true))
            {
                if (c.renderMode == RenderMode.WorldSpace)
                    c.gameObject.SetActive(false);
            }

            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay && questionText != null && listText != null)
            {
                canvas.enabled = true;
                return;
            }

            OlamUiKit.EnsureEventSystem();
            canvas = OlamUiKit.Overlay("OLAM_FieldNotebook", 190, transform);
            var root = canvas.transform;
            var corner = new Vector2(0f, 0f);
            var panel = OlamUiKit.Rect(root, "Notebook", corner, corner, corner, new Vector2(32f, 32f), new Vector2(480f, 280f));
            OlamUiKit.Fill(panel, OlamUiKit.Alpha(OlamUiKit.Lapis, 0.88f));
            OlamUiKit.Fill(OlamUiKit.Rect(panel, "Stripe", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(6f, 0f)), OlamUiKit.Turquoise);

            var top = new Vector2(0f, 1f);
            var kicker = OlamUiKit.Label(panel, "Kicker", top, top, new Vector2(24f, -18f), new Vector2(430f, 28f),
                20f, OlamUiKit.Turquoise, TextAlignmentOptions.TopLeft);
            kicker.fontStyle = FontStyles.UpperCase;
            kicker.characterSpacing = 4f;
            kicker.text = NotebookKicker.Get();

            questionText = OlamUiKit.Label(panel, "Question", top, top, new Vector2(24f, -48f), new Vector2(430f, 70f),
                22f, OlamUiKit.Alpha(OlamUiKit.Parchment, 0.9f), TextAlignmentOptions.TopLeft);
            questionText.fontStyle = FontStyles.Italic;

            listText = OlamUiKit.Label(panel, "List", top, top, new Vector2(24f, -128f), new Vector2(430f, 140f),
                22f, OlamUiKit.Parchment, TextAlignmentOptions.TopLeft);
        }

        void Refresh()
        {
            if (questionText != null)
                questionText.text = lessonQuestion.Get();

            if (listText == null || items == null) return;
            var sb = new StringBuilder();
            int done = 0;
            foreach (var item in items)
            {
                if (item == null) continue;
                if (item.found) done++;
                sb.Append(item.found ? "●  " : "○  ");
                sb.AppendLine(item.title.Get());
            }
            sb.AppendLine();
            sb.Append($"{done}/{items.Length}");
            listText.text = sb.ToString();

            var kicker = transform.Find("OLAM_FieldNotebook/Notebook/Kicker");
            if (kicker != null)
            {
                var tmp = kicker.GetComponent<TMP_Text>();
                if (tmp != null) tmp.text = NotebookKicker.Get();
            }
        }
    }
}
