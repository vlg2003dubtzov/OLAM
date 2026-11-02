using UnityEngine;
using UnityEngine.Events;
using Olam.Core;

namespace Olam.Nature
{
    /// <summary>
    /// Объект для Эко-Сканера: скан → голограмма + гербарий (не «сорвать»).
    /// </summary>
    [RequireComponent(typeof(OlamInteractable))]
    public class ScannableOrganism : MonoBehaviour
    {
        [SerializeField] EncyclopediaEntry entry;
        [SerializeField] bool registerHerbarium = true;
        [SerializeField] UnityEvent onInteractAction;
        [SerializeField] GameObject highlightBeacon;
        [SerializeField] AudioClip scanSound;

        OlamInteractable interactable;
        bool scanned;
        AudioSource audioSource;
        bool scanHighlighted;
        readonly System.Collections.Generic.List<(Renderer r, Color baseCol)> highlightCache = new();

        public EncyclopediaEntry Entry => entry;
        public SpeciesCategory Category => entry != null ? entry.Category : SpeciesCategory.HerbsFlowers;
        public bool Scanned => scanned;

        void Awake()
        {
            interactable = GetComponent<OlamInteractable>();
            interactable.Selected += OnSelected;
            audioSource = GetComponent<AudioSource>();
            if (highlightBeacon != null) highlightBeacon.SetActive(false);
        }

        void OnDestroy()
        {
            if (interactable != null)
                interactable.Selected -= OnSelected;
        }

        public void OnSelected()
        {
            EcoScanner.Instance?.Scan(this);
        }

        public void ApplyScan()
        {
            if (entry == null) return;

            if (!scanned)
            {
                scanned = true;
                if (registerHerbarium)
                    Herbarium.Instance?.Register(entry);
                QuestManager.Instance?.Report("eco_scan", 1);
                FieldNotebook.Instance?.MarkFound(entry);
            }

            if (scanSound != null)
            {
                if (audioSource != null) audioSource.PlayOneShot(scanSound);
                else AudioSource.PlayClipAtPoint(scanSound, transform.position);
            }

            // только HUD-карточка сканера (InfoPanel — для табличек/следов, без дубля)
            if (HologramCard.Instance == null)
            {
                var card = FindFirstObjectByType<HologramCard>(FindObjectsInactive.Include);
                if (card != null) card.gameObject.SetActive(true);
                else new GameObject("HologramCard").AddComponent<HologramCard>();
            }
            HologramCard.Instance?.Show(entry, this);
        }

        public void TriggerInteractAction()
        {
            onInteractAction?.Invoke();
        }

        public void SetCategoryHighlight(bool on)
        {
            if (highlightBeacon != null)
                highlightBeacon.SetActive(on);
            else if (on)
            {
                var r = GetComponentInChildren<Renderer>();
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                {
                    var c = r.material.GetColor("_BaseColor");
                    r.material.SetColor("_BaseColor", Color.Lerp(c, Color.yellow, 0.35f));
                }
            }
        }

        /// <summary>Подсветка визора (Focus): бирюзовый tint без смены sharedMaterial.</summary>
        public void SetScanHighlight(bool on)
        {
            if (highlightBeacon != null)
                highlightBeacon.SetActive(on);

            if (on)
            {
                if (scanHighlighted) return;
                scanHighlighted = true;
                highlightCache.Clear();
                var mpb = new MaterialPropertyBlock();
                var tint = new Color(0.35f, 0.95f, 1f, 1f);
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r is ParticleSystemRenderer) continue;
                    if (r.gameObject.name.Contains("Beacon")) continue;
                    Color baseCol = Color.white;
                    var mat = r.sharedMaterial;
                    if (mat != null && mat.HasProperty("_BaseColor"))
                        baseCol = mat.GetColor("_BaseColor");
                    else if (mat != null && mat.HasProperty("_Color"))
                        baseCol = mat.GetColor("_Color");
                    highlightCache.Add((r, baseCol));
                    var mixed = Color.Lerp(baseCol, tint, 0.45f);
                    mpb.Clear();
                    if (mat != null && mat.HasProperty("_BaseColor"))
                        mpb.SetColor("_BaseColor", mixed);
                    else
                        mpb.SetColor("_Color", mixed);
                    r.SetPropertyBlock(mpb);
                }
            }
            else
            {
                if (!scanHighlighted && highlightCache.Count == 0) return;
                scanHighlighted = false;
                var mpb = new MaterialPropertyBlock();
                foreach (var (r, baseCol) in highlightCache)
                {
                    if (r == null) continue;
                    mpb.Clear();
                    var mat = r.sharedMaterial;
                    if (mat != null && mat.HasProperty("_BaseColor"))
                        mpb.SetColor("_BaseColor", baseCol);
                    else
                        mpb.SetColor("_Color", baseCol);
                    r.SetPropertyBlock(mpb);
                }
                highlightCache.Clear();
            }
        }
    }
}
