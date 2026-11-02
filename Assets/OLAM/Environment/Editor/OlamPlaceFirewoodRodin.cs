#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Olam.Kitchen;

namespace Olam.EditorTools
{
    /// <summary>
    /// Меню: OLAM → Rodin → Place Kitchen Firewood
    /// Вешает kitchen_firewood_main на Firewood_* / template вместо цилиндров/ствола.
    /// </summary>
    public static class OlamPlaceFirewoodRodin
    {
        const string PrefabPath = "Assets/OLAM/Models/Rodin/Prefabs/kitchen_firewood_main.prefab";
        const string ScenePath = "Assets/OLAM/Scenes/Tandoor.unity";

        [MenuItem("OLAM/Rodin/Place Kitchen Firewood")]
        public static void Place()
        {
            AssetDatabase.Refresh();
            OlamRodinPrefabs.BuildAll();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("OLAM: нет " + PrefabPath + " — сначала rodin_process kitchen_firewood.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int n = 0;
            foreach (var fw in Object.FindObjectsByType<Firewood>(FindObjectsInactive.Include))
            {
                if (fw == null) continue;
                var go = fw.gameObject;

                // спрятать старый меш (цилиндр / Stock_LogVisual)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name.StartsWith("Rodin_")) continue;
                    r.enabled = false;
                }
                var oldStock = go.transform.Find("Stock_LogVisual");
                if (oldStock != null) Object.DestroyImmediate(oldStock.gameObject);
                var oldRodin = go.transform.Find("Rodin_FirewoodVisual");
                if (oldRodin != null) Object.DestroyImmediate(oldRodin.gameObject);

                var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab, go.transform);
                vis.name = "Rodin_FirewoodVisual";
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                vis.transform.localScale = Vector3.one;
                foreach (var c in vis.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                n++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"OLAM: kitchen_firewood на {n} поленьях.");
        }
    }
}
#endif
