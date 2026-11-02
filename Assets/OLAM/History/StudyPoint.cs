using UnityEngine;
using Olam.Core;
using Olam.UI;

namespace Olam.History
{
    /// <summary>
    /// Точка изучения: клик → энциклопедия + карточка миссии + квест.
    /// </summary>
    [RequireComponent(typeof(OlamInteractable))]
    public class StudyPoint : MonoBehaviour
    {
        [SerializeField] EncyclopediaEntry entry;
        [SerializeField] string questId = "learn_site";
        [SerializeField] LText cardTitle;
        [SerializeField] LText cardBody;
        [SerializeField] bool once = true;

        OlamInteractable interactable;
        bool done;

        void Awake()
        {
            interactable = GetComponent<OlamInteractable>();
            interactable.Selected += OnSelected;
        }

        void OnDestroy()
        {
            if (interactable != null)
                interactable.Selected -= OnSelected;
        }

        public void OnSelected()
        {
            if (once && done) return;
            done = true;

            if (entry != null)
                InfoPanel.Instance?.Show(entry);

            if (!string.IsNullOrEmpty(cardTitle.ru) || !string.IsNullOrEmpty(cardBody.ru))
                OlamMissionPanel.ShowCard(cardTitle, cardBody);

            if (!string.IsNullOrEmpty(questId))
                QuestManager.Instance?.Report(questId);
        }
    }
}
