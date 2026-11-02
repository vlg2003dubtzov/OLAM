#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Olam.Core;

namespace Olam.EditorTools
{
    /// <summary>
    /// Вешает OlamSpaceExit и чинит коллайдеры обратных порталов (без полной пересборки Dress).
    /// </summary>
    public static class OlamSpaceExitWire
    {
        struct SceneExit
        {
            public string path;
            public string exitScene;
        }

        static readonly SceneExit[] Scenes =
        {
            new() { path = "Assets/OLAM/Scenes/Biome_Desert.unity", exitScene = "NatureDome" },
            new() { path = "Assets/OLAM/Scenes/Biome_Adyr.unity", exitScene = "NatureDome" },
            new() { path = "Assets/OLAM/Scenes/Biome_Mountains.unity", exitScene = "NatureDome" },
            new() { path = "Assets/OLAM/Scenes/Biome_Tugai.unity", exitScene = "NatureDome" },
            new() { path = "Assets/OLAM/Scenes/ChatkalNightTrail.unity", exitScene = "OlamHub" },
            new() { path = "Assets/OLAM/Scenes/NatureDome.unity", exitScene = "OlamHub" },
            new() { path = "Assets/OLAM/Scenes/ToprakKala.unity", exitScene = "OlamHub" },
            new() { path = "Assets/OLAM/Scenes/Tandoor.unity", exitScene = "OlamHub" },
        };

        [MenuItem("OLAM/Core/Wire Space Exit (Esc + Back)")]
        public static void WireAll()
        {
            var open = EditorSceneManager.GetActiveScene().path;
            int n = 0;
            foreach (var s in Scenes)
            {
                if (!File.Exists(s.path)) continue;
                var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
                WireScene(s.exitScene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                n++;
            }
            if (!string.IsNullOrEmpty(open) && File.Exists(open))
                EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
            Debug.Log($"OLAM: SpaceExit wired in {n} scenes.");
        }

        static void WireScene(string exitScene)
        {
            var systems = GameObject.Find("OLAM_Systems");
            if (systems == null) systems = new GameObject("OLAM_Systems");

            // Toprak/Tandoor уже имеют «Во двор» в MissionPanel — Escape дублируем мягко,
            // кнопку не строим, чтобы не было двух «назад».
            bool hasMission = Object.FindAnyObjectByType<Olam.UI.OlamMissionPanel>() != null;
            var exit = systems.GetComponent<OlamSpaceExit>();
            if (exit == null) exit = systems.AddComponent<OlamSpaceExit>();
            var so = new SerializedObject(exit);
            so.FindProperty("exitScene").stringValue = exitScene;
            so.FindProperty("buildButton").boolValue = !hasMission;
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (var portal in Object.FindObjectsByType<ScenePortal>())
            {
                var name = portal.gameObject.name;
                if (!name.Contains("Return")) continue;
                EnsureReturnHit(portal);
            }
        }

        static void EnsureReturnHit(ScenePortal portal)
        {
            var go = portal.gameObject;
            if (!go.TryGetComponent<BoxCollider>(out var box))
                box = go.AddComponent<BoxCollider>();
            // крупная зона клика в проёме арки (локальные метры портала)
            if (box.size.magnitude < 1.5f)
            {
                box.center = Vector3.zero;
                box.size = new Vector3(2.2f, 3.2f, 0.6f);
            }
            box.isTrigger = false;
            // если рядом есть арка — подогнать под её панель
            var arch = GameObject.Find("Arch_" + go.name);
            if (arch != null)
            {
                var panel = arch.transform.Find("Panel");
                if (panel != null && panel.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    var b = mf.sharedMesh.bounds;
                    Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                    foreach (float x in new[] { b.min.x, b.max.x })
                        foreach (float y in new[] { b.min.y, b.max.y })
                            foreach (float z in new[] { -0.08f, 0.08f })
                            {
                                var p = go.transform.InverseTransformPoint(panel.TransformPoint(new Vector3(x, y, z)));
                                min = Vector3.Min(min, p);
                                max = Vector3.Max(max, p);
                            }
                    box.center = (min + max) * 0.5f;
                    box.size = Vector3.Max(max - min, new Vector3(0.4f, 0.4f, 0.3f));
                }
            }
        }
    }
}
#endif
