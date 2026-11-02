#if UNITY_EDITOR
using UnityEditor;

namespace Olam.EditorTools
{
    /// <summary>
    /// Устарело: открытый ховли с кубами/«перголой».
    /// Меню ведёт в закрытый музейный зал (без reed_pergola / гриба Rodin).
    /// </summary>
    public static class OlamTandoorCourtyardDress
    {
        [MenuItem("OLAM/Environment/Dress Tandoor Courtyard")]
        public static void Dress() => OlamTandoorMuseumRoom.Dress();
    }
}
#endif
