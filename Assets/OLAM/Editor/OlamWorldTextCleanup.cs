#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Olam.Core;
using Olam.UI;

namespace Olam.EditorTools
{
    /// <summary>
    /// Убирает нечитаемый белый TMP в воздухе (LearningTip, Tip, DomeTitle, Hint на растениях)
    /// и переносит подсказки в OlamMissionPanel / экранный FieldNotebook.
    /// Портальные вывески на арках и таблички на пропах (TandoorGauge) не трогает.
    /// </summary>
    public static class OlamWorldTextCleanup
    {
        static readonly string[] SpaceScenes =
        {
            "Assets/OLAM/Scenes/ChatkalNightTrail.unity",
            "Assets/OLAM/Scenes/ToprakKala.unity",
            "Assets/OLAM/Scenes/Tandoor.unity",
            "Assets/OLAM/Scenes/NatureDome.unity",
            "Assets/OLAM/Scenes/Biome_Desert.unity",
            "Assets/OLAM/Scenes/Biome_Adyr.unity",
            "Assets/OLAM/Scenes/Biome_Mountains.unity",
            "Assets/OLAM/Scenes/Biome_Tugai.unity",
        };

        static readonly string[] KillNames =
        {
            "LearningTip", "DomeTitle", "Tip", "CategoryPad", "HubTitle"
        };

        [MenuItem("OLAM/UI/Clean Floating World Text")]
        public static void CleanAll()
        {
            int disabled = 0, panels = 0;
            foreach (var path in SpaceScenes)
            {
                if (!System.IO.File.Exists(System.IO.Path.Combine(
                        System.IO.Directory.GetCurrentDirectory(), path.Replace('/', System.IO.Path.DirectorySeparatorChar))))
                {
                    if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) continue;
                }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                disabled += DisableFloatingJunk();
                panels += EnsureMissionPanel(scene.name);
                SoftPortalLabels();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"OLAM UI: floating world text cleaned — disabled≈{disabled}, mission panels wired={panels}");
        }

        static int DisableFloatingJunk()
        {
            int n = 0;
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (tr == null) continue;
                string name = tr.name;
                bool kill = false;
                foreach (var k in KillNames)
                    if (name == k) { kill = true; break; }
                // «?» над растениями / сканируемыми — Hint-дочерние мировые холсты
                if (!kill && name == "Hint")
                {
                    var canvas = tr.GetComponent<Canvas>();
                    if (canvas != null && canvas.renderMode == RenderMode.WorldSpace)
                        kill = true;
                }
                if (!kill) continue;
                if (tr.gameObject.activeSelf)
                {
                    tr.gameObject.SetActive(false);
                    n++;
                }
            }

            // сырой мировой TMP без родителя-портала/Info/Hologram/Gauge — спрятать
            foreach (var tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                var canvas = tmp.GetComponentInParent<Canvas>();
                if (canvas == null || canvas.renderMode != RenderMode.WorldSpace) continue;
                if (!canvas.gameObject.activeInHierarchy) continue;
                string path = HierarchyPath(canvas.transform);
                // InfoPanel / HologramCard / FieldNotebook — теперь HUD; мировой холст гасим
                if (path.Contains("InfoPanel") || path.Contains("HologramCard") || path.Contains("FieldNotebook"))
                {
                    canvas.enabled = false;
                    if (canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false);
                    n++;
                    continue;
                }
                if (path.Contains("Portal_") || path.Contains("TandoorGauge") || path.Contains("OLAM_Mission")
                    || path.Contains("OLAM_Dressing") || path.Contains("Encyclopedia_Plaque") || path.Contains("Study")
                    || path.Contains("Filter_"))
                    continue;
                // оставшийся белый «воздушный» холст
                if (canvas.transform.parent == null
                    || canvas.gameObject.name is "LearningTip" or "Tip" or "DomeTitle" or "FieldNotebook"
                    || canvas.gameObject.name.StartsWith("Plant_") == false && canvas.transform.childCount <= 3
                       && LooksLikeHintCanvas(canvas))
                {
                    // FieldNotebook: логика остаётся, мировой холст гасим (HUD соберёт runtime)
                    if (canvas.gameObject.name == "FieldNotebook" || canvas.GetComponent<FieldNotebook>() != null)
                    {
                        canvas.enabled = false;
                        n++;
                        continue;
                    }
                }
            }

            // FieldNotebook: корень с компонентом оставляем активным (HUD соберёт runtime),
            // гасим только WorldSpace-холст — если он на корне, не SetActive(false).
            var nb = Object.FindFirstObjectByType<FieldNotebook>(FindObjectsInactive.Include);
            if (nb != null)
            {
                if (!nb.gameObject.activeSelf)
                    nb.gameObject.SetActive(true);
                foreach (var c in nb.GetComponentsInChildren<Canvas>(true))
                {
                    if (c.renderMode != RenderMode.WorldSpace) continue;
                    c.enabled = false;
                    if (c.gameObject != nb.gameObject && c.gameObject.activeSelf)
                        c.gameObject.SetActive(false);
                    n++;
                }
            }

            return n;
        }

        static bool LooksLikeHintCanvas(Canvas canvas)
        {
            var tmp = canvas.GetComponentInChildren<TMP_Text>(true);
            if (tmp == null) return false;
            string t = tmp.text ?? "";
            return t.Contains("OLAM") || t.Contains("ЛКМ") || t.Contains("фонарик") || t.Contains("Эко-сканер")
                   || t.Contains("Купол") || t.Contains("Топрак") || t.Contains("Чаткал") || t == "?";
        }

        static int EnsureMissionPanel(string sceneName)
        {
            // Тандыр и Топрак уже имеют панель из своих апгрейдов
            if (sceneName == "Tandoor") return 0;
            if (sceneName == "NatureDome") return 0; // меню выбора биомов, не миссия

            var existing = Object.FindFirstObjectByType<OlamMissionPanel>(FindObjectsInactive.Include);
            if (existing != null)
            {
                // Топрак: только убедиться, что LearningTip выключен
                return 0;
            }

            if (sceneName == "ChatkalNightTrail")
            {
                WireChatkalMission();
                return 1;
            }

            if (sceneName.StartsWith("Biome_"))
            {
                WireBiomeMission(sceneName);
                return 1;
            }

            if (sceneName == "ToprakKala")
            {
                // без панели — не дублируем полный History upgrade; минимальная плашка
                WireToprakFallback();
                return 1;
            }

            return 0;
        }

        static void WireChatkalMission()
        {
            var go = GameObject.Find("OLAM_Mission") ?? new GameObject("OLAM_Mission");
            var panel = go.GetComponent<OlamMissionPanel>() ?? go.AddComponent<OlamMissionPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("spaceScene").stringValue = "ChatkalNightTrail";
            SetL(so.FindProperty("title"), new LText("Чаткал · ночная тропа", "Chotqol · tungi iz", "Chatkal · night trail"));
            SetL(so.FindProperty("question"), new LText(
                "Как узнать снежного барса по следу и что растёт рядом?",
                "Qor qoplonini izidan qanday bilamiz va yonida nima o‘sadi?",
                "How do we recognize a snow leopard by its track, and what grows nearby?"));
            SetL(so.FindProperty("doneTitle"), new LText("Тропа пройдена", "Iz bosib o‘tildi", "Trail complete"));
            SetL(so.FindProperty("doneBody"), new LText(
                "Следы, растения и барс — в дневнике. Можно вернуться во двор.",
                "Izlar, o‘simliklar va qoplon — daftarda. Hovliga qaytishingiz mumkin.",
                "Tracks, plants and the leopard are in your notebook. You can return to the courtyard."));
            var hints = so.FindProperty("hints");
            hints.arraySize = 3;
            SetHint(hints.GetArrayElementAtIndex(0), "find_tracks", new LText(
                "F — фонарик. Наведи свет на след, ЛКМ — осмотреть.",
                "F — fonar. Izdagi yorug‘lik, LKM — ko‘rish.",
                "F — flashlight. Light a track, LMB to inspect."));
            SetHint(hints.GetArrayElementAtIndex(1), "spot_animal", new LText(
                "Собери цепочку следов — барс появится у тропы.",
                "Izlar zanjirini to‘plang — qoplon chiqadi.",
                "Complete the track chain — the leopard appears on the trail."));
            SetHint(hints.GetArrayElementAtIndex(2), "field_notebook", new LText(
                "Отметь растения и барса — дневник слева внизу.",
                "O‘simliklar va qoplonni belgilang — daftar chapda pastda.",
                "Log plants and the leopard — notebook is bottom-left."));
            so.ApplyModifiedPropertiesWithoutUndo();
            SilenceSpaceExitButton();
        }

        static void WireBiomeMission(string sceneName)
        {
            string ru = sceneName switch
            {
                "Biome_Desert" => "Пустыня · экспедиция",
                "Biome_Adyr" => "Адыры · экспедиция",
                "Biome_Mountains" => "Горы · экспедиция",
                "Biome_Tugai" => "Тугаи · экспедиция",
                _ => "Биом · экспедиция"
            };
            string uz = sceneName switch
            {
                "Biome_Desert" => "Cho‘l · ekspeditsiya",
                "Biome_Adyr" => "Adirlar · ekspeditsiya",
                "Biome_Mountains" => "Tog‘lar · ekspeditsiya",
                "Biome_Tugai" => "Tugay · ekspeditsiya",
                _ => "Biom · ekspeditsiya"
            };
            string en = sceneName switch
            {
                "Biome_Desert" => "Desert · expedition",
                "Biome_Adyr" => "Foothills · expedition",
                "Biome_Mountains" => "Mountains · expedition",
                "Biome_Tugai" => "Tugai · expedition",
                _ => "Biome · expedition"
            };

            var go = GameObject.Find("OLAM_Mission") ?? new GameObject("OLAM_Mission");
            var panel = go.GetComponent<OlamMissionPanel>() ?? go.AddComponent<OlamMissionPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("spaceScene").stringValue = sceneName;
            so.FindProperty("hubScene").stringValue = "NatureDome";
            SetL(so.FindProperty("title"), new LText(ru, uz, en));
            SetL(so.FindProperty("question"), new LText(
                "Кто живёт в этом биоме и чем он связан с соседями?",
                "Bu biomda kim yashaydi va qo‘shnilari bilan bog‘liqligi qanday?",
                "Who lives in this biome, and how is it linked to its neighbours?"));
            SetL(so.FindProperty("doneTitle"), new LText("Виды записаны", "Turlar yozildi", "Species logged"));
            SetL(so.FindProperty("doneBody"), new LText(
                "Эко-сканер пополнил гербарий. Можно вернуться в купол.",
                "Eko-skaner gerbariyni to‘ldirdi. Gumbazga qaytishingiz mumkin.",
                "The eco-scanner filled the herbarium. You can return to the dome."));
            var hints = so.FindProperty("hints");
            hints.arraySize = 1;
            SetHint(hints.GetArrayElementAtIndex(0), "eco_scan", new LText(
                "Наведи на вид и нажми F — карточка и озвучка.",
                "Turga qarab F bosing — kartochka va ovoz.",
                "Aim at a species and press F — card and voice."));
            so.ApplyModifiedPropertiesWithoutUndo();
            SilenceSpaceExitButton();
        }

        static void WireToprakFallback()
        {
            var go = GameObject.Find("OLAM_Mission") ?? new GameObject("OLAM_Mission");
            var panel = go.GetComponent<OlamMissionPanel>() ?? go.AddComponent<OlamMissionPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("spaceScene").stringValue = "ToprakKala";
            SetL(so.FindProperty("title"), new LText("Топрак-кала", "Topraqqal’a", "Toprak-Kala"));
            SetL(so.FindProperty("question"), new LText(
                "Как из руин снова собрать дворец?",
                "Vayronalardan saroyni qanday yig‘amiz?",
                "How do we rebuild the palace from ruins?"));
            SetL(so.FindProperty("doneTitle"), new LText("Реконструкция готова", "Rekonstruksiya tayyor", "Reconstruction done"));
            SetL(so.FindProperty("doneBody"), new LText(
                "Факт, эпохи и детали — на месте. Можно во двор.",
                "Fakt, davrlar va detallar joyida. Hovliga qayting.",
                "Fact, eras and pieces are in place. Return to the courtyard."));
            so.ApplyModifiedPropertiesWithoutUndo();
            SilenceSpaceExitButton();
        }

        /// <summary>Хаб и купол природы — вывески на пештаках; в биомах Label убираем.</summary>
        static void SoftPortalLabels()
        {
            string scene = EditorSceneManager.GetActiveScene().name;
            bool keep = scene == "OlamHub" || scene == "NatureDome";
            foreach (var portal in Object.FindObjectsByType<ScenePortal>(FindObjectsInactive.Include))
            {
                var label = portal.transform.Find("Label");
                if (!keep)
                {
                    if (label != null) Object.DestroyImmediate(label.gameObject);
                    continue;
                }
                var so = new SerializedObject(portal);
                var labelText = so.FindProperty("labelText").objectReferenceValue as TMP_Text;
                if (labelText == null) continue;
                labelText.textWrappingMode = TextWrappingModes.NoWrap;
                labelText.overflowMode = TextOverflowModes.Ellipsis;
                if (labelText.color.r > 0.9f && labelText.color.g > 0.9f && labelText.color.b > 0.9f)
                    labelText.color = OlamUiKit.Parchment;
            }
        }

        static void SilenceSpaceExitButton()
        {
            foreach (var exit in Object.FindObjectsByType<OlamSpaceExit>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(exit);
                so.FindProperty("buildButton").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void SetHint(SerializedProperty p, string goalId, LText text)
        {
            p.FindPropertyRelative("goalId").stringValue = goalId;
            SetL(p.FindPropertyRelative("text"), text);
        }

        static void SetL(SerializedProperty p, LText t)
        {
            p.FindPropertyRelative("ru").stringValue = t.ru;
            p.FindPropertyRelative("uz").stringValue = t.uz;
            p.FindPropertyRelative("en").stringValue = t.en;
        }

        static string HierarchyPath(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
#endif
