#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Olam.EditorTools
{
    /// <summary>
    /// Batch 2026-11-01: стены музея/тандыра + чинара/навес вместо кубов-заглушек.
    /// Меню: OLAM → Rodin → Place Walls Batch 2026-11-01
    /// </summary>
    public static class OlamPlaceWallBatch
    {
        const string Prefabs = "Assets/OLAM/Models/Rodin/Prefabs/";

        [MenuItem("OLAM/Rodin/Place Walls Batch 2026-11-01")]
        public static void PlaceMenu()
        {
            AssetDatabase.Refresh();
            OlamRodinPrefabs.BuildAll();
            PlaceToprak();
            PlaceTandoor();
            PlaceHubTree();
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: стены музея/тандыра + чинара хаба поставлены (batch 2026-11-01).");
        }

        static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}{name}.prefab");

        static Transform EnsureRoot(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
            go = new GameObject(name);
            return go.transform;
        }

        static GameObject Put(Transform parent, string prefab, Vector3 pos, float yaw, float scale = 1f)
        {
            var asset = Prefab(prefab);
            if (asset == null)
            {
                Debug.LogWarning("OLAM missing prefab " + prefab);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static void HideCubeWalls(params string[] names)
        {
            foreach (var n in names)
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                // коллайдер куба оставляем — игрок не провалится, пока у Rodin нет mesh collider
            }
        }

        static void PlaceToprak()
        {
            var scene = EditorSceneManager.OpenScene("Assets/OLAM/Scenes/ToprakKala.unity", OpenSceneMode.Single);
            var root = EnsureRoot("OLAM_RodinWalls");

            // размеры кубов-заглушек: N 14×2.6, E/W 12×2.6, S крылья 5.2×2.6
            // museum_wall_long ≈ 6 м по ширине — 2 сегмента на длинную сторону
            Put(root, "museum_wall_long_main", new Vector3(-3.5f, 0f, 7.2f), 0f, 1f);
            Put(root, "museum_wall_long_main", new Vector3(3.5f, 0f, 7.2f), 0f, 1f);
            Put(root, "museum_wall_long_main", new Vector3(7f, 0f, 1.5f), 90f, 1.1f);
            Put(root, "museum_wall_long_main", new Vector3(-7f, 0f, 1.5f), -90f, 1.1f);
            Put(root, "museum_wall_gate_main", new Vector3(-4.2f, 0f, -4.2f), 180f, 1.15f);
            Put(root, "museum_wall_gate_main", new Vector3(4.2f, 0f, -4.2f), 180f, 1.15f);

            HideCubeWalls("Wall_N", "Wall_E", "Wall_W", "Wall_S_L", "Wall_S_R", "Lintel_S", "Niche_L", "Niche_R");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void PlaceTandoor()
        {
            // закрытый музейный зал вместо открытого двора + «гриб»-перголы
            OlamTandoorMuseumRoom.Dress();
        }

        static void PlaceHubTree()
        {
            var scene = EditorSceneManager.OpenScene("Assets/OLAM/Scenes/OlamHub.unity", OpenSceneMode.Single);
            var root = EnsureRoot("OLAM_RodinTrees");

            // заменить «шариковые» чинары за стеной — две живые
            Put(root, "tree_chinar_hub_main", new Vector3(-8.5f, 0f, 13f), 20f, 1f);
            Put(root, "tree_chinar_hub_main", new Vector3(8.8f, 0f, 13.5f), -25f, 0.95f);

            foreach (var n in new[] { "Tree_Chinar_0", "Tree_Chinar_1", "Tree_Chinar_2" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
#endif
