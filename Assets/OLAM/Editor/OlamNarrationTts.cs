#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Olam.Core;
using Olam.Nature;
using Debug = UnityEngine.Debug;

namespace Olam.EditorTools
{
    /// <summary>
    /// Синтез диктора через Edge TTS (Tools/olam_edge_tts.py) → AudioClip в Entry.
    /// Меню: OLAM → Audio → Generate Narrations (Edge TTS).
    /// </summary>
    public static class OlamNarrationTts
    {
        const string AudioFolder = "Assets/OLAM/Audio/Narration";
        const string ScriptRel = "Tools/olam_edge_tts.py";

        [MenuItem("OLAM/Audio/Generate Narrations (Edge TTS)")]
        public static void GenerateAll()
        {
            Generate(skipUz: false, onlyMissing: false, force: false, onlyLang: null);
        }

        [MenuItem("OLAM/Audio/Generate Narrations — only missing")]
        public static void GenerateMissing()
        {
            Generate(skipUz: false, onlyMissing: true, force: false, onlyLang: null);
        }

        [MenuItem("OLAM/Audio/Generate Narrations — RU+EN (skip UZ)")]
        public static void GenerateRuEn()
        {
            Generate(skipUz: true, onlyMissing: false, force: false, onlyLang: null);
        }

        /// <summary>Перезаписать русский голос: тот же Dmitry, что в промо-ролике.</summary>
        [MenuItem("OLAM/Audio/Regenerate RU Narrations (Dmitry = promo)")]
        public static void RegenerateRuDmitry()
        {
            Generate(skipUz: true, onlyMissing: false, force: true, onlyLang: "ru");
        }

        [MenuItem("OLAM/Audio/Link Narration Clips From Folder")]
        public static void LinkFromFolder()
        {
            AssetDatabase.Refresh();
            int linked = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:EncyclopediaEntry"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var entry = AssetDatabase.LoadAssetAtPath<EncyclopediaEntry>(path);
                if (entry == null || string.IsNullOrEmpty(entry.Id)) continue;
                linked += LinkOne(entry, "ru", "narrationRu");
                linked += LinkOne(entry, "uz", "narrationUz");
                linked += LinkOne(entry, "en", "narrationEn");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"OLAM TTS: привязано клипов: {linked}");
        }

        static int LinkOne(EncyclopediaEntry entry, string lang, string prop)
        {
            var clipPath = $"{AudioFolder}/{entry.Id}_{lang}.mp3";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip == null) return 0;
            var so = new SerializedObject(entry);
            var p = so.FindProperty(prop);
            if (p.objectReferenceValue == clip) return 0;
            p.objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(entry);
            return 1;
        }

        [MenuItem("OLAM/Nature/Wire Gaze Scanner In Open Scene")]
        public static void WireGazeOpenScene()
        {
            var systems = GameObject.Find("OLAM_Systems");
            if (systems == null) systems = new GameObject("OLAM_Systems");
            if (systems.GetComponent<EcoScanner>() == null)
                systems.AddComponent<EcoScanner>();
            if (systems.GetComponent<GazeScanner>() == null)
                systems.AddComponent<GazeScanner>();
            if (systems.GetComponent<Localization>() == null)
                systems.AddComponent<Localization>();
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("OLAM: GazeScanner wired in open scene.");
        }

        [MenuItem("OLAM/Nature/Wire Gaze Scanner In Nature Scenes")]
        public static void WireGazeAllNature()
        {
            string[] scenes =
            {
                "Assets/OLAM/Scenes/Biome_Desert.unity",
                "Assets/OLAM/Scenes/Biome_Adyr.unity",
                "Assets/OLAM/Scenes/Biome_Mountains.unity",
                "Assets/OLAM/Scenes/Biome_Tugai.unity",
                "Assets/OLAM/Scenes/ChatkalNightTrail.unity",
                "Assets/OLAM/Scenes/NatureDome.unity",
                "Assets/OLAM/Scenes/ToprakKala.unity",
            };
            var open = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
            int n = 0;
            foreach (var path in scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
                var systems = GameObject.Find("OLAM_Systems");
                if (systems == null) systems = new GameObject("OLAM_Systems");
                if (systems.GetComponent<EcoScanner>() == null) systems.AddComponent<EcoScanner>();
                if (systems.GetComponent<GazeScanner>() == null) systems.AddComponent<GazeScanner>();
                if (systems.GetComponent<Localization>() == null) systems.AddComponent<Localization>();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                n++;
            }
            if (!string.IsNullOrEmpty(open) && File.Exists(open))
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(open, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Debug.Log($"OLAM: GazeScanner wired in {n} scenes.");
        }

        static void Generate(bool skipUz, bool onlyMissing, bool force, string onlyLang)
        {
            EnsurePythonDeps();
            Directory.CreateDirectory(ToAbs(AudioFolder));

            var guids = AssetDatabase.FindAssets("t:EncyclopediaEntry");
            var batch = new List<object>();
            var map = new List<(EncyclopediaEntry entry, string lang, string assetPath, string prop)>();

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var entry = AssetDatabase.LoadAssetAtPath<EncyclopediaEntry>(path);
                if (entry == null || string.IsNullOrEmpty(entry.Id)) continue;

                if (onlyLang == null || onlyLang == "ru")
                    TryQueue(entry, Language.Ru, "ru", "narrationRu", onlyMissing, batch, map);
                if (onlyLang == null || onlyLang == "en")
                    TryQueue(entry, Language.En, "en", "narrationEn", onlyMissing, batch, map);
                if (!skipUz && (onlyLang == null || onlyLang == "uz"))
                    TryQueue(entry, Language.Uz, "uz", "narrationUz", onlyMissing, batch, map);
            }

            if (batch.Count == 0)
            {
                Debug.Log("OLAM TTS: нечего генерировать (всё на месте или пустые тексты).");
                return;
            }

            var batchPath = ToAbs($"{AudioFolder}/_batch.json");
            var json = BuildBatchJson(batch);
            File.WriteAllText(batchPath, json, new UTF8Encoding(false));

            var py = FindPython();
            var script = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ScriptRel));
            if (!File.Exists(script))
            {
                Debug.LogError($"OLAM TTS: нет скрипта {script}");
                return;
            }

            var args = $"\"{script}\" --batch \"{batchPath}\"";
            if (skipUz) args += " --skip-uz";
            if (force) args += " --force";
            if (!string.IsNullOrEmpty(onlyLang)) args += $" --only-lang {onlyLang}";

            EditorUtility.DisplayProgressBar("OLAM Edge TTS", $"Синтез {batch.Count} клипов…", 0.2f);
            try
            {
                var (code, stdout, stderr) = Run(py, args, Path.GetFullPath(Path.Combine(Application.dataPath, "..")));
                Debug.Log($"OLAM TTS exit={code}\n{stdout}\n{stderr}");
                if (code != 0)
                {
                    Debug.LogError($"OLAM TTS: ошибка синтеза (code {code}).\n{stderr}");
                    return;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();

            int linked = 0;
            foreach (var (entry, lang, assetPath, prop) in map)
            {
                // пишем .mp3 (edge-tts), путь в batch уже с .mp3
                var clipPath = assetPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)
                    ? assetPath.Substring(0, assetPath.Length - 4) + ".mp3"
                    : assetPath;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                if (clip == null) continue;
                var so = new SerializedObject(entry);
                so.FindProperty(prop).objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(entry);
                linked++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"OLAM TTS: готово — синтез {batch.Count}, привязано к Entry: {linked}. Папка: {AudioFolder}");
        }

        static void TryQueue(
            EncyclopediaEntry entry, Language lang, string langCode, string prop,
            bool onlyMissing,
            List<object> batch,
            List<(EncyclopediaEntry, string, string, string)> map)
        {
            if (onlyMissing)
            {
                var so = new SerializedObject(entry);
                if (so.FindProperty(prop).objectReferenceValue != null) return;
            }
            var text = entry.BuildNarrationScript(lang);
            if (string.IsNullOrWhiteSpace(text)) return;

            var rel = $"{AudioFolder}/{entry.Id}_{langCode}.mp3";
            batch.Add(new Dictionary<string, string>
            {
                ["id"] = entry.Id,
                ["lang"] = langCode,
                ["text"] = text,
                ["out"] = ToAbs(rel).Replace('\\', '/')
            });
            map.Add((entry, langCode, rel, prop));
        }

        static string BuildBatchJson(List<object> items)
        {
            var sb = new StringBuilder();
            sb.Append("{\"items\":[");
            for (int i = 0; i < items.Count; i++)
            {
                var d = (Dictionary<string, string>)items[i];
                if (i > 0) sb.Append(',');
                sb.Append('{');
                sb.Append("\"id\":").Append(JsonString(d["id"])).Append(',');
                sb.Append("\"lang\":").Append(JsonString(d["lang"])).Append(',');
                sb.Append("\"text\":").Append(JsonString(d["text"])).Append(',');
                sb.Append("\"out\":").Append(JsonString(d["out"]));
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        static string JsonString(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder("\"");
            foreach (var c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.AppendFormat("\\u{0:x4}", (int)c);
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        static void EnsurePythonDeps()
        {
            var py = FindPython();
            var (code, _, err) = Run(py, "-c \"import edge_tts\"", Directory.GetCurrentDirectory());
            if (code == 0) return;
            Debug.LogWarning($"OLAM TTS: edge_tts не найден, ставлю… {err}");
            Run(py, "-m pip install edge-tts", Directory.GetCurrentDirectory());
        }

        static string FindPython()
        {
            foreach (var name in new[] { "python", "py", "python3" })
            {
                try
                {
                    var (code, stdout, _) = Run(name, "--version", Directory.GetCurrentDirectory());
                    if (code == 0 || stdout.IndexOf("Python", StringComparison.OrdinalIgnoreCase) >= 0)
                        return name;
                }
                catch { /* next */ }
            }
            return "python";
        }

        static (int code, string stdout, string stderr) Run(string file, string args, string workDir)
        {
            var psi = new ProcessStartInfo
            {
                FileName = file,
                Arguments = args,
                WorkingDirectory = workDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            using var p = Process.Start(psi);
            var stdout = p.StandardOutput.ReadToEnd();
            var stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(600000);
            return (p.ExitCode, stdout, stderr);
        }

        static string ToAbs(string assetsPath)
        {
            if (assetsPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetsPath));
            return Path.GetFullPath(assetsPath);
        }
    }
}
#endif
