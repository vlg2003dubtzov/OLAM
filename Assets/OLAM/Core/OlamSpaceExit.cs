using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace Olam.Core
{
    /// <summary>
    /// Выход из пространства: Esc + кнопка «← Назад» (биомы без OlamMissionPanel).
    /// </summary>
    public class OlamSpaceExit : MonoBehaviour
    {
        [SerializeField] string exitScene = "OlamHub";
        [SerializeField] LText label = new("← Назад", "← Orqaga", "← Back");
        [SerializeField] bool buildButton = true;

        bool loading;
        TMP_Text labelText;

        void Start()
        {
            if (buildButton) BuildButton();
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
                Exit();
        }

        public void Exit()
        {
            if (loading || string.IsNullOrEmpty(exitScene)) return;
            loading = true;
            SceneManager.LoadScene(exitScene);
        }

        void BuildButton()
        {
            var canvasGo = new GameObject("OLAM_SpaceExitCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 180;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var btnGo = new GameObject("BackButton", typeof(RectTransform));
            btnGo.transform.SetParent(canvasGo.transform, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-28f, -28f);
            rt.sizeDelta = new Vector2(200f, 64f);

            var img = btnGo.AddComponent<Image>();
            img.color = new Color(0.12f, 0.28f, 0.48f, 0.88f);
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(Exit);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(btnGo.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            labelText = textGo.AddComponent<TextMeshProUGUI>();
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.fontSize = 28f;
            labelText.color = new Color(0.96f, 0.93f, 0.86f);
            labelText.text = label.Get();

            if (Localization.Instance != null)
                Localization.Instance.Changed += () => { if (labelText != null) labelText.text = label.Get(); };
        }
    }
}
