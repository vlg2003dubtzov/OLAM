using UnityEngine;
using Olam.Core;
using Olam.UI;

namespace Olam.History
{
    /// <summary>
    /// Переключение руины ↔ реконструкция (+ квест «факт / реконструкция»).
    /// </summary>
    public class EraSwitcher : MonoBehaviour
    {
        [SerializeField] GameObject ruinsRoot;
        [SerializeField] GameObject reconstructionRoot;
        [SerializeField] bool showReconstruction;
        [SerializeField] OlamInteractable interactable;
        [SerializeField] string questId = "fact_recon";
        [SerializeField] bool reportOnce = true;

        bool reported;

        void Awake()
        {
            if (interactable == null)
                interactable = GetComponent<OlamInteractable>();
            if (interactable != null)
                interactable.Selected += OnSelected;
            Apply();
        }

        void OnDestroy()
        {
            if (interactable != null)
                interactable.Selected -= OnSelected;
        }

        public void OnSelected()
        {
            showReconstruction = !showReconstruction;
            Apply();

            if (string.IsNullOrEmpty(questId)) return;
            if (reportOnce && reported) return;
            if (!showReconstruction) return; // засчитываем первый показ реконструкции
            reported = true;
            OlamMissionPanel.ShowCard(HistoryText.EraCardTitle, HistoryText.EraCardBody);
            QuestManager.Instance?.Report(questId);
            OlamGuideVoice.Instance?.SpeakCue("era_switched");
        }

        void Apply()
        {
            if (ruinsRoot != null) ruinsRoot.SetActive(!showReconstruction);
            if (reconstructionRoot != null) reconstructionRoot.SetActive(showReconstruction);
        }
    }
}

