using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Olam.Core;
using Olam.UI;

namespace Olam.Nature
{
    /// <summary>
    /// Эко-сканер desktop/VR: луч из камеры.
    /// F (или E) — карточка + озвучка Дмитрия по виду под прицелом.
    /// Наведение (dwell) остаётся запасным, но RaycastAll — чтобы земля не перекрывала растение.
    /// Мягкая метка центра экрана (не FPS-прицел) — ориентация взгляда в биомах.
    /// </summary>
    public class GazeScanner : MonoBehaviour
    {
        public static GazeScanner Instance { get; private set; }

        [SerializeField] float maxDistance = 28f;
        [SerializeField] float dwellSeconds = 0.55f;
        [SerializeField] bool enableDwellScan = true; // наведение ≈0.55 с → карточка + Дмитрий; F/E — сразу
        [SerializeField] LayerMask hitMask = ~0;
        [SerializeField] bool requireEcoScanner = true;
        [SerializeField] GameObject reticle;
        [SerializeField] Color aimColor = new(0.2f, 0.85f, 1f, 0.9f);
        [SerializeField] Color readyColor = new(0.35f, 1f, 0.55f, 0.95f);
        [SerializeField] bool showHudAim = true;

        Camera cam;
        ScannableOrganism aiming;
        ScannableOrganism lastScanned;
        ScannableOrganism aimFx;
        float dwell;
        Renderer reticleRend;
        Canvas hudCanvas;
        Image hudDot;
        Image hudH;
        Image hudV;
        Image hudRing;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (reticle != null)
            {
                reticleRend = reticle.GetComponentInChildren<Renderer>();
                reticle.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            EnsureSystems();
            if (requireEcoScanner && EcoScanner.Instance == null)
            {
                SetHudVisible(false);
                return;
            }

            aiming = FindAimedOrganism();
            bool onTarget = aiming != null;
            UpdateAimFx(aiming);
            UpdateReticle(onTarget,
                onTarget
                    ? aiming.transform.position + Vector3.up * 0.6f
                    : cam.transform.position + cam.transform.forward * 2.5f);
            UpdateHudAim(onTarget);

            var keys = Keyboard.current;
            var mouse = Mouse.current;
            bool fire = keys != null && (keys.fKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame);
            if (!fire && mouse != null && mouse.leftButton.wasPressedThisFrame)
                fire = true;
            if (fire)
            {
                if (aiming != null)
                    TriggerScan(aiming);
                return;
            }

            if (aiming == null)
            {
                dwell = 0f;
                return;
            }

            if (!enableDwellScan) return;
            if (aiming == lastScanned) return;

            dwell += Time.unscaledDeltaTime;
            if (dwell < dwellSeconds) return;
            TriggerScan(aiming);
        }

        void TriggerScan(ScannableOrganism org)
        {
            if (org == null) return;
            lastScanned = org;
            dwell = 0f;
            EcoScanner.Instance?.Scan(org);
        }

        /// <summary>Ближайший ScannableOrganism по лучу (все хиты), иначе сфера вокруг точки прицела.</summary>
        ScannableOrganism FindAimedOrganism()
        {
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            var hits = Physics.RaycastAll(ray, maxDistance, hitMask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var org = hit.collider.GetComponentInParent<ScannableOrganism>();
                if (org != null && org.Entry != null) return org;
            }

            // запас: растение без коллайдера на меши — ищем рядом с точкой на луче
            var probe = ray.GetPoint(Mathf.Min(6f, maxDistance * 0.35f));
            var cols = Physics.OverlapSphere(probe, 2.2f, hitMask, QueryTriggerInteraction.Collide);
            ScannableOrganism best = null;
            float bestDist = float.MaxValue;
            foreach (var c in cols)
            {
                var org = c.GetComponentInParent<ScannableOrganism>();
                if (org == null || org.Entry == null) continue;
                float d = Vector3.Distance(probe, org.transform.position);
                if (d < bestDist) { bestDist = d; best = org; }
            }
            if (best != null) return best;

            // последний шанс: все сканы в радиусе от камеры по направлению взгляда
            foreach (var org in FindObjectsByType<ScannableOrganism>(FindObjectsSortMode.None))
            {
                if (org == null || org.Entry == null) continue;
                var to = org.transform.position + Vector3.up * 0.4f - cam.transform.position;
                float dist = to.magnitude;
                if (dist > maxDistance || dist < 0.3f) continue;
                float ang = Vector3.Angle(cam.transform.forward, to);
                if (ang < 12f) return org;
            }
            return null;
        }

        void EnsureSystems()
        {
            if (EcoScanner.Instance == null)
            {
                var go = GameObject.Find("OLAM_Systems") ?? gameObject;
                if (go.GetComponent<EcoScanner>() == null) go.AddComponent<EcoScanner>();
            }
            if (HologramCard.Instance == null)
            {
                var card = FindFirstObjectByType<HologramCard>(FindObjectsInactive.Include);
                if (card == null)
                {
                    var go = new GameObject("HologramCard");
                    go.AddComponent<HologramCard>();
                }
                else if (!card.gameObject.activeInHierarchy)
                    card.gameObject.SetActive(true);
            }
            OlamGuideVoice.Ensure();
            EnsureAudioListener();
            if (showHudAim) EnsureHudAim();
        }

        void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            if (cam != null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        void EnsureHudAim()
        {
            if (hudCanvas != null) return;
            OlamUiKit.EnsureEventSystem();
            hudCanvas = OlamUiKit.Overlay("OLAM_GazeAim", 160, transform);
            // не перехватывать клики по миру / UI
            var cg = hudCanvas.GetComponent<CanvasGroup>();
            if (cg != null) cg.blocksRaycasts = false;
            var ray = hudCanvas.GetComponent<GraphicRaycaster>();
            if (ray != null) ray.enabled = false;

            var root = hudCanvas.transform;
            var mid = new Vector2(0.5f, 0.5f);

            // мягкий «плюс» + точка — музейный ориентир, не оружейный прицел
            var ringRt = OlamUiKit.Rect(root, "Ring", mid, mid, mid, Vector2.zero, new Vector2(22f, 22f));
            hudRing = OlamUiKit.Fill(ringRt, OlamUiKit.Alpha(OlamUiKit.Turquoise, 0.22f));

            var hRt = OlamUiKit.Rect(root, "H", mid, mid, mid, Vector2.zero, new Vector2(26f, 2f));
            hudH = OlamUiKit.Fill(hRt, OlamUiKit.Alpha(OlamUiKit.Turquoise, 0.55f));

            var vRt = OlamUiKit.Rect(root, "V", mid, mid, mid, Vector2.zero, new Vector2(2f, 26f));
            hudV = OlamUiKit.Fill(vRt, OlamUiKit.Alpha(OlamUiKit.Turquoise, 0.55f));

            var dRt = OlamUiKit.Rect(root, "Dot", mid, mid, mid, Vector2.zero, new Vector2(5f, 5f));
            hudDot = OlamUiKit.Fill(dRt, OlamUiKit.Alpha(OlamUiKit.Parchment, 0.85f));

            SetHudVisible(true);
        }

        void UpdateHudAim(bool onTarget)
        {
            if (!showHudAim || hudCanvas == null) return;
            SetHudVisible(true);
            var c = onTarget ? readyColor : aimColor;
            var soft = new Color(c.r, c.g, c.b, onTarget ? 0.7f : 0.45f);
            var cream = onTarget
                ? OlamUiKit.Alpha(OlamUiKit.Parchment, 0.95f)
                : OlamUiKit.Alpha(OlamUiKit.Parchment, 0.75f);
            if (hudH != null) hudH.color = soft;
            if (hudV != null) hudV.color = soft;
            if (hudRing != null) hudRing.color = new Color(c.r, c.g, c.b, onTarget ? 0.35f : 0.18f);
            if (hudDot != null) hudDot.color = cream;
        }

        void SetHudVisible(bool visible)
        {
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(visible && showHudAim);
        }

        void UpdateReticle(bool onTarget, Vector3 worldPos)
        {
            if (reticle == null) return;
            reticle.SetActive(true);
            reticle.transform.position = worldPos;
            if (cam != null)
                reticle.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
            if (reticleRend != null && reticleRend.material != null && reticleRend.material.HasProperty("_BaseColor"))
                reticleRend.material.SetColor("_BaseColor", onTarget ? readyColor : aimColor);
        }

        public void ClearGazeLock()
        {
            lastScanned = null;
            dwell = 0f;
            UpdateAimFx(null);
        }

        /// <summary>Лёгкий tint при наведении (до скана) — как захват Focus.</summary>
        void UpdateAimFx(ScannableOrganism next)
        {
            if (aimFx == next) return;
            // не гасим подсветку уже открытой карточки
            if (aimFx != null && (HologramCard.Instance == null || aimFx != lastScanned))
                aimFx.SetScanHighlight(false);
            aimFx = next;
            if (aimFx != null)
                aimFx.SetScanHighlight(true);
        }
    }
}
