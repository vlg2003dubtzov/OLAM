#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Olam.EditorTools
{
    /// <summary>
    /// Пакет 2026-10-30: префабы из Processed + постановка в биомы / Топрак / Тандыр.
    /// Меню: OLAM → Rodin → Install Batch 2026-10-30
    /// </summary>
    public static class OlamRodinBatchInstall
    {
        const string PrefabRoot = "Assets/OLAM/Models/Rodin/Prefabs";

        [MenuItem("OLAM/Rodin/Install Batch 2026-10-30")]
        public static void Install()
        {
            AssetDatabase.Refresh();
            OlamRodinPrefabs.BuildAll();

            // Топрак: добавить пролом стены рядом с существующими руинами
            PlaceToprakBreach();

            // Кухня: модели Rodin (миска, подушка, дастархан, печка, бочка) теперь ставит сам OlamTandoorSceneBuilder
            // (Claude Code, 2026-10-30); здесь они дублировались, а гербарий натуралиста попадал на кухню.
            // PlaceKitchenProps больше не вызывается.

            // Биомы: Swap через Dress (пересоздаёт OLAM_Dressing)
            OlamSceneDressing.DressAll();

            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Rodin: batch 2026-10-30 установлен (префабы + Dress + кухня/Топрак).");
        }

        static void PlaceToprakBreach()
        {
            var scene = EditorSceneManager.OpenScene("Assets/OLAM/Scenes/ToprakKala.unity", OpenSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/toprak_ruin_breach_main.prefab");
            var wall = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/toprak_ruins_wall_long.prefab");
            var pillar = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/toprak_ruins_pillar.prefab");
            if (prefab == null) return;

            var root = GameObject.Find("OLAM_RodinBatch");
            if (root != null) Object.DestroyImmediate(root);
            root = new GameObject("OLAM_RodinBatch");

            void Put(GameObject asset, Vector3 pos, float yawY)
            {
                if (asset == null) return;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yawY, 0f));
            }

            Put(prefab, new Vector3(2.5f, 0f, 4f), 90f);
            Put(wall, new Vector3(-1.2f, 0f, 4f), 90f);
            Put(pillar, new Vector3(0.6f, 0f, 5.2f), 0f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void PlaceKitchenProps()
        {
            var scene = EditorSceneManager.OpenScene("Assets/OLAM/Scenes/Tandoor.unity", OpenSceneMode.Single);
            var root = GameObject.Find("OLAM_RodinBatch");
            if (root != null) Object.DestroyImmediate(root);
            root = new GameObject("OLAM_RodinBatch");

            void Put(string name, Vector3 pos, float yaw)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{name}.prefab");
                if (asset == null) return;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }

            Put("kitchen_dastarkhan_main", new Vector3(1.4f, 0f, -0.8f), 20f);
            Put("kitchen_pestle_main", new Vector3(0.55f, 0.85f, 0.2f), 0f);
            Put("kitchen_clay_stove_main", new Vector3(-1.6f, 0f, 0.6f), -30f);
            Put("herbarium_journal_main", new Vector3(0.7f, 0.85f, -0.3f), 15f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
#endif
