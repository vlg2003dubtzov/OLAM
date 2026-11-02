using UnityEngine;
using UnityEngine.InputSystem;

namespace Olam.UI
{
    /// <summary>
    /// Запасной вход: 1 — Природа, 2 — Тандыр, 3 — Топрак-кала. Esc — закрыть титул.
    /// Нужен, пока ЛКМ по аркам иногда перехватывается декорациями.
    /// </summary>
    [RequireComponent(typeof(OlamHubMenu))]
    public class OlamHubHotkeys : MonoBehaviour
    {
        OlamHubMenu menu;

        void Awake() => menu = GetComponent<OlamHubMenu>();

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || menu == null) return;

            if (keys.escapeKey.wasPressedThisFrame)
                menu.CloseTitle();
            else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)
                menu.TryEnterSpace(0);
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame)
                menu.TryEnterSpace(1);
            else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame)
                menu.TryEnterSpace(2);
        }
    }
}
