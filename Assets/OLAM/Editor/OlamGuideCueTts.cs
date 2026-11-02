#if UNITY_EDITOR
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Olam.EditorTools
{
    /// <summary>
    /// Cue Дмитрия на действия / вход в пространство → Resources/Guide.
    /// Меню: OLAM → Audio → Generate Guide Cues (Dmitry).
    /// </summary>
    public static class OlamGuideCueTts
    {
        const string OutFolder = "Assets/OLAM/Resources/Guide";
        const string ScriptRel = "Tools/olam_edge_tts.py";

        static readonly (string id, string ru)[] Cues =
        {
            ("welcome_hub",
                "Добро пожаловать в Олам — образовательные ландшафты Азии. Выберите пространство на карте двора."),
            ("welcome_naturedome",
                "Олам природы. Отсюда открываются четыре биома Узбекистана и ночная тропа Чаткала. Подойдите к арке и войдите."),
            ("welcome_desert",
                "Пустыня Кызылкум. Жизнь здесь держится на саксауле, джузгуне и зверях, что умеют беречь влагу. Наведите сканер на растение или ящерицу."),
            ("welcome_adyr",
                "Весенние адыры — предгорья. Именно здесь всходят тюльпаны Грега и эремурус. Сравните цветки в гербарии."),
            ("welcome_mountains",
                "Горный пояс арчи. Дикая яблоня Сиверса — предок садовых яблонь мира. Найдите арчу и эфедру."),
            ("welcome_tugai",
                "Тугаи — пойма Амударьи. Туранга, бухарский олень, тень и вода. Кто прячется в зарослях?"),
            ("welcome_chatkal",
                "Ночная тропа Чаткала. Включите фонарик и ищите следы снежного барса по порядку."),
            ("welcome_toprak",
                "Топрак-кала — столица Древнего Хорезма. Это музейный двор: прочтите табличку, переключите эпоху и соберите макет крепости."),
            ("welcome_tandoor",
                "Ховли у тандыра. Слепите лепёшку, смочите водой и прилепите к горячей стенке."),
            ("track_found",
                "След найден. Сверьте отпечаток с карточкой вида — так натуралисты читают тропу."),
            ("piece_placed",
                "Деталь на месте. Археологи так же собирают образ крепости из находок и чертежей."),
            ("era_switched",
                "Эпоха сменилась. Сравните руины и реконструкцию — так выглядит Топрак-кала в разные века."),
            ("quest_goal",
                "Отлично, цель отмечена. Смотрите следующую задачу на панели миссии."),
            ("scan_hint",
                "Наведите взгляд или луч на организм — появится голографическая карточка с фактом."),
        };

        [MenuItem("OLAM/Audio/Generate Guide Cues (Dmitry)")]
        public static void GenerateRu()
        {
            Directory.CreateDirectory(OutFolder);
            var batchPath = Path.Combine("Assets/OLAM/Audio", "_guide_batch.json");
            Directory.CreateDirectory(Path.GetDirectoryName(batchPath)!);
            var items = new List<object>();
            foreach (var (id, ru) in Cues)
            {
                var outPath = $"{OutFolder}/{id}_ru.mp3".Replace('\\', '/');
                items.Add(new Dictionary<string, string>
                {
                    ["text"] = ru,
                    ["lang"] = "ru",
                    ["out"] = outPath
                });
            }
            var json = ToJsonArray(items);
            File.WriteAllText(batchPath, json, Encoding.UTF8);

            var projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            var py = Path.Combine(projectRoot, ScriptRel);
            if (!File.Exists(py))
            {
                Debug.LogError("OLAM Guide TTS: нет Tools/olam_edge_tts.py");
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{py}\" --batch \"{Path.Combine(projectRoot, batchPath)}\" --force",
                WorkingDirectory = projectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p == null)
            {
                Debug.LogError("OLAM Guide TTS: не удалось запустить python");
                return;
            }
            var stdout = p.StandardOutput.ReadToEnd();
            var stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(180000);
            Debug.Log($"OLAM Guide TTS exit={p.ExitCode}\n{stdout}\n{stderr}");
            AssetDatabase.Refresh();
            Debug.Log($"OLAM Guide: cues → {OutFolder} ({Cues.Length} ru)");
        }

        static string ToJsonArray(List<object> items)
        {
            var sb = new StringBuilder();
            sb.Append("{\"items\":[");
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var d = (Dictionary<string, string>)items[i];
                sb.Append('{');
                sb.Append("\"text\":").Append(JsonEscape(d["text"])).Append(',');
                sb.Append("\"lang\":").Append(JsonEscape(d["lang"])).Append(',');
                sb.Append("\"out\":").Append(JsonEscape(d["out"]));
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        static string JsonEscape(string s)
        {
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
        }
    }
}
#endif
