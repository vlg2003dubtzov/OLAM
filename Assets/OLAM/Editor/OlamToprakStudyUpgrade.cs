#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Olam.Core;
using Olam.History;
using Olam.UI;

namespace Olam.EditorTools
{
    /// <summary>
    /// Доработка актуальной ToprakKala: миссия «факт / реконструкция», панель шагов, глина URP.
    /// Не пересобирает сцену с нуля — правит существующую сборку Claude Code / прежний builder.
    /// </summary>
    public static class OlamToprakStudyUpgrade
    {
        const string ScenePath = "Assets/OLAM/Scenes/ToprakKala.unity";
        const string EntryPath = "Assets/OLAM/ScriptableObjects/Entry_ToprakKala.asset";

        [MenuItem("OLAM/History/Upgrade Toprak-Kala Study Mission")]
        public static void Upgrade()
        {
            var entry = EnrichEntry();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Localization отдельно от квестов (как в Тандыре)
            var systems = GameObject.Find("OLAM_Systems");
            if (systems == null) systems = new GameObject("OLAM_Systems");
            if (systems.GetComponent<Localization>() == null)
                systems.AddComponent<Localization>();

            var oldQm = systems.GetComponent<QuestManager>();
            if (oldQm != null)
                Object.DestroyImmediate(oldQm);

            var questsGo = GameObject.Find("OLAM_Quests");
            if (questsGo == null) questsGo = new GameObject("OLAM_Quests");
            var qm = questsGo.GetComponent<QuestManager>() ?? questsGo.AddComponent<QuestManager>();
            var qso = new SerializedObject(qm);
            var goals = qso.FindProperty("goals");
            goals.arraySize = HistoryText.Steps.Length;
            for (int i = 0; i < HistoryText.Steps.Length; i++)
            {
                var (id, required, title, _) = HistoryText.Steps[i];
                var g = goals.GetArrayElementAtIndex(i);
                g.FindPropertyRelative("id").stringValue = id;
                SetL(g.FindPropertyRelative("title"), title);
                g.FindPropertyRelative("required").intValue = required;
            }
            qso.ApplyModifiedPropertiesWithoutUndo();

            var missionGo = GameObject.Find("OLAM_Mission");
            if (missionGo == null) missionGo = new GameObject("OLAM_Mission");
            var panel = missionGo.GetComponent<OlamMissionPanel>() ?? missionGo.AddComponent<OlamMissionPanel>();
            var mso = new SerializedObject(panel);
            mso.FindProperty("spaceScene").stringValue = "ToprakKala";
            SetL(mso.FindProperty("title"), HistoryText.MissionTitle);
            SetL(mso.FindProperty("question"), HistoryText.MissionQuestion);
            SetL(mso.FindProperty("doneTitle"), HistoryText.DoneTitle);
            SetL(mso.FindProperty("doneBody"), HistoryText.DoneBody);
            var hints = mso.FindProperty("hints");
            hints.arraySize = HistoryText.Steps.Length;
            for (int i = 0; i < HistoryText.Steps.Length; i++)
            {
                var h = hints.GetArrayElementAtIndex(i);
                h.FindPropertyRelative("goalId").stringValue = HistoryText.Steps[i].id;
                SetL(h.FindPropertyRelative("text"), HistoryText.Steps[i].hint);
            }
            mso.ApplyModifiedPropertiesWithoutUndo();

            // Табличка → StudyPoint
            var plaque = GameObject.Find("Encyclopedia_Plaque");
            if (plaque != null)
            {
                var show = plaque.GetComponent<ShowEncyclopediaOnSelect>();
                if (show != null) Object.DestroyImmediate(show);
                if (plaque.GetComponent<OlamInteractable>() == null)
                    plaque.AddComponent<OlamInteractable>();
                var study = plaque.GetComponent<StudyPoint>() ?? plaque.AddComponent<StudyPoint>();
                var sso = new SerializedObject(study);
                sso.FindProperty("entry").objectReferenceValue = entry;
                sso.FindProperty("questId").stringValue = "learn_site";
                SetL(sso.FindProperty("cardTitle"), HistoryText.SiteCardTitle);
                SetL(sso.FindProperty("cardBody"), HistoryText.SiteCardBody);
                sso.ApplyModifiedPropertiesWithoutUndo();
                ApplyClay(plaque, new Color(0.55f, 0.4f, 0.25f));
            }

            // EraSwitcher
            var era = Object.FindAnyObjectByType<EraSwitcher>();
            if (era != null)
            {
                var eso = new SerializedObject(era);
                eso.FindProperty("questId").stringValue = "fact_recon";
                eso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Слоты → place_piece
            foreach (var slot in Object.FindObjectsByType<BuildSlot>())
            {
                var sso = new SerializedObject(slot);
                sso.FindProperty("questId").stringValue = "place_piece";
                sso.FindProperty("showLessonCard").boolValue = true;
                sso.ApplyModifiedPropertiesWithoutUndo();
                ApplyClay(slot.gameObject, new Color(0.75f, 0.62f, 0.42f, 0.35f));
            }

            foreach (var piece in Object.FindObjectsByType<BuildPiece>())
                ApplyClay(piece.gameObject, PieceColor(piece.PieceId));

            foreach (var n in new[] { "Ruin_Wall_L", "Ruin_Wall_R", "Ruin_Column_Stump" })
            {
                var ruin = GameObject.Find(n);
                if (ruin != null) ApplyClay(ruin, new Color(0.48f, 0.36f, 0.26f));
            }

            var ground = GameObject.Find("Desert_Ground");
            if (ground != null)
            {
                var sand = AssetDatabase.LoadAssetAtPath<Material>("Assets/OLAM/Materials/Mat_DesertSand.mat");
                if (sand != null)
                    ground.GetComponent<MeshRenderer>().sharedMaterial = sand;
            }

            // ReconstructionManager: финал уже через QuestManager place_piece×4 — отключаем старый questId
            var recon = Object.FindAnyObjectByType<ReconstructionManager>();
            if (recon != null)
            {
                var rso = new SerializedObject(recon);
                rso.FindProperty("questId").stringValue = "";
                rso.ApplyModifiedPropertiesWithoutUndo();
            }

            var tip = GameObject.Find("LearningTip");
            if (tip != null)
                tip.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM History: ToprakKala study mission upgraded.");
        }

        static EncyclopediaEntry EnrichEntry()
        {
            var entry = AssetDatabase.LoadAssetAtPath<EncyclopediaEntry>(EntryPath);
            if (entry == null)
            {
                entry = ScriptableObject.CreateInstance<EncyclopediaEntry>();
                AssetDatabase.CreateAsset(entry, EntryPath);
            }
            var so = new SerializedObject(entry);
            so.FindProperty("id").stringValue = "toprak_kala";
            SetL(so.FindProperty("title"), new LText("Топрак-кала", "Topraqqal’a", "Toprak-Kala"));
            so.FindProperty("scientificName").stringValue = "Toprak-Kala (Khorezm)";
            SetL(so.FindProperty("description"), new LText(
                "Дворец и город Хорезма (первые века н. э.). Сырцовый кирпич, залы с росписями. Раскопки С. П. Толстова с 1938 г.",
                "Xorazm saroyi va shahri (milodiy dastlabki asrlar). Xom g‘isht, naqshli zallar. 1938-yildan S. P. Tolstov qazishmalari.",
                "Khorezm palace-city (early centuries CE). Mud brick, painted halls. Excavated by S. P. Tolstov from 1938."));
            var biome = so.FindProperty("biome");
            if (biome != null) biome.enumValueIndex = (int)BiomeId.History;
            var cat = so.FindProperty("category");
            if (cat != null) cat.enumValueIndex = (int)SpeciesCategory.TreesShrubs; // unused for history; keep default
            var status = so.FindProperty("status");
            if (status != null) status.enumValueIndex = (int)ConservationStatus.Common;
            var power = so.FindProperty("powerFact");
            if (power != null)
                SetL(power, new LText(
                    "Плотный слой — факт раскопок; прозрачный — реконструкция учёных.",
                    "Zich qatlam — qazishma fakti; shaffof — olimlar rekonstruksiyasi.",
                    "Solid = excavation fact; translucent = scholarly reconstruction."));
            var hint = so.FindProperty("interactHint");
            if (hint != null)
                SetL(hint, new LText("Сравни руины и реконструкцию", "Vayrona va rekonstruksiyani solishtir", "Compare ruins and reconstruction"));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(entry);
            return entry;
        }

        static Color PieceColor(string id) => id switch
        {
            "wall_n" => new Color(0.7f, 0.55f, 0.38f),
            "wall_e" => new Color(0.68f, 0.52f, 0.36f),
            "column" => new Color(0.72f, 0.58f, 0.42f),
            "arch" => new Color(0.66f, 0.5f, 0.34f),
            _ => new Color(0.6f, 0.45f, 0.3f)
        };

        static void ApplyClay(GameObject go, Color color)
        {
            if (go == null) return;
            var shader = Shader.Find("OLAM/Clay Stylized") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            var r = go.GetComponent<MeshRenderer>();
            if (r == null) return;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            r.sharedMaterial = mat;
        }

        static void SetL(SerializedProperty p, LText t)
        {
            p.FindPropertyRelative("ru").stringValue = t.ru;
            p.FindPropertyRelative("uz").stringValue = t.uz;
            p.FindPropertyRelative("en").stringValue = t.en;
        }
    }
}
#endif
