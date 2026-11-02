using System;
using UnityEngine;

namespace Olam.Core
{
    /// <summary>
    /// Синглтон локализации. Подписчики обновляют UI через событие Changed.
    /// Живёт на отдельном DontDestroyOnLoad-объекте (не на OLAM_Systems).
    /// </summary>
    public class Localization : MonoBehaviour
    {
        public static Localization Instance { get; private set; }

        [SerializeField] Language current = Language.Ru;

        public Language Current => current;

        public event Action Changed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            // не утаскиваем OLAM_Systems через DontDestroyOnLoad
            if (IsSharedHub())
            {
                var host = new GameObject("OLAM_Localization");
                var neu = host.AddComponent<Localization>();
                neu.current = current;
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        bool IsSharedHub()
        {
            if (gameObject.name == "OLAM_Localization") return false;
            return GetComponent<OlamGuideVoice>() != null
                   || GetComponent<OlamAmbientMusic>() != null
                   || GetComponent("EcoScanner") != null
                   || GetComponent("GazeScanner") != null
                   || GetComponent("QuestManager") != null;
        }

        public void SetLanguage(Language language)
        {
            if (current == language) return;
            current = language;
            Changed?.Invoke();
        }

        public void Cycle()
        {
            var next = (Language)(((int)current + 1) % 3);
            SetLanguage(next);
        }
    }
}
