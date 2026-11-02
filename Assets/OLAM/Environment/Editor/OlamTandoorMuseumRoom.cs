#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Olam.Core;

namespace Olam.EditorTools
{
    /// <summary>
    /// Тандыр: закрытый музейный зал без «серой дыры» —
    /// сплошная оболочка, окна с видом на город, Rodin-декор поверх.
    /// Меню: OLAM → Environment → Dress Tandoor Museum Room
    /// </summary>
    public static class OlamTandoorMuseumRoom
    {
        const string ScenePath = "Assets/OLAM/Scenes/Tandoor.unity";
        const string Prefabs = "Assets/OLAM/Models/Rodin/Prefabs/";
        const string MatDir = "Assets/OLAM/Materials/Ambient";
        const string RoomRoot = "OLAM_MuseumRoom";
        const string CityTex = "Assets/OLAM/UI/Covers/Concepts/Ambient_Hub.jpg";
        const string YardTex = "Assets/OLAM/UI/Covers/Concepts/Ambient_Tandoor.jpg";

        [MenuItem("OLAM/Environment/Dress Tandoor Museum Room")]
        public static void Dress()
        {
            Directory.CreateDirectory(MatDir);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            DestroyGo("OLAM_RodinWalls");
            DestroyGo("TandoorCourtyard");
            var dressing = GameObject.Find("OLAM_Dressing");
            if (dressing != null)
            {
                foreach (var child in new[] { "TandoorCourtyard", "AmbientBackdrop", "Pergola" })
                {
                    var t = dressing.transform.Find(child);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
            }
            DestroyGo("Pergola");
            HideRenderer("Floor");
            HideRenderer("ClayYard");

            var rootGo = GameObject.Find(RoomRoot);
            if (rootGo != null) Object.DestroyImmediate(rootGo);
            rootGo = new GameObject(RoomRoot);
            var root = rootGo.transform;

            var plaster = TexturedOrFlat("Mat_Room_Plaster", "Mat_PH_ClayPlaster",
                new Color(0.82f, 0.72f, 0.56f), 1.6f);
            var adobe = TexturedOrFlat("Mat_Room_AdobeBrick", "Mat_PH_BrickPaving",
                new Color(0.70f, 0.55f, 0.38f), 2.2f);
            var floorMat = TexturedOrFlat("Mat_Room_Floor", "Mat_PH_DryGround",
                new Color(0.55f, 0.45f, 0.32f), 3.5f);
            var ceilMat = Flat("Mat_Room_Ceiling", new Color(0.92f, 0.88f, 0.80f));
            var wood = Flat("Mat_Room_WindowFrame", new Color(0.35f, 0.22f, 0.12f));
            var cityMat = BackdropMat("Mat_Room_CityView", CityTex);
            var yardMat = BackdropMat("Mat_Room_YardView", YardTex);

            // просторный зал
            const float halfW = 6.2f;
            const float halfD = 7.2f;
            const float cx = 0f;
            const float cz = 1.5f;
            const float wallH = 3.2f;
            const float thick = 0.38f;
            const float winW = 1.8f;
            const float winH = 1.35f;
            const float winSill = 1.05f;

            // пол + потолок — без щелей
            Box(root, "Room_Floor", new Vector3(cx, -0.06f, cz),
                new Vector3(halfW * 2f + 1.2f, 0.12f, halfD * 2f + 1.2f), floorMat);
            var ceil = Box(root, "Room_Ceiling", new Vector3(cx, wallH + 0.08f, cz),
                new Vector3(halfW * 2f + 1.4f, 0.16f, halfD * 2f + 1.4f), ceilMat);
            Object.DestroyImmediate(ceil.GetComponent<Collider>());

            // —— сплошная оболочка (закрывает серое небо) ——
            // север (сплошная)
            Box(root, "Shell_N", new Vector3(cx, wallH * 0.5f, cz + halfD),
                new Vector3(halfW * 2f + thick, wallH, thick), plaster);

            // юг: дверь по центру + два крыла + притолока
            const float doorW = 2.4f;
            float wing = (halfW * 2f - doorW) * 0.5f;
            Box(root, "Shell_S_L", new Vector3(cx - doorW * 0.5f - wing * 0.5f, wallH * 0.5f, cz - halfD),
                new Vector3(wing, wallH, thick), plaster);
            Box(root, "Shell_S_R", new Vector3(cx + doorW * 0.5f + wing * 0.5f, wallH * 0.5f, cz - halfD),
                new Vector3(wing, wallH, thick), plaster);
            Box(root, "Shell_S_Lintel", new Vector3(cx, wallH - 0.35f, cz - halfD),
                new Vector3(doorW + 0.2f, 0.7f, thick * 1.15f), adobe);

            // запад / восток со оконными проёмами
            BuildWallWithWindows(root, "Shell_W", cx - halfW, cz, halfD, wallH, thick, winW, winH, winSill,
                -90f, plaster, wood, cityMat);
            BuildWallWithWindows(root, "Shell_E", cx + halfW, cz, halfD, wallH, thick, winW, winH, winSill,
                90f, plaster, wood, cityMat);

            // декор Rodin поверх оболочки (не несущий)
            PutWall(root, "museum_wall_long_main", new Vector3(cx - 3.0f, 0f, cz + halfD - 0.05f), 0f, new Vector3(1.0f, 1.1f, 0.18f));
            PutWall(root, "museum_wall_long_main", new Vector3(cx + 3.0f, 0f, cz + halfD - 0.05f), 0f, new Vector3(1.0f, 1.1f, 0.18f));
            PutWall(root, "tandoor_wall_niche_main", new Vector3(cx, 0f, cz + halfD - 0.2f), 0f, new Vector3(1.05f, 1.0f, 1f));
            PutWall(root, "tandoor_wall_plain_main", new Vector3(cx - halfW + 0.05f, 0f, cz + 3.2f), -90f, new Vector3(1.1f, 1.05f, 0.28f));
            PutWall(root, "tandoor_wall_plain_main", new Vector3(cx + halfW - 0.05f, 0f, cz + 3.2f), 90f, new Vector3(1.1f, 1.05f, 0.28f));
            PutWall(root, "tandoor_wall_entrance_main", new Vector3(cx, 0f, cz - halfD + 0.05f), 180f, new Vector3(1.05f, 1.1f, 0.9f));

            var doors = LoadPrefab("hub_doors_main");
            if (doors != null)
            {
                var d = (GameObject)PrefabUtility.InstantiatePrefab(doors, root);
                d.name = "Room_ExitDoors";
                d.transform.SetPositionAndRotation(new Vector3(cx, 0f, cz - halfD + 0.08f), Quaternion.Euler(0f, 180f, 0f));
                d.transform.localScale = Vector3.one * 1.15f;
            }

            // городской цилиндр снаружи — если камера всё же глянет в щель
            PlaceCityBackdrop(root, cx, cz, halfW, halfD, cityMat, yardMat);

            InteriorLight();
            SealCamera();
            FixExplorer(new Vector3(0f, 0.08f, cz - halfD + 2.4f));
            EnsureWalkFloor(cx, cz, halfW, halfD);

            foreach (var n in new[]
                     {
                         "Wall_N", "Wall_E", "Wall_W", "Wall_S_L", "Wall_S_R", "Lintel_S",
                         "Niche_N", "Niche_W", "Niche_N_Tile", "Niche_W_Tile", "Pergola", "Wall"
                     })
                HideAllNamed(n);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: Tandoor — сплошной зал + окна с городским видом, без серого неба.");
        }

        /// <summary>Стена вдоль Z: панели вокруг 2 окон + рамы + «город» в проёме.</summary>
        static void BuildWallWithWindows(
            Transform parent, string prefix, float x, float cz, float halfD,
            float wallH, float thick, float winW, float winH, float sill,
            float yaw, Material wallMat, Material frameMat, Material cityMat)
        {
            float depth = halfD * 2f;
            // два окна: ближе к югу и ближе к северу
            float[] winZ = { cz - halfD * 0.45f, cz + halfD * 0.35f };

            // нижний пояс под окнами
            Box(parent, prefix + "_Sill", new Vector3(x, sill * 0.5f, cz),
                WallSize(thick, sill, depth, yaw), wallMat);
            // верхний пояс над окнами
            float topH = wallH - (sill + winH);
            Box(parent, prefix + "_Header", new Vector3(x, sill + winH + topH * 0.5f, cz),
                WallSize(thick, topH, depth, yaw), wallMat);

            // вертикальные простенки между/по краям окон
            float zMin = cz - halfD;
            float zMax = cz + halfD;
            var cuts = new System.Collections.Generic.List<float> { zMin };
            foreach (var wz in winZ)
            {
                cuts.Add(wz - winW * 0.5f);
                cuts.Add(wz + winW * 0.5f);
            }
            cuts.Add(zMax);
            cuts.Sort();

            for (int i = 0; i < cuts.Count - 1; i += 2)
            {
                float a = cuts[i];
                float b = cuts[i + 1];
                float seg = b - a;
                if (seg < 0.08f) continue;
                float mid = (a + b) * 0.5f;
                Box(parent, $"{prefix}_Pier_{i}", new Vector3(x, sill + winH * 0.5f, mid),
                    WallSize(thick, winH, seg, yaw), wallMat);
            }

            // окна: рама + вид на город (плоскость чуть снаружи)
            float outSign = yaw > 0f ? 1f : -1f;
            for (int i = 0; i < winZ.Length; i++)
            {
                float wz = winZ[i];
                float wy = sill + winH * 0.5f;
                // рама
                float f = 0.08f;
                Box(parent, $"{prefix}_WinFrame_T{i}", new Vector3(x, sill + winH - f * 0.5f, wz),
                    WallSize(thick * 1.15f, f, winW + f * 2f, yaw), frameMat);
                Box(parent, $"{prefix}_WinFrame_B{i}", new Vector3(x, sill + f * 0.5f, wz),
                    WallSize(thick * 1.15f, f, winW + f * 2f, yaw), frameMat);
                Box(parent, $"{prefix}_WinFrame_L{i}", new Vector3(x, wy, wz - winW * 0.5f),
                    WallSize(thick * 1.15f, winH, f, yaw), frameMat);
                Box(parent, $"{prefix}_WinFrame_R{i}", new Vector3(x, wy, wz + winW * 0.5f),
                    WallSize(thick * 1.15f, winH, f, yaw), frameMat);
                // переплёт крест
                Box(parent, $"{prefix}_WinMullion_V{i}", new Vector3(x, wy, wz),
                    WallSize(thick * 1.05f, winH - f, 0.06f, yaw), frameMat);
                Box(parent, $"{prefix}_WinMullion_H{i}", new Vector3(x, wy, wz),
                    WallSize(thick * 1.05f, 0.06f, winW - f, yaw), frameMat);

                // вид за окном
                var view = GameObject.CreatePrimitive(PrimitiveType.Quad);
                view.name = $"{prefix}_CityView_{i}";
                view.transform.SetParent(parent, false);
                view.transform.position = new Vector3(x + outSign * (thick * 0.55f + 0.04f), wy, wz);
                view.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                view.transform.localScale = new Vector3(winW * 0.92f, winH * 0.92f, 1f);
                view.GetComponent<MeshRenderer>().sharedMaterial = cityMat;
                Object.DestroyImmediate(view.GetComponent<Collider>());
            }
        }

        static Vector3 WallSize(float thick, float h, float alongZ, float yaw)
        {
            // стены W/E: толщина по X, высота Y, длина по Z
            if (Mathf.Abs(Mathf.Abs(yaw) - 90f) < 1f)
                return new Vector3(thick, h, alongZ);
            return new Vector3(alongZ, h, thick);
        }

        static void PlaceCityBackdrop(Transform parent, float cx, float cz, float halfW, float halfD,
            Material cityMat, Material yardMat)
        {
            // большой цилиндр вокруг здания
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "AmbientBackdrop";
            cyl.transform.SetParent(parent, false);
            cyl.transform.position = new Vector3(cx, 4f, cz);
            cyl.transform.localScale = new Vector3(38f, 8f, 38f);
            var mr = cyl.GetComponent<MeshRenderer>();
            mr.sharedMaterial = cityMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            // инвертировать нормали цилиндра нельзя просто — крутим на 180 вокруг Y и смотрим изнутри:
            // URP Lit снаружи — ставим камеру внутри, нужен double-sided / Unlit already on cityMat
            cyl.transform.localScale = new Vector3(-38f, 8f, 38f); // зеркало → нормали внутрь

            // «двор» за южной дверью — тёплый двор тандыра
            var yard = GameObject.CreatePrimitive(PrimitiveType.Quad);
            yard.name = "Door_YardView";
            yard.transform.SetParent(parent, false);
            yard.transform.position = new Vector3(cx, 1.6f, cz - halfD - 1.2f);
            yard.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            yard.transform.localScale = new Vector3(8f, 3.4f, 1f);
            yard.GetComponent<MeshRenderer>().sharedMaterial = yardMat;
            Object.DestroyImmediate(yard.GetComponent<Collider>());
        }

        static void SealCamera()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (cam.GetComponentInParent<OlamDesktopExplorer>() == null
                    && cam.name != "Main Camera" && !cam.CompareTag("MainCamera"))
                    continue;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.48f, 0.38f);
            }
            RenderSettings.skybox = null;
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void PutWall(Transform parent, string prefab, Vector3 pos, float yaw, Vector3 scale)
        {
            var asset = LoadPrefab(prefab);
            if (asset == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale;
        }

        static void InteriorLight()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.64f, 0.52f);
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.52f, 0.44f);

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type != LightType.Directional) continue;
                light.color = new Color(1f, 0.93f, 0.82f);
                light.intensity = 0.75f;
                light.shadows = LightShadows.None;
                light.transform.rotation = Quaternion.Euler(38f, -20f, 0f);
            }
        }

        static void FixExplorer(Vector3 pos)
        {
            var ex = GameObject.Find("OLAM_Explorer");
            if (ex == null) return;
            ex.transform.SetPositionAndRotation(pos, Quaternion.identity);
            var look = ex.transform.Find("Look");
            if (look != null) look.localPosition = new Vector3(0f, 1.6f, 0f);
            if (ex.GetComponent<OlamDesktopExplorer>() == null)
                ex.AddComponent<OlamDesktopExplorer>();
            var cam = ex.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.48f, 0.38f);
            }
        }

        static void EnsureWalkFloor(float cx, float cz, float halfW, float halfD)
        {
            var walk = GameObject.Find("OLAM_WalkFloor");
            if (walk == null)
            {
                walk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                walk.name = "OLAM_WalkFloor";
            }
            walk.transform.position = new Vector3(cx, -0.5f, cz);
            walk.transform.localScale = new Vector3(halfW * 2f + 4f, 1f, halfD * 2f + 4f);
            var mr = walk.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        static Material TexturedOrFlat(string name, string phName, Color tint, float tiling)
        {
            var ph = LoadPh(phName);
            if (ph != null)
            {
                var path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(ph) { name = name };
                    AssetDatabase.CreateAsset(m, path);
                }
                else
                {
                    m.shader = ph.shader;
                    if (ph.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", ph.GetTexture("_BaseMap"));
                }
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_Smoothness", 0.08f);
                m.SetFloat("_Metallic", 0f);
                if (m.HasProperty("_BaseMap"))
                    m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                EditorUtility.SetDirty(m);
                return m;
            }
            return Flat(name, tint);
        }

        static Material BackdropMat(string name, string texPath)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Flat(string name, Color c)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material LoadPh(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/OLAM/Environment/Materials/PolyHaven/{name}.mat");

        static GameObject LoadPrefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}{name}.prefab");

        static void DestroyGo(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        static void HideRenderer(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }

        static void HideAllNamed(string name)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null || t.name != name) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            }
        }
    }
}
#endif
