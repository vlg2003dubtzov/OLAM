#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
using Olam.Core;
using Olam.UI;

namespace Olam.EditorTools
{
    /// <summary>
    /// Атмосфера + без белого текста в воздухе + WASD/мышь 360°.
    /// Меню: OLAM → Immersion → Upgrade Spaces (text + walk + dome covers).
    /// </summary>
    public static class OlamImmersionUpgrade
    {
        static readonly string[] WalkScenes =
        {
            "Assets/OLAM/Scenes/NatureDome.unity",
            "Assets/OLAM/Scenes/Biome_Desert.unity",
            "Assets/OLAM/Scenes/Biome_Adyr.unity",
            "Assets/OLAM/Scenes/Biome_Mountains.unity",
            "Assets/OLAM/Scenes/Biome_Tugai.unity",
            "Assets/OLAM/Scenes/ChatkalNightTrail.unity",
            "Assets/OLAM/Scenes/Tandoor.unity",
            "Assets/OLAM/Scenes/ToprakKala.unity",
        };

        [MenuItem("OLAM/Immersion/Upgrade Spaces (walk + kill float text + dome)")]
        public static void UpgradeAll()
        {
            EnsureBiomeSpaceInfos();
            int scenes = 0;
            foreach (var path in WalkScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                KillFloatingTextHard();
                HidePortalPrimitiveMeshes();
                StyleOrHidePortalLabels(scene.name);
                EnsureWalkFloor();
                InstallExplorer();
                EnsureGuideVoice();
                ApplyAtmosphere(scene.name);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                scenes++;
            }

            // купол: переодеть арки с обложками биомов
            OlamSceneDressing.DressAll(); // хаб+купол+биомы — OLAM_Dressing пересоздаётся
            // после Dress снова убрать текст и поставить explorer (Dress сносит только OLAM_Dressing)
            foreach (var path in WalkScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                KillFloatingTextHard();
                HidePortalPrimitiveMeshes();
                StyleOrHidePortalLabels(scene.name);
                InstallExplorer();
                EnsureGuideVoice();
                ApplyAtmosphere(scene.name);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"OLAM Immersion: upgraded {scenes} scenes + DressAll. WASD/мышь, без белого TMP в воздухе.");
        }

        [MenuItem("OLAM/Immersion/Install Walker In Open Scene")]
        public static void InstallWalkerOpen()
        {
            KillFloatingTextHard();
            InstallExplorer();
            EnsureGuideVoice();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("OLAM/Immersion/Apply Atmosphere + Guide (no Dress)")]
        public static void ApplyAtmosphereAll()
        {
            int n = 0;
            foreach (var path in WalkScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                EnsureWalkFloor();
                InstallExplorer();
                EnsureGuideVoice();
                ApplyAtmosphere(scene.name);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"OLAM Immersion: atmosphere+guide on {n} scenes (без DressAll).");
        }

        /// <summary>Публичная обёртка для DressDome — карточки биомов с Ambient-обложками.</summary>
        public static void EnsureBiomeSpaceInfosPublic() => EnsureBiomeSpaceInfos();

        static void EnsureBiomeSpaceInfos()
        {
            Directory.CreateDirectory("Assets/OLAM/UI/Spaces");
            MakeSpace("Space_Biome_Desert", "Biome_Desert",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_Desert.jpg",
                new LText("Пустыня", "Cho‘l", "Desert"),
                new LText("Кызылкум", "Qizilqum", "Kyzylkum"),
                new LText("Кто держит пески живыми?", "Quemlar qumni tirik tutadi?", "What keeps the sands alive?"));
            MakeSpace("Space_Biome_Adyr", "Biome_Adyr",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_Adyr.jpg",
                new LText("Адыры", "Adirlar", "Adyrs"),
                new LText("Весенние предгорья", "Bahorgi adirlar", "Spring foothills"),
                new LText("Почему тюльпаны всходят именно здесь?", "Nega lolar aynan shu yerda unadi?", "Why do tulips bloom here?"));
            MakeSpace("Space_Biome_Mountains", "Biome_Mountains",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_Mountains.jpg",
                new LText("Горы", "Tog‘lar", "Mountains"),
                new LText("Пояс арчи", "Archa mintaqasi", "Juniper belt"),
                new LText("Чем горный сад отличается от сада в долине?", "Tog‘ bog‘i vodiy bog‘idan nimasi bilan farq qiladi?", "How is a mountain orchard different?"));
            MakeSpace("Space_Biome_Tugai", "Biome_Tugai",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_Tugai.jpg",
                new LText("Тугаи", "Tugay", "Tugai"),
                new LText("Пойма Амударьи", "Amudaryo qayiri", "Amu Darya floodplain"),
                new LText("Кто прячется в тугаях?", "Tugayda kim yashirinadi?", "Who hides in the tugai?"));
            MakeSpace("Space_Chatkal", "ChatkalNightTrail",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_ChatkalNight.jpg",
                new LText("Чаткал · ночь", "Chotqol · tun", "Chatkal · night"),
                new LText("Тропа ирбиса", "Irbus izi", "Irbis trail"),
                new LText("Как найти ирбиса по следу?", "Irbusni izidan qanday topamiz?", "How do we find an irbis by its track?"));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void MakeSpace(string assetName, string sceneName, string coverPath,
            LText title, LText kicker, LText question)
        {
            var path = $"Assets/OLAM/UI/Spaces/{assetName}.asset";
            var info = AssetDatabase.LoadAssetAtPath<SpaceInfo>(path);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<SpaceInfo>();
                AssetDatabase.CreateAsset(info, path);
            }
            info.sceneName = sceneName;
            info.title = title;
            info.kicker = kicker;
            info.question = question;
            info.focus = new Vector2(0.5f, 0.42f);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(coverPath);
            if (tex == null)
            {
                // fallback covers
                var alt = coverPath.Replace("Ambient_", "Cover_").Replace("Concepts/", "");
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(alt)
                      ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OLAM/UI/Covers/Cover_Nature.jpg");
            }
            info.cover = tex;
            EditorUtility.SetDirty(info);
        }

        static void KillFloatingTextHard()
        {
            foreach (var name in new[] { "LearningTip", "DomeTitle", "Tip", "CategoryPad", "HubTitle" })
            {
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                {
                    if (t == null || t.name != name) continue;
                    Object.DestroyImmediate(t.gameObject);
                }
            }

            // сырые «?» Hint
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null || t.name != "Hint") continue;
                var canvas = t.GetComponent<Canvas>();
                if (canvas != null && canvas.renderMode == RenderMode.WorldSpace)
                    Object.DestroyImmediate(t.gameObject);
            }

            var nb = Object.FindFirstObjectByType<FieldNotebook>(FindObjectsInactive.Include);
            if (nb != null)
            {
                foreach (var c in nb.GetComponentsInChildren<Canvas>(true))
                {
                    if (c.renderMode != RenderMode.WorldSpace) continue;
                    c.enabled = false;
                    if (c.gameObject != nb.gameObject) c.gameObject.SetActive(false);
                }
            }
        }

        static void HidePortalPrimitiveMeshes()
        {
            foreach (var portal in Object.FindObjectsByType<ScenePortal>(FindObjectsInactive.Include))
            {
                if (portal.TryGetComponent<MeshRenderer>(out var mr))
                    mr.enabled = false;
                // капсула-ребёнок
                foreach (var r in portal.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.transform.name.StartsWith("Arch_")) continue;
                    if (r.transform.parent != null && r.transform.parent.name.StartsWith("Arch_")) continue;
                    if (r.GetComponentInParent<ScenePortal>() == portal && r.gameObject.name != "Panel")
                    {
                        // не трогаем арку OLAM_Dressing
                        if (r.transform.root.name == "OLAM_Dressing") continue;
                        if (r.transform.IsChildOf(portal.transform))
                            r.enabled = false;
                    }
                }
            }
        }

        /// <summary>
        /// В куполе/биомах белые Label в воздухе — гасим.
        /// В хабе плашки меню сами рисуют названия; Label можно оставить тихим.
        /// </summary>
        static void StyleOrHidePortalLabels(string sceneName)
        {
            // Хаб и купол природы — подписи на пештаках. В биомах Label убираем (раздувается).
            bool keep = sceneName == "OlamHub" || sceneName == "NatureDome";
            foreach (var portal in Object.FindObjectsByType<ScenePortal>(FindObjectsInactive.Include))
            {
                var label = portal.transform.Find("Label");
                if (label == null) continue;
                if (!keep)
                {
                    Object.DestroyImmediate(label.gameObject);
                    continue;
                }
                var tmp = label.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null)
                {
                    tmp.color = OlamUiKit.Parchment;
                    tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    tmp.overflowMode = TextOverflowModes.Ellipsis;
                }
            }
        }

        static void EnsureGuideVoice()
        {
            var systems = GameObject.Find("OLAM_Systems");
            if (systems == null) systems = new GameObject("OLAM_Systems");
            if (systems.GetComponent<OlamGuideVoice>() == null)
                systems.AddComponent<OlamGuideVoice>();
            if (systems.GetComponent<Localization>() == null)
                systems.AddComponent<Localization>();
            if (systems.GetComponent<OlamAmbientMusic>() == null)
                systems.AddComponent<OlamAmbientMusic>();
        }

        /// <summary>Толстый невидимый пол — тонкий Plane/Relief MeshCollider CharacterController прошивает.</summary>
        static void EnsureWalkFloor()
        {
            var existing = GameObject.Find("OLAM_WalkFloor");
            if (existing == null)
            {
                existing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                existing.name = "OLAM_WalkFloor";
            }
            // толстый «поддон»: верх ≈ y=0, низ −3 м — ловит туннель через Relief, SnapToGround потом поднимает на меш
            existing.transform.position = new Vector3(0f, -1.5f, 0f);
            existing.transform.localScale = new Vector3(200f, 3f, 200f);
            var r = existing.GetComponent<MeshRenderer>();
            if (r != null) r.enabled = false;
            if (existing.GetComponent<BoxCollider>() == null)
                existing.AddComponent<BoxCollider>();
            var box = existing.GetComponent<BoxCollider>();
            box.isTrigger = false;
            box.enabled = true;

            // Ground-плоскость Unity (нулевая толщина) — оставляем как запасной коллайдер
            var ground = GameObject.Find("Ground");
            if (ground != null && ground.TryGetComponent<MeshCollider>(out var gmc))
                gmc.enabled = true;

            // Relief: убедиться, что MeshCollider включён (иначе только WalkFloor под изнанкой)
            var relief = GameObject.Find("Relief");
            if (relief != null && relief.TryGetComponent<MeshCollider>(out var rmc))
            {
                rmc.enabled = true;
                rmc.convex = false;
            }

            // Dome_Platform: CapsuleCollider → Box
            var dome = GameObject.Find("Dome_Platform");
            if (dome != null)
            {
                var cap = dome.GetComponent<CapsuleCollider>();
                if (cap != null) Object.DestroyImmediate(cap);
                if (dome.GetComponent<BoxCollider>() == null)
                    dome.AddComponent<BoxCollider>();
            }
        }

        static void InstallExplorer()
        {
            var existing = GameObject.Find("OLAM_Explorer");
            Camera oldCam = Camera.main;
            Vector3 pos = oldCam != null ? oldCam.transform.position : new Vector3(0f, 1.7f, -4f);
            Quaternion rot = oldCam != null ? Quaternion.Euler(0f, oldCam.transform.eulerAngles.y, 0f) : Quaternion.identity;
            // искать пол под спавном — игнор CharacterController самого игрока
            var probe = new Vector3(pos.x, 25f, pos.z);
            var hits = Physics.RaycastAll(probe, Vector3.down, 50f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            bool grounded = false;
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.GetComponentInParent<OlamDesktopExplorer>() != null) continue;
                if (hit.collider.GetComponent<CharacterController>() != null) continue;
                if (hit.collider.name.Contains("AmbientBackdrop")) continue;
                pos = new Vector3(pos.x, hit.point.y + 0.02f, pos.z);
                grounded = true;
                break;
            }
            if (!grounded) pos.y = 0.05f;

            if (existing == null)
            {
                existing = new GameObject("OLAM_Explorer");
                existing.tag = "Player";
            }
            existing.transform.SetPositionAndRotation(pos, rot);

            var cc = existing.GetComponent<CharacterController>();
            if (cc == null) cc = existing.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;

            Transform look = existing.transform.Find("Look");
            Camera cam;
            if (look == null)
            {
                var lookGo = new GameObject("Look");
                lookGo.transform.SetParent(existing.transform, false);
                lookGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                look = lookGo.transform;
                cam = lookGo.AddComponent<Camera>();
                lookGo.AddComponent<AudioListener>();
                lookGo.tag = "MainCamera";
            }
            else
            {
                cam = look.GetComponent<Camera>() ?? look.gameObject.AddComponent<Camera>();
                look.gameObject.tag = "MainCamera";
                if (look.GetComponent<AudioListener>() == null)
                    look.gameObject.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 65f;

            var explorer = existing.GetComponent<OlamDesktopExplorer>() ?? existing.AddComponent<OlamDesktopExplorer>();
            var so = new SerializedObject(explorer);
            so.FindProperty("look").objectReferenceValue = look;
            so.ApplyModifiedPropertiesWithoutUndo();

            // старую Main Camera гасим, чтобы не было двух AudioListener
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (c == cam) continue;
                if (c.GetComponentInParent<OlamDesktopExplorer>() != null) continue;
                // XR / Cinemachine оставляем, но для desktop scene stubs — выкл
                if (c.CompareTag("MainCamera") || c.name.Contains("Main Camera") || c.name == "Camera")
                {
                    c.enabled = false;
                    c.tag = "Untagged";
                    var al = c.GetComponent<AudioListener>();
                    if (al != null) al.enabled = false;
                }
            }
        }

        static void ApplyAtmosphere(string sceneName)
        {
            // лёгкий туман и ambient по биому
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            switch (sceneName)
            {
                case "Biome_Desert":
                    RenderSettings.fogColor = new Color(0.85f, 0.72f, 0.45f);
                    RenderSettings.fogDensity = 0.012f;
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.ambientLight = new Color(0.75f, 0.62f, 0.42f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_Desert.jpg");
                    break;
                case "Biome_Adyr":
                    RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.88f);
                    RenderSettings.fogDensity = 0.008f;
                    RenderSettings.ambientLight = new Color(0.7f, 0.78f, 0.72f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_Adyr.jpg");
                    break;
                case "Biome_Mountains":
                    RenderSettings.fogColor = new Color(0.7f, 0.78f, 0.88f);
                    RenderSettings.fogDensity = 0.01f;
                    RenderSettings.ambientLight = new Color(0.65f, 0.72f, 0.8f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_Mountains.jpg");
                    break;
                case "Biome_Tugai":
                    RenderSettings.fogColor = new Color(0.55f, 0.7f, 0.62f);
                    RenderSettings.fogDensity = 0.014f;
                    RenderSettings.ambientLight = new Color(0.5f, 0.65f, 0.55f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_Tugai.jpg");
                    break;
                case "ChatkalNightTrail":
                    RenderSettings.fogColor = new Color(0.08f, 0.12f, 0.22f);
                    RenderSettings.fogDensity = 0.02f;
                    RenderSettings.ambientLight = new Color(0.12f, 0.16f, 0.28f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_ChatkalNight.jpg");
                    break;
                case "NatureDome":
                    RenderSettings.fogColor = new Color(0.55f, 0.72f, 0.82f);
                    RenderSettings.fogDensity = 0.006f;
                    RenderSettings.ambientLight = new Color(0.6f, 0.72f, 0.78f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_NatureDome.jpg");
                    break;
                case "ToprakKala":
                    RenderSettings.fogColor = new Color(0.82f, 0.7f, 0.48f);
                    RenderSettings.fogDensity = 0.01f;
                    RenderSettings.ambientLight = new Color(0.72f, 0.6f, 0.42f);
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_ToprakKala.jpg");
                    break;
                case "Tandoor":
                    RenderSettings.fogColor = new Color(0.55f, 0.45f, 0.35f);
                    RenderSettings.fogDensity = 0.015f;
                    PlaceBackdrop("Assets/OLAM/UI/Covers/Concepts/Ambient_Tandoor.jpg");
                    break;
                default:
                    RenderSettings.fog = false;
                    break;
            }
        }

        /// <summary>Крупный фон-цилиндр из ambient-концепта — атмосфера без полной перестройки мешей.</summary>
        static void PlaceBackdrop(string texturePath)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) return;
            var root = GameObject.Find("OLAM_Dressing")?.transform;
            if (root == null)
            {
                var goRoot = new GameObject("OLAM_Dressing");
                root = goRoot.transform;
            }
            var old = root.Find("AmbientBackdrop");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "AmbientBackdrop";
            cyl.transform.SetParent(root, false);
            cyl.transform.localPosition = new Vector3(0f, 8f, 0f);
            cyl.transform.localScale = new Vector3(48f, 10f, 48f);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", tex);
            mat.doubleSidedGI = true;
            // вывернуть нормали — смотрим изнутри: scale X negative
            cyl.transform.localScale = new Vector3(-48f, 10f, 48f);
            cyl.GetComponent<MeshRenderer>().sharedMaterial = mat;
            // сохранить материал
            var matDir = "Assets/OLAM/Materials/Ambient";
            Directory.CreateDirectory(matDir);
            var matPath = $"{matDir}/Mat_Backdrop_{Path.GetFileNameWithoutExtension(texturePath)}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, matPath);
                cyl.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }
            else
            {
                existing.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(existing);
                cyl.GetComponent<MeshRenderer>().sharedMaterial = existing;
                Object.DestroyImmediate(mat);
            }
        }
    }
}
#endif
