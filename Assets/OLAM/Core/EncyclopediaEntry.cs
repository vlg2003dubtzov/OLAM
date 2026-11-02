using UnityEngine;
using UnityEngine.Serialization;

namespace Olam.Core
{
    public enum ConservationStatus
    {
        Common = 0,
        RedBook = 1,
        Endemic = 2
    }

    public enum SpeciesCategory
    {
        TreesShrubs = 0,
        HerbsFlowers = 1,
        Fauna = 2
    }

    public enum BiomeId
    {
        Desert = 0,
        Adyr = 1,
        Mountains = 2,
        Highlands = 3,
        Tugai = 4,
        Kitchen = 10,
        History = 11
    }

    /// <summary>
    /// Карточка энциклопедии / голограммы эко-сканера (≤40 слов в description).
    /// </summary>
    [CreateAssetMenu(menuName = "OLAM/Encyclopedia Entry", fileName = "Entry_")]
    public class EncyclopediaEntry : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] LText title;
        [SerializeField] string scientificName;
        [SerializeField] LText description;
        [SerializeField] Sprite image;

        [Header("Диктор (Edge TTS / ручная запись)")]
        [FormerlySerializedAs("narration")]
        [SerializeField] AudioClip narrationRu;
        [SerializeField] AudioClip narrationUz;
        [SerializeField] AudioClip narrationEn;

        [Header("VR / Эко-сканер")]
        [SerializeField] BiomeId biome;
        [SerializeField] SpeciesCategory category = SpeciesCategory.HerbsFlowers;
        [SerializeField] ConservationStatus status = ConservationStatus.Common;
        [SerializeField] LText powerFact;
        [SerializeField] LText interactHint;
        [SerializeField] string interactActionId;

        public string Id => id;
        public LText Title => title;
        public string ScientificName => scientificName;
        public LText Description => description;
        public Sprite Image => image;
        /// <summary>Клип текущего языка (fallback → ru).</summary>
        public AudioClip Narration => GetNarration();
        public AudioClip NarrationRu => narrationRu;
        public AudioClip NarrationUz => narrationUz;
        public AudioClip NarrationEn => narrationEn;
        public BiomeId Biome => biome;
        public SpeciesCategory Category => category;
        public ConservationStatus Status => status;
        public LText PowerFact => powerFact;
        public LText InteractHint => interactHint;
        public string InteractActionId => interactActionId;

        public AudioClip GetNarration(Language? language = null)
        {
            var lang = language
                       ?? (Localization.Instance != null ? Localization.Instance.Current : Language.Ru);
            return lang switch
            {
                Language.Uz => narrationUz != null ? narrationUz : narrationRu,
                Language.En => narrationEn != null ? narrationEn : narrationRu,
                _ => narrationRu
            };
        }

        /// <summary>Текст для синтеза: название + описание + суперсила (≤ ~30 сек).</summary>
        public string BuildNarrationScript(Language lang)
        {
            string t = title.Get(lang);
            string d = description.Get(lang);
            string p = powerFact.Get(lang);
            if (string.IsNullOrWhiteSpace(t) && string.IsNullOrWhiteSpace(d))
                return "";
            var parts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(t)) parts.Add(t.Trim());
            if (!string.IsNullOrWhiteSpace(scientificName) && lang != Language.Uz)
                parts.Add(scientificName.Trim());
            if (!string.IsNullOrWhiteSpace(d)) parts.Add(d.Trim());
            if (!string.IsNullOrWhiteSpace(p))
            {
                string prefix = lang switch
                {
                    Language.Uz => "Kuch:",
                    Language.En => "Power:",
                    _ => "Суперсила:"
                };
                parts.Add($"{prefix} {p.Trim()}");
            }
            return string.Join(". ", parts).Replace("..", ".");
        }

        public string StatusLabelRu => status switch
        {
            ConservationStatus.RedBook => "🔴 Красная книга",
            ConservationStatus.Endemic => "🌍 Эндемик",
            _ => "🟢 Обычный вид"
        };

        public string StatusLabel()
        {
            var lang = Localization.Instance != null ? Localization.Instance.Current : Language.Ru;
            return lang switch
            {
                Language.Uz => status switch
                {
                    ConservationStatus.RedBook => "🔴 Qizil kitob",
                    ConservationStatus.Endemic => "🌍 Endemik",
                    _ => "🟢 Oddiy tur"
                },
                Language.En => status switch
                {
                    ConservationStatus.RedBook => "🔴 Red List",
                    ConservationStatus.Endemic => "🌍 Endemic",
                    _ => "🟢 Common"
                },
                _ => StatusLabelRu
            };
        }
    }
}
