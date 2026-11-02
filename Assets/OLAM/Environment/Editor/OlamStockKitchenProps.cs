#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Olam.Core;
using Olam.Kitchen;

namespace Olam.EditorTools
{
    /// <summary>
    /// Poly Haven CC0: стол пекаря, чайный столик под дастархан, полено вместо кубов/цилиндров.
    /// Меню: OLAM → Stock → Place Kitchen Props (Poly Haven)
    /// </summary>
    public static class OlamStockKitchenProps
    {
        const string ScenePath = "Assets/OLAM/Scenes/Tandoor.unity";
        const string Stock = "Assets/OLAM/Models/Stock";
        const string PrefabDir = "Assets/OLAM/Models/Stock/Prefabs";

        [MenuItem("OLAM/Stock/Place Kitchen Props (Poly Haven)")]
        public static void Place()
        {
            Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();

            var prepSrc = FirstModel($"{Stock}/kitchen_prep_table");
            var teaSrc = FirstModel($"{Stock}/kitchen_dastarkhan_table");
            var logSrc = FirstModel($"{Stock}/kitchen_firewood");
            if (prepSrc == null || teaSrc == null || logSrc == null)
            {
                Debug.LogError("OLAM Stock: нет glTF в Models/Stock (prep/tea/firewood).");
                return;
            }

            var prepPf = EnsurePrefab(prepSrc, "stock_prep_table", $"{Stock}/kitchen_prep_table/textures", "WoodenTable_01");
            var teaPf = EnsurePrefab(teaSrc, "stock_dastarkhan_table", $"{Stock}/kitchen_dastarkhan_table/textures", "chinese_tea_table");
            var logPf = EnsurePrefab(logSrc, "stock_firewood_log", $"{Stock}/kitchen_firewood/textures", "dead_tree_trunk");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var rootGo = GameObject.Find("OLAM_StockKitchen");
            if (rootGo != null) Object.DestroyImmediate(rootGo);
            rootGo = new GameObject("OLAM_StockKitchen");
            var root = rootGo.transform;

            // --- PrepTable: спрятать куб, поставить WoodenTable ---
            var prep = GameObject.Find("PrepTable");
            Vector3 prepPos = prep != null ? prep.transform.position : new Vector3(1.05f, 0f, 0.55f);
            if (prep != null)
            {
                foreach (var r in prep.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                // коллайдер куба оставляем как опору для предметов
            }
            var prepInst = (GameObject)PrefabUtility.InstantiatePrefab(prepPf, root);
            prepInst.name = "Stock_PrepTable";
            FitOnFootprint(prepInst, prepPos, targetHeight: 0.70f, targetWidth: 0.95f, yaw: -15f);
            float prepTop = TopY(prepInst);
            LiftItems(new[] { "Dough", "WaterBowl", "Chekich", "BakerCushion" }, prepTop + 0.01f);

            // --- Tapchan / дастархан: низкий chinese_tea_table ---
            var tap = GameObject.Find("Tapchan");
            Vector3 teaPos = tap != null ? tap.transform.position : new Vector3(2.05f, 0f, 1.35f);
            // центр топчана был на mid-height куба — ставим ножки на пол
            teaPos.y = 0f;
            if (tap != null)
                foreach (var r in tap.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            HideNamed("NonTable");
            HideNamed("Dastarkhan");

            var teaInst = (GameObject)PrefabUtility.InstantiatePrefab(teaPf, root);
            teaInst.name = "Stock_DastarkhanTable";
            FitOnFootprint(teaInst, teaPos, targetHeight: 0.42f, targetWidth: 1.15f, yaw: -20f);
            float teaTop = TopY(teaInst);

            // уже стоящий Rodin kitchen_dastarkhan / non_stack — поднять на столешницу
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null) continue;
                var n = t.name;
                if (n.Contains("kitchen_dastarkhan") || n.Contains("non_stack") || n == "ServeZone")
                {
                    var p = t.position;
                    // только корневые / заметные объекты у зоны дастархана
                    if (Mathf.Abs(p.x - 2.05f) < 1.5f && Mathf.Abs(p.z - 1.35f) < 1.5f)
                    {
                        if (n == "ServeZone")
                            t.position = new Vector3(p.x, teaTop + 0.24f, p.z);
                        else if (n.Contains("non_stack"))
                            t.position = new Vector3(p.x, teaTop + 0.01f, p.z);
                        else if (n.Contains("kitchen_dastarkhan"))
                            t.position = new Vector3(p.x, teaTop + 0.005f, p.z);
                    }
                }
            }
            // скатерть-примитив если есть
            var cloth = GameObject.Find("Dastarkhan");
            if (cloth != null)
            {
                foreach (var r in cloth.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                cloth.transform.position = new Vector3(2.05f, teaTop + 0.005f, 1.35f);
            }

            // --- дрова: визуал ствола Poly Haven на каждом Firewood_* ---
            ReplaceFirewoodVisuals(logPf);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Stock: PrepTable + дастархан-стол + дрова из Poly Haven (CC0).");
        }

        static void ReplaceFirewoodVisuals(GameObject logPrefab)
        {
            foreach (var fw in Object.FindObjectsByType<Firewood>(FindObjectsInactive.Include))
            {
                if (fw == null) continue;
                var go = fw.gameObject;
                // спрятать примитив-цилиндр
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.transform != go.transform && r.transform.parent != go.transform)
                        continue;
                    // не трогаем уже поставленный stock visual
                    if (r.gameObject.name.StartsWith("Stock_")) continue;
                    r.enabled = false;
                }
                // удалить старый stock visual
                var old = go.transform.Find("Stock_LogVisual");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var vis = (GameObject)PrefabUtility.InstantiatePrefab(logPrefab, go.transform);
                vis.name = "Stock_LogVisual";
                // ствол огромный — сжимаем до полена ~0.4 м
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f);
                ScaleToLength(vis, 0.42f);
                // коллайдер оставляем у родителя Firewood
                foreach (var c in vis.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
            }
        }

        static void ScaleToLength(GameObject go, float targetLen)
        {
            var b = RendererBounds(go);
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (longest < 0.001f) return;
            float s = targetLen / longest;
            go.transform.localScale = go.transform.localScale * s;
            // низ на y=0 локально
            b = RendererBounds(go);
            var lp = go.transform.localPosition;
            go.transform.localPosition = new Vector3(lp.x, lp.y - (b.min.y - go.transform.position.y), lp.z);
        }

        static void FitOnFootprint(GameObject go, Vector3 footPos, float targetHeight, float targetWidth, float yaw)
        {
            go.transform.SetPositionAndRotation(footPos, Quaternion.Euler(0f, yaw, 0f));
            var b = RendererBounds(go);
            float h = Mathf.Max(0.01f, b.size.y);
            float w = Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
            float sH = targetHeight / h;
            float sW = targetWidth / w;
            float s = Mathf.Min(sH, sW);
            // для низкого чайного стола важнее высота; для prep — ширина
            if (targetHeight < 0.5f) s = sH;
            go.transform.localScale = Vector3.one * s;
            // поставить на пол (min.y = 0)
            b = RendererBounds(go);
            go.transform.position = new Vector3(footPos.x, footPos.y - b.min.y, footPos.z);
        }

        static float TopY(GameObject go) => RendererBounds(go).max.y;

        static void LiftItems(string[] names, float y)
        {
            foreach (var n in names)
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                var p = go.transform.position;
                go.transform.position = new Vector3(p.x, y, p.z);
            }
        }

        static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static GameObject EnsurePrefab(string modelPath, string prefabName, string texFolder, string texPrefix)
        {
            string path = $"{PrefabDir}/{prefabName}.prefab";
            // всегда пересобираем — материалы/масштаб могли поменяться
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                Debug.LogError("OLAM Stock: model null " + modelPath);
                return null;
            }
            var mat = BuildUrpMat($"{PrefabDir}/{prefabName}_Mat.mat", texFolder, texPrefix);
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
                go.name = prefabName;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                    r.sharedMaterial = mat;
                var mf = go.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.GetComponent<MeshCollider>() == null)
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static Material BuildUrpMat(string matPath, string texFolder, string prefix)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = Path.GetFileNameWithoutExtension(matPath) };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            // Poly Haven: diff / nor_gl / arm (AO-Rough-Metal packed)
            var diff = FindTex(texFolder, prefix + "_diff");
            var nor = FindTex(texFolder, prefix + "_nor_gl");
            var arm = FindTex(texFolder, prefix + "_arm");
            if (diff != null) mat.SetTexture("_BaseMap", diff);
            mat.SetColor("_BaseColor", Color.white);
            if (nor != null)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (arm != null)
            {
                mat.SetTexture("_MetallicGlossMap", arm);
                mat.SetFloat("_Smoothness", 1f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                // в ARM: R=AO G=Rough B=Metal — URP Lit ждёт metal в R и smooth в A; приближённо
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.25f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D FindTex(string folder, string nameStarts)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(p).StartsWith(nameStarts, System.StringComparison.OrdinalIgnoreCase))
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            return null;
        }

        static string FirstModel(string folder)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
                return AssetDatabase.GUIDToAssetPath(guid);
            foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.EndsWith(".gltf", System.StringComparison.OrdinalIgnoreCase)
                    || p.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase)
                    || p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                    return p;
            }
            return null;
        }

        static void HideNamed(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }
    }
}
#endif
