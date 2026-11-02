#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Olam.UI.Editor
{
    /// <summary>
    /// Собирает чёткий TMP SDF из Segoe UI Bold с кириллицей и узбекской латиницей.
    /// Меню: OLAM → UI → Rebuild Cyrillic UI Font
    /// </summary>
    public static class OlamUiFontBuilder
    {
        const string OutDir = "Assets/OLAM/UI/Resources/Fonts";
        const string OutAsset = OutDir + "/OLAM_UI_SDF.asset";

        [MenuItem("OLAM/UI/Rebuild Cyrillic UI Font")]
        public static void Rebuild()
        {
            var segoe = "C:/Windows/Fonts/segoeuib.ttf";
            if (!File.Exists(segoe))
            {
                EditorUtility.DisplayDialog("OLAM UI Font", "Не найден C:/Windows/Fonts/segoeuib.ttf", "OK");
                return;
            }

            if (!Directory.Exists(OutDir))
                Directory.CreateDirectory(OutDir);

            // копируем TTF в проект (чтобы TMP видел source)
            var projectTtf = OutDir + "/SegoeUI-Bold-OLAM.ttf";
            File.Copy(segoe, projectTtf, true);
            AssetDatabase.ImportAsset(projectTtf, ImportAssetOptions.ForceUpdate);
            var font = AssetDatabase.LoadAssetAtPath<Font>(projectTtf);
            if (font == null)
            {
                EditorUtility.DisplayDialog("OLAM UI Font", "Не удалось импортировать TTF", "OK");
                return;
            }

            // Unicode: Basic Latin + Latin-1 + Cyrillic + combining + ʻʼ
            uint[] ranges =
            {
                0x0020, 0x007E,
                0x00A0, 0x00FF,
                0x0400, 0x045F,
                0x0490, 0x04FF,
                0x02BB, 0x02BC,
            };

            var sdf = TMP_FontAsset.CreateFontAsset(
                font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            if (sdf == null)
            {
                EditorUtility.DisplayDialog("OLAM UI Font", "CreateFontAsset вернул null", "OK");
                return;
            }

            sdf.name = "OLAM_UI_SDF";
            sdf.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            // прогрев частотных символов
            const string sample =
                "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя" +
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
                "O‘LAM Макonni tanlang Выберите пространство 0123456789 · —";
            sdf.TryAddCharacters(sample);

            if (File.Exists(OutAsset))
                AssetDatabase.DeleteAsset(OutAsset);
            AssetDatabase.CreateAsset(sdf, OutAsset);
            // atlas textures as sub-assets are already linked
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OLAM] UI font rebuilt → " + OutAsset + " (chars try-add: " + sample.Length + ", ranges noted)");
            EditorUtility.DisplayDialog("OLAM UI Font",
                "Шрифт обновлён:\n" + OutAsset + "\n\nПерезайдите в Play — меню подхватит OLAM_UI_SDF.", "OK");
        }
    }
}
#endif
