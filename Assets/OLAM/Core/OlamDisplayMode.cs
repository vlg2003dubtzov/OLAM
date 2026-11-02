using UnityEngine;
using UnityEngine.InputSystem;

namespace Olam.Core
{
    /// <summary>
    /// Полноэкранный режим: F11 или Alt+Enter. Живёт между сценами.
    /// </summary>
    public class OlamDisplayMode : MonoBehaviour
    {
        static OlamDisplayMode instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("OLAM_DisplayMode");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<OlamDisplayMode>();
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;

            bool f11 = keys.f11Key.wasPressedThisFrame;
            bool altEnter = keys.enterKey.wasPressedThisFrame
                            && (keys.leftAltKey.isPressed || keys.rightAltKey.isPressed);
            if (!f11 && !altEnter) return;

            Screen.fullScreen = !Screen.fullScreen;
        }
    }
}
