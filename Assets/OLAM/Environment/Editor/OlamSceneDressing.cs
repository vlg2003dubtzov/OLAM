#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Olam.Core;
using Olam.Nature;
using Olam.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Olam.EditorTools
{
    /// <summary>
    /// Меню: OLAM → Environment → Dress Scenes / Capture Previews.
    /// Окружение и модели Rodin поверх заготовок сцен: рельеф с землёй своего биома, трава, камни,
    /// туман, модели вместо капсул-заглушек. Всё добавленное лежит под корнем OLAM_Dressing и при
    /// каждом запуске пересоздаётся; заглушки остаются со сканером и карточкой, у них только
    /// выключается отрисовка. Сцены открываются добавочно и закрываются после сохранения —
    /// открытую в редакторе сцену и её несохранённые правки не трогает.
    /// После пересборки сцен сборщиками (Build Nature Dome …) запустить Dress Scenes ещё раз.
    /// </summary>
    public static partial class OlamSceneDressing
    {
        const string Prefabs = "Assets/OLAM/Models/Rodin/Prefabs/";
        const string Env = "Assets/OLAM/Environment";
        const string RootName = "OLAM_Dressing";
        // не в Temp: Unity стирает Temp при выходе, а снимки из запуска без окна нужны и после него
        internal const string CaptureDir = "Logs/OLAM_Captures";

        static readonly string[] Scenes =
            { "OlamHub", "NatureDome", "Biome_Desert", "Biome_Adyr", "Biome_Mountains", "Biome_Tugai", "ChatkalNightTrail" };

        struct Relief
        {
            public float flat, size, height, freq, ringStart, ringHeight, riverZ, riverWidth;
            public bool dunes;
            public int seed, res;
        }

        static Mesh[] rocks;
        static readonly Dictionary<string, (Mesh frame, Mesh panel)> arches = new();

        [MenuItem("OLAM/Environment/Dress Scenes")]
        public static void DressAll()
        {
            EnsureFolder("Assets/OLAM", "Environment");
            EnsureFolder(Env, "Meshes");
            EnsureFolder(Env, "Materials");
            rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };

            InScene("Biome_Desert", true, DressDesert);
            InScene("Biome_Adyr", true, DressAdyr);
            InScene("Biome_Mountains", true, DressMountains);
            InScene("Biome_Tugai", true, DressTugai);
            InScene("ChatkalNightTrail", true, DressChatkal);
            InScene("NatureDome", true, DressDome);
            InScene("OlamHub", true, DressHub);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Environment: хаб, купол, биомы и тропа Чаткала оформлены");
        }

        [MenuItem("OLAM/Environment/Capture Previews")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(CaptureDir);
            foreach (var name in Scenes)
                InScene(name, false, scene => Capture(scene, name));
            Debug.Log($"OLAM Environment: снимки сцен → {CaptureDir}");
        }

        /// <summary>Барс, каким его выпустит спавнер в конце следов (в редакторе спавнер не срабатывает): вид камеры и вблизи.</summary>
        [MenuItem("OLAM/Environment/Capture Leopard Spawn")]
        public static void CaptureLeopardSpawn()
        {
            Directory.CreateDirectory(CaptureDir);
            InScene("ChatkalNightTrail", false, scene =>
            {
                AnimalSpawner spawner = null;
                foreach (var g in scene.GetRootGameObjects())
                    if (spawner == null) spawner = g.GetComponentInChildren<AnimalSpawner>(true);
                var cam = FindCamera(scene);
                if (spawner == null || cam == null) return;
                var so = new SerializedObject(spawner);
                var prefab = so.FindProperty("animalPrefab").objectReferenceValue as GameObject;
                var point = so.FindProperty("spawnPoint").objectReferenceValue as Transform;
                if (prefab == null || point == null) return;
                var leopard = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                leopard.transform.SetPositionAndRotation(point.position, point.rotation);
                var close = new GameObject("CaptureClose").AddComponent<Camera>();
                var hidden = HideOtherScenes(scene);
                try
                {
                    PrepareCapture(scene);
                    Shoot(cam, $"{CaptureDir}/leopard_spawn_view.png");
                    close.CopyFrom(cam);
                    close.transform.position = point.position + point.forward * 2.6f + point.right * 0.8f + Vector3.up;
                    close.transform.LookAt(point.position + Vector3.up * 0.4f);
                    Shoot(close, $"{CaptureDir}/leopard_spawn_close.png");
                }
                finally
                {
                    Object.DestroyImmediate(close.gameObject);
                    Object.DestroyImmediate(leopard);
                    foreach (var g in hidden) g.SetActive(true);
                }
            });
            Debug.Log($"OLAM Environment: барс у спавнера → {CaptureDir}/leopard_spawn_*.png");
        }

        // ---------- сцены ----------

        static void DressDesert(Scene scene)
        {
            var root = NewRoot(scene);
            // почти плоский пол: дюны height=3.5 давали «летающих» варана/саксаул в ложбинах
            var relief = new Relief { flat = 90f, size = 150f, height = 0.08f, freq = 0.03f, dunes = false, seed = 1, res = 80 };
            Ground(scene, root, "Biome_Desert", relief, Load<Material>("Assets/OLAM/Materials/Mat_DesertSand.mat"));
            Atmosphere(new Color(0.87f, 0.79f, 0.63f), new Color(0.62f, 0.56f, 0.47f), 25f, 110f);
            var rng = new System.Random(11);
            Scatter(scene, root, relief, rng, "saxaul_black_large", 3, 16f, 40f, 0.85f, 1.1f);
            Scatter(scene, root, relief, rng, "saxaul_black_small", 5, 8f, 30f, 0.7f, 1.2f);
            Rocks(root, relief, rng, 8, 8f, 35f, 0.4f, 1.4f);

            // спавн ~(0,−10): растения впереди, ящерицы по бокам (не у двери портала)
            PlaceScan(scene, "Scan_saxaul_black", new Vector3(-2.0f, 0.02f, 2.5f));
            PlaceScan(scene, "Scan_juzgun", new Vector3(3.2f, 0.02f, 4.0f));
            PlaceScan(scene, "Scan_desert_monitor", new Vector3(-5.5f, 0.02f, -7.0f));
            PlaceScan(scene, "Scan_toadhead_agama", new Vector3(5.8f, 0.02f, -8.0f));
            PlaceScan(scene, "Scan_cistanche", new Vector3(-5.0f, 0.02f, 11.0f));

            Swap(Find(scene, "Scan_saxaul_black"), ("saxaul_black_small", Vector3.zero, 30f));
            Swap(Find(scene, "Scan_juzgun"), ("juzgun_main", Vector3.zero, 20f));
            SwapScaled(Find(scene, "Scan_desert_monitor"), 1.35f, ("desert_monitor_main", Vector3.zero, 150f));
            SwapScaled(Find(scene, "Scan_toadhead_agama"), 2.0f, ("toadhead_agama_main", Vector3.zero, 90f));
            HidePrimitive(Find(scene, "Scan_cistanche"));
            SnapBiomePropsToFloor(scene);
            EnsureScanHitboxes(scene);
            HideAllBeacons(scene);
            HideFilterWorldLabels(scene);
            DestroyFilterCubes(scene);

            var covers = OlamMenuUiBuilder.EnsureSpaces();
            ArchPortals(scene, root, covers);
            ForceArchMissedPortals(scene, root, covers);
        }

        /// <summary>Scan_*/Plant_*/Tree_*/декор — низ меша на землю (pivot Rodin часто в центре → «летают»).</summary>
        static void SnapBiomePropsToFloor(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.name == "RodinModel") continue;
                var n = t.name;
                if (n == "Look" || n == "OLAM_Explorer" || n == "OLAM_WalkFloor") continue;
                if (t.GetComponentInParent<OlamDesktopExplorer>() != null) continue;

                bool rootScan = (n.StartsWith("Scan_") || n.StartsWith("Plant_")) && t.parent == null;
                bool treePiece = n.StartsWith("Tree_");
                bool decorChild = t.parent != null && (t.parent.name.StartsWith("Decor_") || t.parent.name.StartsWith("Rocks")
                                                       || t.parent.name.StartsWith("Clump_")
                                                       || t.parent.name == RootName
                                                       || t.parent.name.Contains("Hub")
                                                       || t.parent.name.Contains("Courtyard")
                                                       || t.parent.name.Contains("Yard"));
                if (!rootScan && !treePiece && !decorChild) continue;
                if (t.parent != null && t.parent.name == "RodinModel") continue;

                // Mountains — холмы ок; Tugai теперь почти плоский (не доверять «высоким» хитам)
                SnapBottomToGround(t, allowTallRelief: scene.name.Contains("Mountains") || scene.name.Contains("Chatkal"));
            }

            EnsureExplorerEyeHeight(scene);
            var floor = Find(scene, "OLAM_WalkFloor");
            if (floor != null)
            {
                floor.transform.position = new Vector3(0f, -1.5f, 0f);
                floor.transform.localScale = new Vector3(200f, 3f, 200f);
            }
        }

        /// <summary>Опустить объект так, чтобы bounds.min.y сел на рельеф (+skin).</summary>
        static void SnapBottomToGround(Transform t, bool allowTallRelief = false, float skin = 0.02f)
        {
            if (t == null) return;
            var p = t.position;
            var grounded = OnGround(new Vector3(p.x, Mathf.Max(p.y, 2f), p.z));
            if (!allowTallRelief && (grounded.y > 0.45f || grounded.y < -0.35f))
                grounded = new Vector3(p.x, 0.02f, p.z);

            // сначала на луч, потом поправка на низ меша (копыта / корневая шейка)
            t.position = new Vector3(p.x, grounded.y, p.z);
            Physics.SyncTransforms();
            float minY = float.PositiveInfinity;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                if (r is ParticleSystemRenderer) continue;
                var rn = r.gameObject.name;
                if (rn.Contains("Beacon") || rn.Contains("Reticle")) continue;
                minY = Mathf.Min(minY, r.bounds.min.y);
            }
            if (float.IsPositiveInfinity(minY))
            {
                t.position = new Vector3(p.x, grounded.y + skin, p.z);
                return;
            }
            t.position += Vector3.up * (grounded.y + skin - minY);
        }

        /// <summary>Ноги на полу, камера Look на ~1.6 м (рост человека).</summary>
        static void EnsureExplorerEyeHeight(Scene scene)
        {
            var ex = Find(scene, "OLAM_Explorer");
            if (ex == null) return;
            var p = ex.transform.position;
            ex.transform.position = new Vector3(p.x, 0.08f, p.z);

            var look = ex.transform.Find("Look");
            if (look == null)
            {
                var cam = ex.GetComponentInChildren<Camera>(true);
                if (cam != null) look = cam.transform;
            }
            if (look != null)
                look.localPosition = new Vector3(0f, 1.6f, 0f);

            if (ex.TryGetComponent<CharacterController>(out var cc))
            {
                cc.height = 1.8f;
                cc.radius = 0.35f;
                cc.center = new Vector3(0f, 0.9f, 0f);
            }
        }

        [MenuItem("OLAM/Nature/Fix Explorer Eye Height (Desert+Adyr)")]
        public static void FixExplorerEyeHeightMenu()
        {
            InScene("Biome_Desert", true, EnsureExplorerEyeHeight);
            InScene("Biome_Adyr", true, EnsureExplorerEyeHeight);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: камера Look → y=1.6 (рост человека) в Desert и Adyr.");
        }

        static void PlaceScan(Scene scene, string name, Vector3 worldPos)
        {
            var go = Find(scene, name);
            if (go == null) return;
            go.transform.position = worldPos;
        }

        static void HidePrimitive(GameObject go)
        {
            if (go == null) return;
            foreach (var r in go.GetComponents<MeshRenderer>()) r.enabled = false;
            var beacon = go.transform.Find("Beacon");
            if (beacon != null) Object.DestroyImmediate(beacon.gameObject);
        }

        /// <summary>Крупный BoxCollider на Scan_* — капсула у земли часто уходит под рельеф, F/клик мимо.</summary>
        static void EnsureScanHitboxes(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
            foreach (var scan in g.GetComponentsInChildren<ScannableOrganism>(true))
            {
                if (scan == null) continue;
                // корень Scan_* = 1: иначе BoxCollider сжимается вместе со старой капсулой-заглушкой
                scan.transform.localScale = Vector3.one;
                foreach (var c in scan.GetComponents<Collider>())
                {
                    if (c is CapsuleCollider or SphereCollider)
                        Object.DestroyImmediate(c);
                }
                if (!scan.TryGetComponent<BoxCollider>(out var box))
                    box = scan.gameObject.AddComponent<BoxCollider>();
                box.enabled = true;
                box.isTrigger = false;
                string n = scan.gameObject.name;
                // бухарский олень: крупный силуэт (длина ~2 м) — hitbox вдоль Z
                if (n.IndexOf("bukhara_deer", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("deer", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    box.center = new Vector3(0f, 1.15f, 0.2f);
                    box.size = new Vector3(2.4f, 2.5f, 3.2f);
                }
                else
                {
                    // локальный масштаб Scan часто ~1; центр выше пола
                    box.center = new Vector3(0f, 0.9f, 0f);
                    box.size = new Vector3(1.8f, 2.0f, 1.8f);
                }
            }
        }

        static void HideAllBeacons(Scene scene)
        {
            var kill = new List<GameObject>();
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                if (t.name == "Beacon") kill.Add(t.gameObject);
            }
            foreach (var go in kill)
                if (go != null) Object.DestroyImmediate(go);
        }

        static void HideFilterWorldLabels(Scene scene)
        {
            var kill = new List<GameObject>();
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || !t.name.StartsWith("Filter_")) continue;
                foreach (var c in t.GetComponentsInChildren<Canvas>(true))
                {
                    if (c != null && c.renderMode == RenderMode.WorldSpace)
                        kill.Add(c.gameObject);
                }
            }
            foreach (var go in kill)
                if (go != null) Object.DestroyImmediate(go);
        }

        [MenuItem("OLAM/Nature/Upgrade Desert (spread + Rodin portal)")]
        public static void UpgradeDesertMenu()
        {
            if (rocks == null || rocks.Length == 0)
                rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };
            InScene("Biome_Desert", true, DressDesert);
            InScene("Biome_Desert", true, PatchMissionScanHint);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: Desert — F-scan hitboxes, Rodin models, no filter cubes.");
        }

        static void PatchMissionScanHint(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
            foreach (var panel in g.GetComponentsInChildren<Olam.UI.OlamMissionPanel>(true))
            {
                var so = new SerializedObject(panel);
                var hints = so.FindProperty("hints");
                if (hints == null) continue;
                for (int i = 0; i < hints.arraySize; i++)
                {
                    var h = hints.GetArrayElementAtIndex(i);
                    if (h.FindPropertyRelative("goalId").stringValue != "eco_scan") continue;
                    var t = h.FindPropertyRelative("text");
                    t.FindPropertyRelative("ru").stringValue = "Наведи на вид и нажми F — карточка и озвучка.";
                    t.FindPropertyRelative("uz").stringValue = "Turga qarab F bosing — kartochka va ovoz.";
                    t.FindPropertyRelative("en").stringValue = "Aim at a species and press F — card and voice.";
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void DressAdyr(Scene scene)
        {
            var root = NewRoot(scene);
            // было height=7 — холмы уводили тюльпаны/эремурус «в полёт» относительно ложбин
            var relief = new Relief { flat = 90f, size = 150f, height = 0.08f, freq = 0.03f, dunes = false, seed = 2, res = 80 };
            Ground(scene, root, "Biome_Adyr", relief,
                GroundMat("Mat_Env_AdyrGround", new Color(0.58f, 0.56f, 0.34f), new Color(0.40f, 0.38f, 0.22f), 5f));
            Atmosphere(new Color(0.72f, 0.80f, 0.82f), new Color(0.55f, 0.60f, 0.55f), 30f, 120f);
            var rng = new System.Random(22);
            Grass(root, rng, GrassMat("Mat_Env_GrassAdyr", new Color(0.24f, 0.52f, 0.14f), new Color(0.66f, 0.84f, 0.30f)),
                16, 11f, 220, 2.2f, new Vector2(0.18f, 0.40f));
            TulipClumps(scene, root, rng, 7, 3.5f, 10f);
            Rocks(root, relief, rng, 5, 10f, 30f, 0.4f, 1.2f);

            PlaceScan(scene, "Scan_tulip_greigii", new Vector3(-1.2f, 0.02f, 1.5f));
            PlaceScan(scene, "Scan_tulip_uzbekistanica", new Vector3(1.6f, 0.02f, 1.5f));
            PlaceScan(scene, "Scan_eremurus", new Vector3(0.2f, 0.02f, 1.5f));

            Swap(Find(scene, "Scan_tulip_greigii"), Tulips());
            Swap(Find(scene, "Scan_tulip_uzbekistanica"), ("tulip_uzbekistanica_main", Vector3.zero, 40f));
            Swap(Find(scene, "Scan_eremurus"), ("eremurus_pink_main", Vector3.zero, 15f));
            Scatter(scene, root, relief, rng, "eremurus_yellow_main", 4, 6f, 18f, 0.85f, 1.1f);
            SnapBiomePropsToFloor(scene);
            HideAllBeacons(scene);
            HideFilterWorldLabels(scene);
            DestroyFilterCubes(scene);
            EnsureScanHitboxes(scene);
            ArchPortals(scene, root);
        }

        /// <summary>Меню / batch: OLAM → Nature → Upgrade Adyr; -executeMethod Olam.EditorTools.OlamSceneDressing.UpgradeAdyrMenu</summary>
        [MenuItem("OLAM/Nature/Upgrade Adyr (no filter cubes)")]
        public static void UpgradeAdyrMenu()
        {
            if (rocks == null || rocks.Length == 0)
                rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };
            InScene("Biome_Adyr", true, DressAdyr);
            InScene("Biome_Adyr", true, PatchMissionScanHint);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: Adyr — плоский пол, растения на земле, без Filter-кубов.");
        }

        static void DressMountains(Scene scene)
        {
            var root = NewRoot(scene);
            var relief = new Relief { flat = 12f, size = 170f, height = 5f, freq = 0.04f, ringStart = 40f, ringHeight = 30f, seed = 3, res = 130 };
            Ground(scene, root, "Biome_Mountains", relief,
                GroundMat("Mat_Env_MountainGround", new Color(0.45f, 0.47f, 0.38f), new Color(0.28f, 0.29f, 0.24f), 3f));
            Atmosphere(new Color(0.70f, 0.76f, 0.82f), new Color(0.50f, 0.55f, 0.60f), 35f, 140f);
            var rng = new System.Random(33);
            Grass(root, rng, GrassMat("Mat_Env_GrassMountains", new Color(0.28f, 0.42f, 0.18f), new Color(0.50f, 0.60f, 0.28f)),
                14, 12f, 180, 2.2f, new Vector2(0.15f, 0.42f));
            Rocks(root, relief, rng, 16, 7f, 45f, 0.5f, 2.5f);
            Scatter(scene, root, relief, rng, "mossy_boulder_main", 5, 9f, 30f, 0.8f, 1.4f);
            Scatter(scene, root, relief, rng, "archa_juniper_young_main", 4, 12f, 22f, 0.7f, 1.1f);

            // виды разнесены: арча, яблоня, эфедра (раньше эфедры не было в сцене)
            EnsureScan(scene, "ephedra",
                LoadEntry("ephedra"), new Vector3(-8.5f, 0.02f, 6.5f));
            PlaceScan(scene, "Scan_archa_juniper", new Vector3(7.5f, 0.02f, 5.0f));
            PlaceScan(scene, "Scan_malus_sieversii", new Vector3(-2.0f, 0.02f, 10.5f));
            PlaceScan(scene, "Scan_ephedra", new Vector3(-8.5f, 0.02f, 6.5f));

            Swap(Find(scene, "Scan_archa_juniper"), ("archa_juniper_young_main", Vector3.zero, 25f));
            Swap(Find(scene, "Scan_malus_sieversii"), ("malus_sieversii_main", Vector3.zero, 0f));
            // модели эфедры пока нет — временный куст (камыш/джузгун), капсула спрятана
            Swap(Find(scene, "Scan_ephedra"), ("juzgun_main", Vector3.zero, 40f));

            HideAllBeacons(scene);
            HideFilterWorldLabels(scene);
            DestroyFilterCubes(scene);
            EnsureScanHitboxes(scene);

            var covers = OlamMenuUiBuilder.EnsureSpaces();
            ArchPortals(scene, root, covers);
            ForceArchMissedPortals(scene, root, covers);
        }

        static EncyclopediaEntry LoadEntry(string id)
        {
            return Load<EncyclopediaEntry>($"Assets/OLAM/ScriptableObjects/Nature/Entry_{id}.asset")
                   ?? Load<EncyclopediaEntry>($"Assets/OLAM/ScriptableObjects/Entry_{id}.asset");
        }

        /// <summary>Создаёт Scan_* с ScannableOrganism, если в биоме не было (как эфедра в горах).</summary>
        static void EnsureScan(Scene scene, string id, EncyclopediaEntry entry, Vector3 pos)
        {
            var name = "Scan_" + id;
            var existing = Find(scene, name);
            if (existing != null)
            {
                existing.transform.position = pos;
                return;
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.4f, 0.5f, 0.4f);
            go.GetComponent<MeshRenderer>().enabled = false;
            if (go.GetComponent<OlamInteractable>() == null) go.AddComponent<OlamInteractable>();
            var scan = go.GetComponent<ScannableOrganism>() ?? go.AddComponent<ScannableOrganism>();
            var so = new SerializedObject(scan);
            so.FindProperty("entry").objectReferenceValue = entry;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Убрать цветные кубы Filter_Trees/Herbs/Fauna из stub-сцен (не нужны в VR).</summary>
        static void DestroyFilterCubes(Scene scene)
        {
            var kill = new List<GameObject>();
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name.StartsWith("Filter_"))
                    kill.Add(t.gameObject);
            }
            foreach (var go in kill)
                if (go != null) Object.DestroyImmediate(go);
        }

        static void HideFilterPrimitiveMeshes(Scene scene) => DestroyFilterCubes(scene);

        [MenuItem("OLAM/Nature/Upgrade Mountains (ephedra + spread)")]
        public static void UpgradeMountainsMenu()
        {
            if (rocks == null || rocks.Length == 0)
                rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };
            InScene("Biome_Mountains", true, DressMountains);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Mountains: ephedra added, species spread, Rodin portal, no beacons.");
        }

        /// <summary>Меню / batch: OLAM → Nature → Upgrade Tugai; -executeMethod Olam.EditorTools.OlamSceneDressing.UpgradeTugaiMenu</summary>
        [MenuItem("OLAM/Nature/Upgrade Tugai (deer clear of tree)")]
        public static void UpgradeTugaiMenu()
        {
            if (rocks == null || rocks.Length == 0)
                rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };
            InScene("Biome_Tugai", true, DressTugai);
            InScene("Biome_Tugai", true, PatchMissionScanHint);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: Tugai — плоский пол, олень/туранга по низу меша, hitbox.");
        }

        /// <summary>Batch: уравнять летающие деревья/оленя в Tugai + деревья хаба (без полного DressHub).</summary>
        [MenuItem("OLAM/Nature/Fix Floating Props (Tugai+Hub)")]
        public static void FixFloatingPropsMenu()
        {
            if (rocks == null || rocks.Length == 0)
                rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };
            InScene("Biome_Tugai", true, DressTugai);
            InScene("Biome_Tugai", true, PatchMissionScanHint);
            InScene("OlamHub", true, SnapBiomePropsToFloor);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: Tugai+Hub — деревья/олень посажены на пол (bounds.min).");
        }

        static void DressTugai(Scene scene)
        {
            var root = NewRoot(scene);
            // height был 2 — холмы + pivot оленя/туранги = «полёт»; почти плоский пол у реки
            var relief = new Relief { flat = 70f, size = 150f, height = 0.12f, freq = 0.04f, riverZ = 18f, riverWidth = 9f, seed = 4, res = 110 };
            Ground(scene, root, "Biome_Tugai", relief,
                GroundMat("Mat_Env_TugaiGround", new Color(0.46f, 0.44f, 0.30f), new Color(0.30f, 0.29f, 0.19f), 6f));
            Atmosphere(new Color(0.70f, 0.78f, 0.74f), new Color(0.50f, 0.58f, 0.52f), 25f, 100f);

            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "River";
            water.transform.SetParent(root, false);
            water.transform.position = new Vector3(0f, -0.45f, relief.riverZ);
            water.transform.localScale = new Vector3(15f, 1f, 0.8f);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.GetComponent<MeshRenderer>().sharedMaterial = Load<Material>("Assets/OLAM/Materials/Mat_Water.mat");

            var rng = new System.Random(44);
            Grass(root, rng, GrassMat("Mat_Env_GrassTugai", new Color(0.18f, 0.44f, 0.16f), new Color(0.52f, 0.76f, 0.30f)),
                20, 11f, 240, 2.4f, new Vector2(0.25f, 0.70f));
            Rocks(root, relief, rng, 4, 9f, 25f, 0.3f, 0.9f);

            // камера у (0,1,−10) смотрит +Z: туранга слева, олень справа — луч не бьёт в крону
            PlaceScan(scene, "Scan_turanga", new Vector3(-4.5f, 0.05f, 5.0f));
            PlaceScan(scene, "Scan_bukhara_deer", new Vector3(5.2f, 0.05f, 2.8f));

            Swap(Find(scene, "Scan_turanga"), ("turanga_main", Vector3.zero, 10f));
            // мордой к камере (сзади по Z)
            Swap(Find(scene, "Scan_bukhara_deer"), ("bukhara_deer_main", Vector3.zero, 200f));
            Scatter(scene, root, relief, rng, "tugai_reed_main", 8, 5f, 22f, 0.8f, 1.15f);
            SnapBiomePropsToFloor(scene);
            HideAllBeacons(scene);
            DestroyFilterCubes(scene);
            EnsureScanHitboxes(scene);
            ArchPortals(scene, root);
        }

        static void DressChatkal(Scene scene)
        {
            var root = NewRoot(scene);
            Atmosphere(new Color(0.05f, 0.07f, 0.12f), new Color(0.12f, 0.14f, 0.18f), 8f, 55f);

            // убрать примитивы-заглушки: сферы Rock_* и зелёные капсулы Plant_*
            ReplaceChatkalRocks(scene, root);
            ReplaceChatkalPlants(scene);
            DestroyChatkalBadGrass(scene);

            // плоская тропа (без Relief-сетки) — Scatter на y≈0, иначе кусты «летают»
            var rng = new System.Random(77);
            var flat = new Relief { flat = 80f, size = 80f, height = 0f, freq = 0.04f, seed = 77, res = 80 };
            Scatter(scene, root, flat, rng, "archa_juniper_young_main", 6, 5f, 16f, 0.85f, 1.25f);
            Scatter(scene, root, flat, rng, "mossy_boulder_main", 5, 4f, 14f, 0.7f, 1.3f);
            Scatter(scene, root, flat, rng, "tugai_reed_main", 4, 6f, 12f, 0.8f, 1.1f);
            SnapChatkalFloraToGround(scene);

            // барс выходит в конце следов; фотоловушка + арка портала
            LeopardOnTrail(scene, root);
            HideAllBeacons(scene);
            EnsureScanHitboxes(scene);
            ArchPortals(scene, root);
        }

        /// <summary>Арча/эфедра/декор не должны висеть в воздухе (OnGround мимо коллайдера → y высокий).</summary>
        static void SnapChatkalFloraToGround(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.name == "RodinModel") continue;
                var n = t.name;
                bool rootPlant = (n.StartsWith("Plant_") || n.StartsWith("Scan_")) && t.parent == null;
                bool decorChild = t.parent != null && (t.parent.name.StartsWith("Decor_") || t.parent.name.StartsWith("Chatkal"));
                if (!rootPlant && !decorChild) continue;

                var p = t.position;
                if (p.y < 0.5f && p.y > -0.2f) continue;
                var grounded = OnGround(p);
                if (grounded.y > 1.5f)
                    grounded = new Vector3(p.x, 0.02f, p.z);
                t.position = new Vector3(grounded.x, grounded.y + 0.02f, grounded.z);
            }
        }

        /// <summary>Сферы Rock_* из Build Chatkal → валуны Rodin или удаление.</summary>
        static void ReplaceChatkalRocks(Scene scene, Transform root)
        {
            var boulder = Load<GameObject>(Prefabs + "mossy_boulder_main.prefab");
            var group = Group(root, "ChatkalRocks");
            var kill = new List<GameObject>();
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || !t.name.StartsWith("Rock_")) continue;
                var pos = OnGround(t.position);
                if (boulder != null)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(boulder, scene);
                    go.transform.SetParent(group, false);
                    go.transform.position = pos;
                    go.transform.rotation = Quaternion.Euler(0f, t.position.x * 37f, 0f);
                    float s = Mathf.Clamp(t.lossyScale.x, 0.7f, 1.6f);
                    go.transform.localScale = Vector3.one * s;
                }
                kill.Add(t.gameObject);
            }
            foreach (var go in kill)
                if (go != null) Object.DestroyImmediate(go);
        }

        /// <summary>Зелёные капсулы Plant_* → модели арчи/эфедры (или прячем).</summary>
        static void ReplaceChatkalPlants(Scene scene)
        {
            // сначала на землю — иначе SwapScaled/OnGround при промахе луча оставляет y=3…5 («летающая арча»)
            foreach (var id in new[] { "Plant_Juniper", "Plant_Ephedra", "Plant_Tulip" })
            {
                var go = Find(scene, id);
                if (go == null) continue;
                var p = go.transform.position;
                go.transform.position = new Vector3(p.x, 0.02f, p.z);
            }

            SwapScaled(Find(scene, "Plant_Juniper"), 1.15f, ("archa_juniper_young_main", Vector3.zero, 20f));
            // эфедры GLB нет — джузгун как высокогорный куст
            SwapScaled(Find(scene, "Plant_Ephedra"), 1.3f, ("juzgun_main", Vector3.zero, 40f));
            // тюльпан на ночной тропе не нужен — убрать капсулу
            var tulip = Find(scene, "Plant_Tulip");
            if (tulip != null) Object.DestroyImmediate(tulip);

            // если Swap не нашёл Plant_* как Scan — прячем остаточные капсулы с FoliageWind
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || !t.name.StartsWith("Plant_")) continue;
                if (t.Find("RodinModel") != null) continue;
                Object.DestroyImmediate(t.gameObject);
            }
        }

        /// <summary>Старые GrassPatch на Чаткале часто выглядят как «зелёные палки» — сносим.</summary>
        static void DestroyChatkalBadGrass(Scene scene)
        {
            var kill = new List<GameObject>();
            foreach (var g in scene.GetRootGameObjects())
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                if (t.name == "Grass" || t.name == "GrassPatches" || t.name.StartsWith("GrassPatch_"))
                    kill.Add(t.gameObject);
            }
            foreach (var go in kill)
                if (go != null) Object.DestroyImmediate(go);
        }

        [MenuItem("OLAM/Nature/Upgrade Chatkal (no primitives)")]
        public static void UpgradeChatkalMenu()
        {
            InScene("ChatkalNightTrail", true, DressChatkal);
            InScene("ChatkalNightTrail", true, PatchChatkalIrbisMissionCopy);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Chatkal: irbis scale + copy; no Rock/Plant primitives.");
        }

        static void PatchChatkalIrbisMissionCopy(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
            {
                foreach (var quests in g.GetComponentsInChildren<QuestManager>(true))
                {
                    var so = new SerializedObject(quests);
                    var goals = so.FindProperty("goals");
                    for (int i = 0; i < goals.arraySize; i++)
                    {
                        var goal = goals.GetArrayElementAtIndex(i);
                        if (goal.FindPropertyRelative("id").stringValue != "spot_animal") continue;
                        var title = goal.FindPropertyRelative("title");
                        title.FindPropertyRelative("ru").stringValue = "Увидь ирбиса";
                        title.FindPropertyRelative("uz").stringValue = "Irbusni ko‘r";
                        title.FindPropertyRelative("en").stringValue = "Spot the irbis";
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var panel in g.GetComponentsInChildren<Olam.UI.OlamMissionPanel>(true))
                {
                    var so = new SerializedObject(panel);
                    var title = so.FindProperty("title");
                    if (title != null)
                    {
                        // не трогаем заголовок пространства; подправим done/hints если есть барс
                    }
                    var doneBody = so.FindProperty("doneBody");
                    if (doneBody != null)
                    {
                        var ru = doneBody.FindPropertyRelative("ru");
                        if (ru != null && ru.stringValue.Contains("барс") && !ru.stringValue.Contains("ирбис"))
                            ru.stringValue = ru.stringValue.Replace("барс", "ирбис");
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        /// <summary>
        /// Барс на тропе Чаткала появляется, когда найдены все следы: AnimalSpawner ставит его в конце тропы мордой
        /// к камере, показывает карточку и отмечает в гербарии; потом его можно и сканировать. Прежняя капсула
        /// Scan_snow_leopard с моделью стояла с самого начала и выдавала, куда ведут следы, — она выключена.
        /// Рядом с местом появления фотоловушка, по сторонам тропы два валуна.
        /// </summary>
        static void LeopardOnTrail(Scene scene, Transform root)
        {
            EncyclopediaEntry entry = null;
            var placeholder = Find(scene, "Scan_snow_leopard");
            if (placeholder != null)
            {
                if (placeholder.TryGetComponent<ScannableOrganism>(out var scan))
                    entry = new SerializedObject(scan).FindProperty("entry").objectReferenceValue as EncyclopediaEntry;
                var old = placeholder.transform.Find("RodinModel");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                placeholder.SetActive(false);
            }
            AnimalSpawner spawner = null;
            foreach (var g in scene.GetRootGameObjects())
                if (spawner == null) spawner = g.GetComponentInChildren<AnimalSpawner>(true);
            var prefab = LeopardPrefab(entry);
            if (spawner == null || prefab == null) return;

            var so = new SerializedObject(spawner);
            so.FindProperty("animalPrefab").objectReferenceValue = prefab;
            if (entry != null) so.FindProperty("entry").objectReferenceValue = entry;
            so.FindProperty("appearScaleFrom").floatValue = 0.92f;
            so.FindProperty("appearDuration").floatValue = 0.9f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var point = so.FindProperty("spawnPoint").objectReferenceValue as Transform;
            if (point == null) return;

            // точка появления — на земле, мордой к камере (ирбис ≈ рост человека до пояса)
            var cam = FindCamera(scene);
            var spawnAt = OnGround(point.position);
            SetPose(point, spawnAt, Quaternion.Euler(0f, cam != null ? YawTo(spawnAt, cam.transform.position) : 180f, 0f));
            var trap = OnGround(spawnAt + new Vector3(1.7f, 0f, -0.6f));
            PlaceAt(scene, root, "CameraTrap", trap, YawTo(trap, spawnAt), 1f, ("camera_trap_main", Vector3.zero, 0f));
            foreach (var (x, z, yaw) in new[] { (-2.6f, 8.5f, 40f), (2.9f, 5.5f, 160f) })
                PlaceAt(scene, root, "Boulder", OnGround(new Vector3(x, 0f, z)), yaw, 1f, ("mossy_boulder_main", Vector3.zero, 0f));
        }

        /// <summary>
        /// Ирбис (снежный барс) для спавнера. Rodin-меш часто в «игрушечном» масштабе —
        /// нормализуем к ~1,9 м длины туловища+головы (натуральный взрослый).
        /// </summary>
        static GameObject LeopardPrefab(EncyclopediaEntry entry)
        {
            var model = Load<GameObject>(Prefabs + "snow_leopard_stand_look.prefab");
            if (model == null) return null;
            EnsureFolder("Assets/OLAM/Models/Rodin/Prefabs", "Spawn");
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var leopard = new GameObject("Irbis_SnowLeopard");
                SceneManager.MoveGameObjectToScene(leopard, preview);
                var body = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
                body.name = "Body";
                body.transform.SetParent(leopard.transform, false);
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                body.transform.localScale = Vector3.one;

                // Ирбис: длина с хвостом ~2–2,3 м, высота в холке ~0,6 м.
                // В VR у глаз ~1,6 м зверь должен доходить примерно до бедра/пояса — не «котёнок».
                const float targetLength = 2.25f;
                const float targetWithers = 0.72f;
                var rends = body.GetComponentsInChildren<Renderer>();
                if (rends != null && rends.Length > 0)
                {
                    var b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    longest = Mathf.Max(longest, 0.05f);
                    float sLen = targetLength / longest;
                    float sH = targetWithers / Mathf.Max(b.size.y, 0.05f);
                    float s = Mathf.Max(sLen, sH);
                    // Rodin часто отдаёт «статую» ~0,5–1 м — ниже ×3,5 в VR всё ещё мелко
                    s = Mathf.Clamp(Mathf.Max(s, 3.5f), 3.5f, 14f);
                    body.transform.localScale = Vector3.one * s;
                }
                else
                    body.transform.localScale = Vector3.one * 5.5f;

                // hitbox под сканер F
                if (!leopard.TryGetComponent<BoxCollider>(out var box))
                    box = leopard.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.45f, 0.2f);
                box.size = new Vector3(0.7f, 0.9f, 2.0f);

                var scan = leopard.AddComponent<ScannableOrganism>();
                if (entry != null)
                {
                    var scanSo = new SerializedObject(scan);
                    scanSo.FindProperty("entry").objectReferenceValue = entry;
                    scanSo.ApplyModifiedPropertiesWithoutUndo();
                }
                return PrefabUtility.SaveAsPrefabAsset(leopard, Prefabs + "Spawn/snow_leopard_trail.prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        /// <summary>Точка на земле под p: луч сверху; игнор backdrop/реки/UI; не попал — y=0.02.</summary>
        static Vector3 OnGround(Vector3 p)
        {
            Physics.SyncTransforms();
            // несколько стартов: объект уже высоко / коллайдер тонкий
            foreach (float up in new[] { 30f, 80f, 8f })
            {
                var origin = new Vector3(p.x, p.y + up, p.z);
                var hits = Physics.RaycastAll(origin, Vector3.down, up + 120f, ~0, QueryTriggerInteraction.Ignore);
                if (hits == null || hits.Length == 0) continue;
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                float best = float.PositiveInfinity;
                bool found = false;
                foreach (var hit in hits)
                {
                    if (!IsGroundHit(hit)) continue;
                    // предпочитаем верхнюю «землю», но не потолок backdrop (y очень высокий)
                    if (hit.point.y > 6f) continue;
                    if (hit.point.y < best)
                    {
                        best = hit.point.y;
                        found = true;
                    }
                }
                // если несколько поверхностей — берём самую ВЫСОКУЮ валидную (WalkFloor под Relief)
                if (!found) continue;
                float top = float.NegativeInfinity;
                foreach (var hit in hits)
                {
                    if (!IsGroundHit(hit)) continue;
                    if (hit.point.y > 6f) continue;
                    if (hit.point.y > top) top = hit.point.y;
                }
                if (!float.IsNegativeInfinity(top))
                    return new Vector3(p.x, top, p.z);
            }
            return new Vector3(p.x, 0.02f, p.z);
        }

        static bool IsGroundHit(RaycastHit hit)
        {
            if (hit.collider == null) return false;
            if (hit.collider is CharacterController) return false;
            var n = hit.collider.name ?? "";
            if (n.Contains("AmbientBackdrop")) return false;
            if (n.Contains("River")) return false;
            if (n.Contains("Portal") || n.Contains("Arch_")) return false;
            if (n.Contains("Holo") || n.Contains("Focus")) return false;
            if (n.StartsWith("Scan_") || n.StartsWith("Plant_") || n.StartsWith("Tree_")) return false;
            if (n.Contains("RodinModel") || n.Contains("Beacon")) return false;
            return true;
        }

        static float YawTo(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        /// <summary>Если низкий вид стоит за высоким дальше от камеры, их заглушки меняются местами (вместе со сканером).</summary>
        static void LowInFront(Scene scene, string low, string tall)
        {
            var a = Find(scene, low);
            var b = Find(scene, tall);
            var cam = FindCamera(scene);
            if (a == null || b == null || cam == null) return;
            var c = cam.transform.position;
            Vector3 pa = a.transform.position, pb = b.transform.position;
            if (Vector3.Distance(pa, c) <= Vector3.Distance(pb, c)) return;
            SetPose(a.transform, pb, a.transform.rotation);
            SetPose(b.transform, pa, b.transform.rotation);
        }

        static void DressDome(Scene scene)
        {
            if (rocks == null || rocks.Length == 0)
                rocks = new[] { RockMesh("Rock_A", 3), RockMesh("Rock_B", 7), RockMesh("Rock_C", 12) };

            var root = NewRoot(scene);
            // узбекское предгорье / опушка: земля, густая трава, деревья по кругу
            var relief = new Relief
            {
                flat = 9f, size = 90f, height = 3.2f, freq = 0.04f,
                ringStart = 22f, ringHeight = 8f, seed = 9, res = 100
            };
            var ground = GroundMat("Mat_Env_AdyrGround",
                new Color(0.58f, 0.56f, 0.34f), new Color(0.40f, 0.38f, 0.22f), 5f);
            Ground(scene, root, "NatureDome", relief, ground, hideBase: false, y: -0.04f);
            PaintDomeFloor(scene, ground);
            Atmosphere(new Color(0.62f, 0.74f, 0.70f), new Color(0.48f, 0.58f, 0.46f), 12f, 70f);

            var rng = new System.Random(31);
            Grass(root, rng,
                GrassMat("Mat_Env_GrassAdyr", new Color(0.22f, 0.50f, 0.14f), new Color(0.62f, 0.82f, 0.28f)),
                patches: 28, rMax: 12f, blades: 260, radius: 2.4f,
                height: new Vector2(0.20f, 0.48f));
            // кольцо деревьев / кустов — «лес» вокруг площадки выбора
            Scatter(scene, root, relief, rng, "malus_sieversii_main", 5, 10f, 18f, 0.75f, 1.15f);
            Scatter(scene, root, relief, rng, "turanga_main", 4, 11f, 20f, 0.7f, 1.05f);
            Scatter(scene, root, relief, rng, "archa_juniper_young_main", 6, 9f, 16f, 0.8f, 1.2f);
            Scatter(scene, root, relief, rng, "tugai_reed_main", 5, 8f, 14f, 0.85f, 1.2f);
            Scatter(scene, root, relief, rng, "tulip_greigii_a", 6, 5.5f, 10f, 0.9f, 1.15f);
            Scatter(scene, root, relief, rng, "eremurus_yellow_main", 4, 7f, 12f, 0.85f, 1.1f);
            Scatter(scene, root, relief, rng, "mossy_boulder_main", 5, 8f, 15f, 0.7f, 1.25f);
            Rocks(root, relief, rng, 8, 9f, 18f, 0.35f, 1.1f);

            // как в хабе: пештак + концепт-арт + подпись (не деревянные hub_doors без названий)
            OlamImmersionUpgrade.EnsureBiomeSpaceInfosPublic();
            var covers = CollectSpaceCovers();
            EnsureHubReturnSpace(covers);
            var covered = new List<(ScenePortal, Renderer, SpaceInfo)>();
            ArchPortals(scene, root, covers, covered, useRodin: false);
            ForceArchMissedPortals(scene, root, covers, covered);
            DressDomePishtaqs(root, covered);
            PlaceNatureDomeBackdrop(root);
        }

        /// <summary>Все SpaceInfo из UI/Spaces + карточки меню хаба.</summary>
        static Dictionary<string, SpaceInfo> CollectSpaceCovers()
        {
            var covers = OlamMenuUiBuilder.EnsureSpaces();
            foreach (var guid in AssetDatabase.FindAssets("t:SpaceInfo", new[] { "Assets/OLAM/UI/Spaces" }))
            {
                var info = AssetDatabase.LoadAssetAtPath<SpaceInfo>(AssetDatabase.GUIDToAssetPath(guid));
                if (info != null && !string.IsNullOrEmpty(info.sceneName))
                    covers[info.sceneName] = info;
            }
            return covers;
        }

        static void EnsureHubReturnSpace(Dictionary<string, SpaceInfo> covers)
        {
            const string path = "Assets/OLAM/UI/Spaces/Space_Hub.asset";
            var info = AssetDatabase.LoadAssetAtPath<SpaceInfo>(path);
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<SpaceInfo>();
                AssetDatabase.CreateAsset(info, path);
            }
            info.sceneName = "OlamHub";
            info.title = new LText("Хаб пространств", "Makonlar markazi", "Spaces Hub");
            info.kicker = new LText("Возврат в меню", "Menyuga qaytish", "Back to menu");
            info.question = new LText("Выбрать другое пространство", "Boshqa makonni tanlash", "Choose another space");
            info.focus = new Vector2(0.5f, 0.5f);
            info.cover = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OLAM/UI/Covers/Cover_Main.jpg")
                         ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OLAM/UI/Covers/Concepts/Cover_Main.jpg");
            EditorUtility.SetDirty(info);
            covers["OlamHub"] = info;
        }

        /// <summary>Пештаки вокруг арок купола (как двор хаба) — изразцы, кобальтовая плашка, колонки.</summary>
        static void DressDomePishtaqs(Transform root, List<(ScenePortal, Renderer, SpaceInfo)> covered)
        {
            if (covered == null || covered.Count == 0) return;
            var mats = HubMaterials();
            var group = Group(root, "DomePishtaqs");
            var bench = BenchMesh();
            var khumBig = KhumMesh("Hub_Khum_A", 0.78f, 0.3f);
            var khumSmall = KhumMesh("Hub_Khum_B", 0.46f, 0.19f);
            foreach (var (portal, panel, space) in covered)
            {
                if (panel == null) continue;
                var arch = panel.transform.parent;
                if (arch == null) continue;
                if (arch.TryGetComponent<MeshRenderer>(out var archMr))
                    archMr.sharedMaterial = mats.turquoise;
                // side=0: плашка + колонки без боковых стен (кольцо порталов)
                Pishtaq(group, arch, 0, mats, bench, khumBig, khumSmall);

                var label = EnsurePortalLabel(portal);
                if (arch.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    float height = mf.sharedMesh.bounds.max.y;
                    float depth = Mathf.Max(0.25f, mf.sharedMesh.bounds.size.z);
                    var labelPos = arch.TransformPoint(new Vector3(0f, height + 0.38f, -(depth * 0.5f + 0.06f)));
                    SetLabel(label, labelPos, arch.rotation);
                }
                if (space != null) Retitle(portal, space.title);
                StylePortalLabel(portal);
            }
        }

        static RectTransform EnsurePortalLabel(ScenePortal portal)
        {
            var existing = portal.transform.Find("Label") as RectTransform;
            if (existing != null) return existing;

            var labelRoot = new GameObject("Label");
            labelRoot.transform.SetParent(portal.transform, false);
            labelRoot.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            labelRoot.transform.localScale = Vector3.one * 0.0064f;
            labelRoot.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var tmpGo = new GameObject("Text");
            tmpGo.transform.SetParent(labelRoot.transform, false);
            var tmp = tmpGo.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.rectTransform.sizeDelta = new Vector2(420, 80);
            tmp.fontSize = 36;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = OlamUiKit.Parchment;
            tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            tmp.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            var so = new SerializedObject(portal);
            so.FindProperty("labelText").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();
            return labelRoot.GetComponent<RectTransform>();
        }

        static void StylePortalLabel(ScenePortal portal)
        {
            var so = new SerializedObject(portal);
            if (so.FindProperty("labelText").objectReferenceValue is not TMPro.TMP_Text text) return;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            text.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            text.color = OlamUiKit.Parchment;
            text.fontSize = Mathf.Max(text.fontSize, 34);
        }

        static void ForceArchMissedPortals(Scene scene, Transform root, Dictionary<string, SpaceInfo> covers,
            List<(ScenePortal, Renderer, SpaceInfo)> covered = null)
        {
            var group = root.Find("PortalArches") ?? Group(root, "PortalArches");
            var clay = ClayMat("Mat_Env_ArchClay", new Color(0.64f, 0.28f, 0.16f));
            foreach (var g in scene.GetRootGameObjects())
            foreach (var portal in g.GetComponentsInChildren<ScenePortal>(true))
            {
                if (group.Find("Arch_" + portal.name) != null) continue;
                if (!portal.TryGetComponent<MeshRenderer>(out var mr) || !portal.TryGetComponent<MeshFilter>(out var mf))
                    continue;
                if (mf.sharedMesh == null) continue;

                var local = mf.sharedMesh.bounds;
                var size = Vector3.Scale(local.size, portal.transform.lossyScale);
                var centre = portal.transform.TransformPoint(local.center);
                var pos = new Vector3(centre.x, 0f, centre.z);
                var toCenter = -pos; toCenter.y = 0f;
                if (toCenter.sqrMagnitude < 0.01f) toCenter = portal.transform.forward;
                var face = Quaternion.LookRotation(toCenter.normalized);

                SpaceInfo space = null;
                covers?.TryGetValue(new SerializedObject(portal).FindProperty("sceneName").stringValue, out space);
                float width = Mathf.Max(space != null ? 2.2f : 1.9f, Mathf.Max(size.x, size.z) + 0.35f);
                float height = width * 1.35f;

                var arch = new GameObject("Arch_" + portal.name);
                arch.transform.SetParent(group, false);
                arch.transform.SetPositionAndRotation(pos, face);
                var (frame, panel) = ArchMeshes(width, height);
                arch.AddComponent<MeshFilter>().sharedMesh = frame;
                arch.AddComponent<MeshRenderer>().sharedMaterial = clay;
                var inner = new GameObject("Panel");
                inner.transform.SetParent(arch.transform, false);
                inner.AddComponent<MeshFilter>().sharedMesh = panel;
                var ir = inner.AddComponent<MeshRenderer>();
                ir.sharedMaterial = space != null ? CoverMat(space, panel.bounds) : mr.sharedMaterial;
                if (space != null) covered?.Add((portal, ir, space));
                mr.enabled = false;
                EnsurePortalLabel(portal);
                HitBox(portal, arch.transform, panel.bounds);
            }
        }

        /// <summary>Купол: пештаки с обложками + названия. Меню: OLAM → Nature → Upgrade NatureDome (arches + grass).</summary>
        [MenuItem("OLAM/Nature/Upgrade NatureDome (arches + grass)")]
        public static void UpgradeNatureDomeMenu()
        {
            InScene("NatureDome", true, DressDome);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM NatureDome: peshtak + concept covers + titles (как меню хаба).");
        }

        /// <summary>Платформа купола — земля/трава, не серый примитив.</summary>
        static void PaintDomeFloor(Scene scene, Material ground)
        {
            var grassLit = Load<Material>("Assets/Materials/Material_Grass.mat");
            foreach (var name in new[] { "Dome_Platform", "OLAM_WalkFloor", "Ground" })
            {
                var go = Find(scene, name);
                if (go == null || !go.TryGetComponent<MeshRenderer>(out var mr)) continue;
                if (name == "OLAM_WalkFloor")
                {
                    // коллайдер ходьбы — невидимый
                    mr.enabled = false;
                    continue;
                }
                mr.enabled = true;
                mr.sharedMaterial = grassLit != null ? grassLit : ground;
            }
        }

        static void PlaceNatureDomeBackdrop(Transform root)
        {
            // предпочтительно лесистый ambient; fallback — купол / адыры
            string[] candidates =
            {
                "Assets/OLAM/UI/Covers/Concepts/Ambient_NatureDome.jpg",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_Adyr.jpg",
                "Assets/OLAM/UI/Covers/Concepts/Ambient_Mountains.jpg",
            };
            Texture2D tex = null;
            foreach (var p in candidates)
            {
                tex = Load<Texture2D>(p);
                if (tex != null) break;
            }
            if (tex == null) return;
            var old = root.Find("AmbientBackdrop");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "AmbientBackdrop";
            cyl.transform.SetParent(root, false);
            cyl.transform.localPosition = new Vector3(0f, 9f, 0.5f);
            // ближе и выше — сильнее ощущение опушки
            cyl.transform.localScale = new Vector3(-36f, 12f, 36f);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            var matPath = Env + "/Materials/Mat_Env_Cover_NatureDome_Backdrop.mat";
            var mat = Load<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Mat_Env_Cover_NatureDome_Backdrop" };
                EnsureFolder(Env, "Materials");
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            cyl.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void DressHub(Scene scene)
        {
            var root = NewRoot(scene);
            // сад медресе по концепту автора (2026-10-29), двор — в OlamSceneDressing.Hub.cs.
            // Камера, солнце и небо ставятся до арок: арки поворачиваются к камере
            HubLight(scene, root);
            // вдали горы; рельеф чуть ниже двора, чтобы не мерцал
            var relief = new Relief { flat = 16f, size = 170f, height = 4f, freq = 0.03f, ringStart = 38f, ringHeight = 32f, seed = 5, res = 120 };
            Ground(scene, root, "OlamHub", relief,
                GroundMat("Mat_Env_AdyrGround", new Color(0.58f, 0.56f, 0.34f), new Color(0.40f, 0.38f, 0.22f), 5f),
                hideBase: false, y: -0.02f);
            // модели видов и предметов в меню не ставим, даже вдали: они — часть миссий внутри пространств (решение автора)

            var mats = HubMaterials();
            var floor = Find(scene, "Hub_Floor");
            if (floor != null && floor.TryGetComponent<MeshRenderer>(out var floorRenderer))
                floorRenderer.sharedMaterial = mats.paving;
            // заголовок хаба заменили титул и подсказка меню
            if (Find(scene, "HubTitle") is GameObject title) title.SetActive(false);

            // плашки — интерфейс: обложка пространства в арке, титул, плашка при наведении, экран загрузки
            var covered = new List<(ScenePortal, Renderer, SpaceInfo)>();
            ArchPortals(scene, root, OlamMenuUiBuilder.EnsureSpaces(), covered);
            HubCourtyard(root, covered, mats);
            OlamMenuUiBuilder.AddHubMenu(root, covered);
            try { SnapBiomePropsToFloor(scene); }
            catch (System.Exception e) { Debug.LogWarning("OLAM Hub snap trees: " + e.Message); }
        }

        // ---------- порталы-арки ----------

        /// <summary>
        /// Стрельчатая арка (пештак, как в знаке OLAM) вокруг каждого портала: глиняная рама и панель цвета
        /// портала внутри. Примитив портала остаётся ради коллайдера (клик), его не видно; подпись — в проёме.
        /// Если у сцены портала есть карточка в covers, в проёме — обложка пространства, арка крупнее,
        /// подпись над ней, кликается весь проём; такие порталы попадают в covered.
        /// Порталы ближе 3 м к камере не трогает: арка закрыла бы вид.
        /// </summary>
        /// <param name="useRodin">false = глиняный пештак + обложка (купол/меню); true = резные hub_doors если есть.</param>
        static void ArchPortals(Scene scene, Transform root, Dictionary<string, SpaceInfo> covers = null,
            List<(ScenePortal, Renderer, SpaceInfo)> covered = null, bool useRodin = true)
        {
            var cam = FindCamera(scene);
            var clay = ClayMat("Mat_Env_ArchClay", new Color(0.64f, 0.28f, 0.16f));
            var rodinPortal = useRodin ? Load<GameObject>(Prefabs + "hub_doors_main.prefab") : null;
            const float rodinW = 2.04f;
            const float rodinH = 2.30f;
            var group = Group(root, "PortalArches");
            bool isHub = scene.name == "OlamHub";
            bool keepLabels = isHub || !useRodin; // купол природы — с подписями как хаб
            foreach (var g in scene.GetRootGameObjects())
                foreach (var portal in g.GetComponentsInChildren<ScenePortal>(true))
                {
                    if (!portal.TryGetComponent<MeshRenderer>(out var mr) || !portal.TryGetComponent<MeshFilter>(out var mf))
                        continue;
                    if (mf.sharedMesh == null) continue;
                    var local = mf.sharedMesh.bounds;
                    var size = Vector3.Scale(local.size, portal.transform.lossyScale);
                    var centre = portal.transform.TransformPoint(local.center);
                    var pos = new Vector3(centre.x, 0f, centre.z);
                    var toCamera = cam != null ? cam.transform.position - pos : -pos;
                    toCamera.y = 0f;
                    if (toCamera.sqrMagnitude < 0.01f) toCamera = Vector3.forward;
                    if (isHub && cam != null && toCamera.magnitude < 3f)
                    {
                        SetLabel(portal.transform.Find("Label") as RectTransform,
                            new Vector3(centre.x, centre.y + size.y * 0.5f + 0.35f, centre.z), null);
                        continue;
                    }

                    SpaceInfo space = null;
                    covers?.TryGetValue(new SerializedObject(portal).FindProperty("sceneName").stringValue, out space);
                    float width = Mathf.Max(space != null ? 2.2f : 1.9f, Mathf.Max(size.x, size.z) + 0.35f);
                    float height = width * (rodinH / rodinW);
                    var face = Quaternion.LookRotation(-toCamera.normalized);

                    var arch = new GameObject("Arch_" + portal.name);
                    arch.transform.SetParent(group, false);
                    arch.transform.SetPositionAndRotation(pos, face);

                    Bounds panelBounds;
                    Renderer coverRenderer = null;
                    if (rodinPortal != null)
                    {
                        var doors = (GameObject)PrefabUtility.InstantiatePrefab(rodinPortal, arch.transform);
                        doors.name = "RodinPortal";
                        float s = width / rodinW;
                        doors.transform.localPosition = Vector3.zero;
                        doors.transform.localRotation = Quaternion.identity;
                        doors.transform.localScale = Vector3.one * s;
                        height = rodinH * s;
                        float panelW = width * 0.82f;
                        float panelH = height * 0.88f;
                        var (_, panel) = ArchMeshes(panelW, panelH);
                        panelBounds = panel.bounds;
                        var inner = new GameObject("Panel");
                        inner.transform.SetParent(arch.transform, false);
                        inner.transform.localPosition = new Vector3(0f, 0f, -0.06f);
                        inner.AddComponent<MeshFilter>().sharedMesh = panel;
                        var innerRenderer = inner.AddComponent<MeshRenderer>();
                        innerRenderer.sharedMaterial = space != null
                            ? CoverMat(space, panel.bounds)
                            : CoverMatFallback(mr.sharedMaterial);
                        coverRenderer = innerRenderer;
                    }
                    else
                    {
                        var (frame, panel) = ArchMeshes(width, height);
                        panelBounds = panel.bounds;
                        arch.AddComponent<MeshFilter>().sharedMesh = frame;
                        arch.AddComponent<MeshRenderer>().sharedMaterial = clay;
                        var inner = new GameObject("Panel");
                        inner.transform.SetParent(arch.transform, false);
                        inner.AddComponent<MeshFilter>().sharedMesh = panel;
                        var innerRenderer = inner.AddComponent<MeshRenderer>();
                        innerRenderer.sharedMaterial = space != null ? CoverMat(space, panel.bounds) : mr.sharedMaterial;
                        coverRenderer = innerRenderer;
                    }

                    if (space != null && coverRenderer != null)
                        covered?.Add((portal, coverRenderer, space));

                    mr.enabled = false;
                    if (keepLabels)
                    {
                        var label = EnsurePortalLabel(portal);
                        float depth = Mathf.Max(0.25f, width * 0.22f);
                        var labelPos = arch.transform.TransformPoint(new Vector3(0f, height + 0.38f, -(depth * 0.5f + 0.06f)));
                        SetLabel(label, labelPos, face);
                        if (space != null) Retitle(portal, space.title);
                        StylePortalLabel(portal);
                    }
                    else
                    {
                        var label = portal.transform.Find("Label");
                        if (label != null) Object.DestroyImmediate(label.gameObject);
                    }

                    HitBox(portal, arch.transform, panelBounds);
                }
        }

        static Material CoverMatFallback(Material portalMat)
        {
            if (portalMat != null) return portalMat;
            return ClayMat("Mat_Env_ArchClay", new Color(0.64f, 0.28f, 0.16f));
        }

        /// <summary>
        /// Порталы купола природы: Rodin <c>hub_doors_main</c> вместо процедурной глиняной арки.
        /// Обложка SpaceInfo — панель в проёме; клик — HitBox на ScenePortal.
        /// </summary>
        static void ArchPortalsRodin(Scene scene, Transform root, Dictionary<string, SpaceInfo> covers)
        {
            var doorsPrefab = Load<GameObject>(Prefabs + "hub_doors_main.prefab");
            if (doorsPrefab == null)
            {
                Debug.LogWarning("OLAM NatureDome: нет hub_doors_main — fallback на процедурные арки.");
                ArchPortals(scene, root, covers);
                return;
            }

            var cam = FindCamera(scene);
            var group = Group(root, "PortalArches");
            // нативный размер двери ~2.04 × 2.30
            const float nativeW = 2.04f;
            const float nativeH = 2.30f;

            foreach (var g in scene.GetRootGameObjects())
            foreach (var portal in g.GetComponentsInChildren<ScenePortal>(true))
            {
                if (!portal.TryGetComponent<MeshRenderer>(out var mr) || !portal.TryGetComponent<MeshFilter>(out var mf))
                    continue;
                if (mf.sharedMesh == null) continue;

                var local = mf.sharedMesh.bounds;
                var size = Vector3.Scale(local.size, portal.transform.lossyScale);
                var centre = portal.transform.TransformPoint(local.center);
                var pos = new Vector3(centre.x, 0f, centre.z);
                var toCamera = cam != null ? cam.transform.position - pos : -pos;
                toCamera.y = 0f;
                if (toCamera.sqrMagnitude < 0.01f) toCamera = -portal.transform.forward;
                var face = Quaternion.LookRotation(-toCamera.normalized);

                SpaceInfo space = null;
                covers?.TryGetValue(new SerializedObject(portal).FindProperty("sceneName").stringValue, out space);

                float targetW = Mathf.Max(space != null ? 2.35f : 2.0f, Mathf.Max(size.x, size.z) + 0.25f);
                float scale = targetW / nativeW;
                float targetH = nativeH * scale;

                var arch = new GameObject("Arch_" + portal.name);
                arch.transform.SetParent(group, false);
                arch.transform.SetPositionAndRotation(pos, face);

                var doors = (GameObject)PrefabUtility.InstantiatePrefab(doorsPrefab, arch.transform);
                doors.name = "RodinDoors";
                doors.transform.localPosition = Vector3.zero;
                doors.transform.localRotation = Quaternion.identity;
                doors.transform.localScale = Vector3.one * scale;

                // панель-обложка чуть позади рамы
                float panelW = targetW * 0.78f;
                float panelH = targetH * 0.88f;
                var (_, panelMesh) = ArchMeshes(panelW, panelH);
                var inner = new GameObject("Panel");
                inner.transform.SetParent(arch.transform, false);
                inner.transform.localPosition = new Vector3(0f, 0f, 0.12f);
                inner.AddComponent<MeshFilter>().sharedMesh = panelMesh;
                var innerRenderer = inner.AddComponent<MeshRenderer>();
                innerRenderer.sharedMaterial = space != null
                    ? CoverMat(space, panelMesh.bounds)
                    : ClayMat("Mat_Env_ArchClay", new Color(0.64f, 0.28f, 0.16f));

                mr.enabled = false;

                var label = portal.transform.Find("Label") as RectTransform;
                var labelPos = arch.transform.TransformPoint(new Vector3(0f, targetH + 0.28f, -0.2f));
                SetLabel(label, labelPos, face);
                if (space != null) Retitle(portal, space.title);

                HitBox(portal, arch.transform, panelMesh.bounds);
            }
        }

        /// <summary>Подпись портала — название пространства из его карточки; язык ScenePortal переключает сам.</summary>
        static void Retitle(ScenePortal portal, LText title)
        {
            var so = new SerializedObject(portal);
            var label = so.FindProperty("label");
            label.FindPropertyRelative("ru").stringValue = title.ru;
            label.FindPropertyRelative("uz").stringValue = title.uz;
            label.FindPropertyRelative("en").stringValue = title.en;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (so.FindProperty("labelText").objectReferenceValue is TMPro.TMP_Text text)
            {
                var textSo = new SerializedObject(text);
                textSo.FindProperty("m_text").stringValue = title.ru;
                // название — одной строкой на плашке над аркой: перенесённая строка уходила с плашки
                textSo.FindProperty("m_TextWrappingMode").intValue = (int)TMPro.TextWrappingModes.NoWrap;
                textSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// Обложка в проёме арки: без освещения, во всю высоту проёма, лишнее по бокам обрезано вокруг фокуса.
        /// UV панели — метры (x от середины, y от пола), тайлинг материала переводит их в доли картинки.
        /// </summary>
        static Material CoverMat(SpaceInfo space, Bounds opening)
        {
            string name = "Mat_Env_Cover_" + space.sceneName;
            string path = $"{Env}/Materials/{name}.mat";
            var m = Load<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", space.cover);
            m.SetColor("_BaseColor", Color.white);
            float w = opening.size.x, h = opening.size.y;
            float art = space.cover != null ? space.cover.width / (float)space.cover.height : 1f;
            Vector2 scale, offset;
            if (w / h < art)
            {
                scale = new Vector2(1f / (h * art), 1f / h);
                float half = w * scale.x * 0.5f;
                offset = new Vector2(Mathf.Clamp(space.focus.x, half, 1f - half), 0f);
            }
            else
            {
                scale = new Vector2(1f / w, art / w);
                float half = h * scale.y * 0.5f;
                offset = new Vector2(0.5f, Mathf.Clamp(space.focus.y, half, 1f - half) - half);
            }
            m.SetTextureScale("_BaseMap", scale);
            m.SetTextureOffset("_BaseMap", offset);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Коллайдер клика по всему проёму — на самом портале: OlamInteractable ловит попадания в себя и детей.</summary>
        static void HitBox(Component portal, Transform arch, Bounds opening)
        {
            if (!portal.TryGetComponent<BoxCollider>(out var box)) box = portal.gameObject.AddComponent<BoxCollider>();
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            // глубина ±0,9 м: иначе клик с камеры хаба промахивается / перехватывается декором пештака
            foreach (float x in new[] { opening.min.x, opening.max.x })
                foreach (float y in new[] { opening.min.y, opening.max.y })
                    foreach (float z in new[] { -0.9f, 0.9f })
                    {
                        var p = portal.transform.InverseTransformPoint(arch.TransformPoint(new Vector3(x, y, z)));
                        min = Vector3.Min(min, p);
                        max = Vector3.Max(max, p);
                    }
            box.center = (min + max) * 0.5f;
            var size = max - min;
            // минимум, чтобы арка всегда ловилась ЛКМ
            size.x = Mathf.Max(size.x, 2.2f);
            size.y = Mathf.Max(size.y, 2.8f);
            size.z = Mathf.Max(size.z, 1.6f);
            box.size = size;
            box.enabled = true;
            box.isTrigger = false;
        }

        /// <summary>
        /// Подпись портала: позиция в мире, поворот (null — прежний) и ровный масштаб текста без сплющивания
        /// от масштаба портала. Это холст в мире: в добавочно открытой сцене его Transform не сохраняется,
        /// поэтому поля пишутся напрямую.
        /// </summary>
        static void SetLabel(RectTransform label, Vector3 world, Quaternion? rotation)
        {
            if (label == null) return;
            const float textScale = 0.0064f;
            var local = label.parent.InverseTransformPoint(world);
            var parentScale = label.parent.lossyScale;
            var so = new SerializedObject(label);
            so.FindProperty("m_AnchoredPosition").vector2Value = new Vector2(local.x, local.y);
            so.FindProperty("m_LocalPosition").vector3Value = local;
            if (rotation.HasValue)
                so.FindProperty("m_LocalRotation").quaternionValue = Quaternion.Inverse(label.parent.rotation) * rotation.Value;
            so.FindProperty("m_LocalScale").vector3Value = new Vector3(
                textScale / parentScale.x, textScale / parentScale.y, textScale / parentScale.z);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static (Mesh frame, Mesh panel) ArchMeshes(float width, float height)
        {
            string key = $"{width:F2}x{height:F2}".Replace(',', '.');
            if (arches.TryGetValue(key, out var cached) && cached.frame != null) return cached;

            float a = width * 0.5f;
            float t = Mathf.Max(0.16f, width * 0.14f);
            float depth = Mathf.Max(0.25f, width * 0.22f);
            float spring = height - a * Mathf.Sqrt(3f);   // равносторонняя стрельчатая арка
            var outer = ArchContour(a, 2f * a, spring, 14);
            var innerLine = ArchContour(a, 2f * a - t, spring, 14);   // дуги концентричны: рама одной толщины

            var v = new List<Vector3>();
            var tri = new List<int>();
            float z0 = -depth * 0.5f, z1 = depth * 0.5f;
            var mid = new Vector2(0f, spring);
            for (int i = 0; i < outer.Count - 1; i++)
            {
                Vector3 o0 = outer[i], o1 = outer[i + 1], n0 = innerLine[i], n1 = innerLine[i + 1];
                Quad(v, tri, At(o0, z0), At(o1, z0), At(n1, z0), At(n0, z0), Vector3.back);
                Quad(v, tri, At(o0, z1), At(o1, z1), At(n1, z1), At(n0, z1), Vector3.forward);
                Quad(v, tri, At(o0, z0), At(o1, z0), At(o1, z1), At(o0, z1), (Vector2)(o0 + o1) * 0.5f - mid);
                Quad(v, tri, At(n0, z0), At(n1, z0), At(n1, z1), At(n0, z1), mid - (Vector2)(n0 + n1) * 0.5f);
            }
            var frame = SaveMesh("Arch_" + key, v.ToArray(), PlanarUV(v), tri.ToArray());

            // панель: веер из середины проёма, видна с обеих сторон
            var pv = new List<Vector3>();
            var pt = new List<int>();
            var centre = new Vector3(0f, spring * 0.6f, 0f);
            for (int i = 0; i < innerLine.Count; i++)
            {
                Vector3 p0 = At(innerLine[i], 0f), p1 = At(innerLine[(i + 1) % innerLine.Count], 0f);
                int k = pv.Count;
                pv.Add(centre); pv.Add(p0); pv.Add(p1);
                pv.Add(centre); pv.Add(p0); pv.Add(p1);
                bool front = Vector3.Dot(Vector3.Cross(p0 - centre, p1 - centre), Vector3.back) >= 0f;
                pt.AddRange(front ? new[] { k, k + 1, k + 2, k + 3, k + 5, k + 4 } : new[] { k, k + 2, k + 1, k + 3, k + 4, k + 5 });
            }
            var panel = SaveMesh("ArchPanel_" + key, pv.ToArray(), PlanarUV(pv), pt.ToArray());
            arches[key] = (frame, panel);
            return (frame, panel);
        }

        /// <summary>Контур: низ левой опоры → пята → дуга → вершина → дуга → правая пята → низ.</summary>
        static List<Vector2> ArchContour(float centreOffset, float radius, float spring, int segments)
        {
            float half = radius - centreOffset;
            float rise = Mathf.Sqrt(radius * radius - centreOffset * centreOffset);
            float apexAngle = Mathf.Atan2(rise, -centreOffset);
            var left = new List<Vector2>();
            for (int s = 1; s <= segments; s++)
            {
                float ang = Mathf.Lerp(Mathf.PI, apexAngle, s / (float)segments);
                left.Add(new Vector2(centreOffset + radius * Mathf.Cos(ang), spring + radius * Mathf.Sin(ang)));
            }
            var pts = new List<Vector2> { new(-half, 0f), new(-half, spring) };
            pts.AddRange(left);
            for (int s = left.Count - 2; s >= 0; s--)
                pts.Add(new Vector2(-left[s].x, left[s].y));
            pts.Add(new Vector2(half, spring));
            pts.Add(new Vector2(half, 0f));
            return pts;
        }

        static Vector3 At(Vector2 p, float z) => new(p.x, p.y, z);

        static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f)
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else
                t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }

        static Vector2[] PlanarUV(List<Vector3> v)
        {
            var uv = new Vector2[v.Count];
            for (int i = 0; i < v.Count; i++) uv[i] = new Vector2(v[i].x + v[i].z, v[i].y);
            return uv;
        }

        static Camera FindCamera(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
            {
                var cam = g.GetComponentInChildren<Camera>(true);
                if (cam != null) return cam;
            }
            return null;
        }

        static Material ClayMat(string name, Color color)
        {
            string path = $"{Env}/Materials/{name}.mat";
            var m = Load<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("OLAM/Clay Stylized") ?? Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- модели ----------

        static void PlaceAt(Scene scene, Transform root, string name, Vector3 pos, float yaw, float scale,
            params (string, Vector3, float)[] parts)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(root, false);
            holder.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            holder.transform.localScale = Vector3.one * scale;
            Place(scene, holder.transform, parts);
        }

        static (string, Vector3, float)[] Tulips() => new[]
        {
            ("tulip_greigii_a", new Vector3(-0.12f, 0f, 0f), 0f),
            ("tulip_greigii_b", new Vector3(0.10f, 0f, 0.08f), 120f),
            ("tulip_greigii_c", new Vector3(0.02f, 0f, -0.12f), 240f),
        };

        /// <summary>Модель на месте заглушки: капсула остаётся (сканер, карточка, коллайдер), её не видно.</summary>
        static void Swap(GameObject placeholder, params (string prefab, Vector3 offset, float yaw)[] parts)
            => SwapScaled(placeholder, 1f, parts);

        /// <summary>
        /// Как Swap, но с масштабом модели и посадкой на рельеф (ящерицы не уходят под песок на Y=0).
        /// </summary>
        static void SwapScaled(GameObject placeholder, float modelScale,
            params (string prefab, Vector3 offset, float yaw)[] parts)
        {
            if (placeholder == null) return;
            var old = placeholder.transform.Find("RodinModel");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // единый масштаб корня — иначе hitbox и модель «плавают»
            placeholder.transform.localScale = Vector3.one;
            var ground = OnGround(placeholder.transform.position);
            placeholder.transform.position = ground;

            var holder = new GameObject("RodinModel");
            holder.transform.SetParent(placeholder.transform, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            holder.transform.localScale = Vector3.one * Mathf.Max(0.1f, modelScale);

            float top = Place(placeholder.scene, holder.transform, parts);
            // Rodin pivot часто в центре — сажаем низ меша на землю
            SnapBottomToGround(placeholder.transform, allowTallRelief: false);
            foreach (var r in placeholder.GetComponents<MeshRenderer>())
                r.enabled = false;
            var beacon = placeholder.transform.Find("Beacon");
            if (beacon != null) Object.DestroyImmediate(beacon.gameObject);
            _ = top;
        }

        static void Preview(Scene scene, Transform root, string portal, float scale, params (string, Vector3, float)[] parts)
        {
            var target = Find(scene, portal);
            if (target == null) return;
            var holder = new GameObject("Preview_" + portal);
            holder.transform.SetParent(root, false);
            holder.transform.position = InFront(target.transform.position);
            holder.transform.localScale = Vector3.one * scale;
            Place(scene, holder.transform, parts);
        }

        // перед порталом, ближе к центру купола, на платформе (верх на 0,15 м)
        static Vector3 InFront(Vector3 portal)
        {
            var flat = new Vector3(portal.x, 0f, portal.z);
            return flat.normalized * (flat.magnitude - 0.9f) + Vector3.up * 0.15f;
        }

        static float Place(Scene scene, Transform parent, (string prefab, Vector3 offset, float yaw)[] parts)
        {
            float top = parent.position.y;
            foreach (var (prefab, offset, yaw) in parts)
            {
                var asset = Load<GameObject>(Prefabs + prefab + ".prefab");
                if (asset == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = offset;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    top = Mathf.Max(top, r.bounds.max.y);
            }
            return top;
        }

        static void Scatter(Scene scene, Transform root, Relief relief, System.Random rng, string prefab,
            int count, float rMin, float rMax, float sMin, float sMax)
        {
            var asset = Load<GameObject>(Prefabs + prefab + ".prefab");
            if (asset == null) return;
            var group = Group(root, "Decor_" + prefab);
            for (int i = 0; i < count; i++)
            {
                var p = RingPoint(rng, rMin, rMax);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                go.transform.SetParent(group, false);
                go.transform.position = new Vector3(p.x, Height(relief, p.x, p.y), p.y);
                go.transform.rotation = Quaternion.Euler(0f, Random01(rng) * 360f, 0f);
                go.transform.localScale = Vector3.one * Mathf.Lerp(sMin, sMax, Random01(rng));
                SnapBottomToGround(go.transform, allowTallRelief: true);
            }
        }

        static void TulipClumps(Scene scene, Transform root, System.Random rng, int count, float rMin, float rMax)
        {
            var group = Group(root, "Decor_tulips");
            for (int i = 0; i < count; i++)
            {
                var p = FreePoint(rng, rMin, rMax);
                var clump = new GameObject("Clump_" + i);
                clump.transform.SetParent(group, false);
                clump.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.y), Quaternion.Euler(0f, Random01(rng) * 360f, 0f));
                Place(scene, clump.transform, Tulips());
            }
        }

        // ---------- окружение ----------

        static void Ground(Scene scene, Transform root, string name, Relief relief, Material mat,
            bool hideBase = true, float y = 0f)
        {
            var mesh = ReliefMesh(name + "_Relief", relief);
            var go = new GameObject("Relief");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            if (!hideBase) return;
            // плоскость заготовки остаётся ради коллайдера, но её не видно: по центру рельеф ровный, на той же высоте
            foreach (var g in scene.GetRootGameObjects())
                if (g.name == "Ground" && g.TryGetComponent<MeshRenderer>(out var mr))
                    mr.enabled = false;
        }

        static void Atmosphere(Color fog, Color ambient, float start, float end)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
        }

        static void Grass(Transform root, System.Random rng, Material mat, int patches, float rMax,
            int blades, float radius, Vector2 height, float ringMin = 0f, float ringMax = 0f)
        {
            var group = Group(root, "Grass");
            for (int i = 0; i < patches; i++)
            {
                var p = ringMax > 0f ? RingPoint(rng, ringMin, ringMax) : FreePoint(rng, 0f, rMax);
                var go = new GameObject("GrassPatch_" + i);
                go.transform.SetParent(group, false);
                go.transform.position = new Vector3(p.x, 0f, p.y);
                var patch = go.AddComponent<GrassPatch>();
                var so = new SerializedObject(patch);
                so.FindProperty("grassMaterial").objectReferenceValue = mat;
                so.FindProperty("count").intValue = blades;
                so.FindProperty("radius").floatValue = radius;
                so.FindProperty("heightRange").vector2Value = height;
                so.FindProperty("widthRange").vector2Value = new Vector2(0.025f, 0.05f);
                so.FindProperty("seed").intValue = rng.Next(1, 9999);
                so.ApplyModifiedPropertiesWithoutUndo();
                patch.Rebuild();
            }
        }

        static void Rocks(Transform root, Relief relief, System.Random rng, int count, float rMin, float rMax, float sMin, float sMax)
        {
            var group = Group(root, "Rocks");
            for (int i = 0; i < count; i++)
            {
                var p = RingPoint(rng, rMin, rMax);
                var go = RockAt(group, new Vector3(p.x, Height(relief, p.x, p.y) - 0.1f, p.y), Mathf.Lerp(sMin, sMax, Random01(rng)), i);
                go.transform.rotation = Quaternion.Euler(0f, Random01(rng) * 360f, 0f);
            }
        }

        static GameObject RockAt(Transform parent, Vector3 pos, float scale, int variant)
        {
            var go = new GameObject("Rock");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = rocks[variant % rocks.Length];
            go.AddComponent<MeshRenderer>().sharedMaterial = Load<Material>("Assets/OLAM/Materials/Mat_Rock.mat");
            return go;
        }

        // ---------- рельеф и камни ----------

        static float Height(Relief r, float x, float z)
        {
            float d = Mathf.Sqrt(x * x + z * z);
            float blend = Mathf.SmoothStep(0f, 1f, (d - r.flat) / (r.flat * 1.5f));
            float n = Mathf.PerlinNoise(x * r.freq + r.seed * 13.1f, z * r.freq + r.seed * 7.7f);
            if (r.dunes) n = 1f - Mathf.Abs(n * 2f - 1f);
            float h = n * r.height * blend;
            if (r.ringHeight > 0f)
            {
                float ring = Mathf.SmoothStep(0f, 1f, (d - r.ringStart) / 30f);
                h += ring * r.ringHeight * (0.45f + 0.55f * Mathf.PerlinNoise(x * 0.025f + 5f, z * 0.025f + 9f));
            }
            if (r.riverWidth > 0f)
            {
                float k = Mathf.Abs(z - r.riverZ) / r.riverWidth;   // 0 — середина русла
                h = Mathf.Lerp(-0.9f, h, Mathf.SmoothStep(0f, 1f, k * 2f - 0.6f));
            }
            return h;
        }

        static Mesh ReliefMesh(string name, Relief r)
        {
            int n = r.res + 1;
            var v = new Vector3[n * n];
            var uv = new Vector2[n * n];
            float half = r.size * 0.5f;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = -half + r.size * i / r.res, z = -half + r.size * j / r.res;
                    v[j * n + i] = new Vector3(x, Height(r, x, z), z);
                    uv[j * n + i] = new Vector2(x, z) * 0.125f;
                }
            var t = new int[r.res * r.res * 6];
            int k = 0;
            for (int j = 0; j < r.res; j++)
                for (int i = 0; i < r.res; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    t[k++] = a; t[k++] = c; t[k++] = b;
                    t[k++] = b; t[k++] = c; t[k++] = d;
                }
            return SaveMesh(name, v, uv, t);
        }

        /// <summary>Камень: икосфера с шумом, приплюснутая, плоские грани (низкополигональный стиль).</summary>
        static Mesh RockMesh(string name, int seed)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g),
                new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1),
            };
            var faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int step = 0; step < 2; step++)
            {
                var cache = new Dictionary<long, int>();
                var next = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int m)) return m;
                    verts.Add((verts[a] + verts[b]) * 0.5f);
                    cache[key] = verts.Count - 1;
                    return verts.Count - 1;
                }
                for (int f = 0; f < faces.Count; f += 3)
                {
                    int a = faces[f], b = faces[f + 1], c = faces[f + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = next;
            }
            for (int i = 0; i < verts.Count; i++)
            {
                var p = verts[i].normalized;
                float noise = (Mathf.PerlinNoise(p.x * 1.7f + seed, p.y * 1.7f + seed * 0.37f)
                             + Mathf.PerlinNoise(p.y * 1.7f + seed * 0.71f, p.z * 1.7f + seed)
                             + Mathf.PerlinNoise(p.z * 1.7f + seed * 0.13f, p.x * 1.7f + seed * 0.53f)) / 3f;
                p *= 0.75f + 0.5f * noise;
                if (p.y < -0.25f) p.y = -0.25f + (p.y + 0.25f) * 0.25f;
                p.y *= 0.7f;
                verts[i] = p * 0.5f;
            }
            var v = new Vector3[faces.Count];
            var idx = new int[faces.Count];
            for (int f = 0; f < faces.Count; f += 3)
            {
                Vector3 a = verts[faces[f]], b = verts[faces[f + 1]], c = verts[faces[f + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (b, c) = (c, b);
                v[f] = a; v[f + 1] = b; v[f + 2] = c;
                idx[f] = f; idx[f + 1] = f + 1; idx[f + 2] = f + 2;
            }
            float minY = float.MaxValue;
            foreach (var p in v) minY = Mathf.Min(minY, p.y);
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i].y -= minY;
                uv[i] = new Vector2(v[i].x + v[i].y, v[i].z + v[i].y);
            }
            return SaveMesh(name, v, uv, idx);
        }

        static Mesh SaveMesh(string name, Vector3[] v, Vector2[] uv, int[] t)
        {
            string path = $"{Env}/Meshes/{name}.asset";
            var mesh = Load<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = t;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ---------- материалы ----------

        static Material GroundMat(string name, Color baseColor, Color shadow, float scale)
        {
            string path = $"{Env}/Materials/{name}.mat";
            // Poly Haven URP/Lit, если уже установлен (OLAM → Environment → Install Poly Haven Textures)
            var ph = PickPolyHavenGround(name);
            if (ph != null)
            {
                var existing = Load<Material>(path);
                if (existing == null)
                {
                    existing = new Material(ph) { name = name };
                    AssetDatabase.CreateAsset(existing, path);
                }
                else
                {
                    existing.shader = ph.shader;
                    existing.CopyPropertiesFromMaterial(ph);
                }
                // лёгкий tint биома поверх albedo
                if (existing.HasProperty("_BaseColor"))
                    existing.SetColor("_BaseColor", Color.Lerp(Color.white, baseColor, 0.25f));
                existing.enableInstancing = true;
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var m = Load<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("OLAM/Sand Ground") ?? Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_ShadowColor", shadow);
            m.SetFloat("_Scale", scale);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material PickPolyHavenGround(string envMatName)
        {
            string ph = envMatName switch
            {
                "Mat_Env_AdyrGround" => "Mat_PH_DryGround",
                "Mat_Env_TugaiGround" => "Mat_PH_ForestFloor",
                "Mat_Env_MountainGround" => "Mat_PH_RocksGround",
                "Mat_Env_HubYard" => "Mat_PH_BrickPaving",
                "Mat_Env_DesertSand" => "Mat_PH_SandDesert",
                _ when envMatName.Contains("Desert") => "Mat_PH_SandDesert",
                _ when envMatName.Contains("Adyr") => "Mat_PH_DryGround",
                _ when envMatName.Contains("Tugai") => "Mat_PH_ForestFloor",
                _ when envMatName.Contains("Mountain") => "Mat_PH_RocksGround",
                _ => null
            };
            if (ph == null) return null;
            return Load<Material>($"{Env}/Materials/PolyHaven/{ph}.mat");
        }

        static Material GrassMat(string name, Color baseColor, Color tip)
        {
            string path = $"{Env}/Materials/{name}.mat";
            var m = Load<Material>(path);
            if (m == null)
            {
                m = new Material(Load<Material>("Assets/OLAM/Materials/Mat_GrassChatkal.mat")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_TipColor", tip);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- снимки ----------

        static void Capture(Scene scene, string name)
        {
            Camera cam = null;
            foreach (var g in scene.GetRootGameObjects())
            {
                cam = g.GetComponentInChildren<Camera>(true);
                if (cam != null) break;
            }
            if (cam == null) return;

            var hidden = HideOtherScenes(scene);
            var overview = new GameObject("CaptureOverview").AddComponent<Camera>();
            try
            {
                PrepareCapture(scene);
                Shoot(cam, $"{CaptureDir}/{name}.png");
                overview.CopyFrom(cam);
                overview.transform.SetPositionAndRotation(new Vector3(0f, 7f, -18f), Quaternion.Euler(18f, 0f, 0f));
                Shoot(overview, $"{CaptureDir}/{name}_overview.png");
            }
            finally
            {
                Object.DestroyImmediate(overview.gameObject);
                foreach (var g in hidden) g.SetActive(true);
            }
        }

        /// <summary>Другие открытые сцены на время снимка прячутся; вернуть — SetActive(true) по списку.</summary>
        static List<GameObject> HideOtherScenes(Scene scene)
        {
            var hidden = new List<GameObject>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var other = SceneManager.GetSceneAt(i);
                if (other == scene || !other.isLoaded) continue;
                foreach (var g in other.GetRootGameObjects())
                    if (g.activeSelf) { g.SetActive(false); hidden.Add(g); }
            }
            return hidden;
        }

        /// <summary>Трава рисуется в LateUpdate (DrawMeshInstanced); в редакторе снимок его не вызывает — вызываем сами.</summary>
        internal static void PrepareCapture(Scene scene)
        {
            var lateUpdate = typeof(GrassPatch).GetMethod("LateUpdate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (var g in scene.GetRootGameObjects())
                foreach (var patch in g.GetComponentsInChildren<GrassPatch>())
                    lateUpdate?.Invoke(patch, null);
        }

        internal static void Shoot(Camera cam, string path)
        {
            var rt = new RenderTexture(1280, 720, 24);
            var prev = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = prev;
                RenderTexture.active = null;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        // ---------- служебное ----------

        internal static void InScene(string name, bool save, System.Action<Scene> body)
        {
            string path = $"Assets/OLAM/Scenes/{name}.unity";
            // File.Exists от cwd ломается при вызове из Pipeline — проверяем через AssetDatabase
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                Debug.LogWarning("OLAM Dressing: нет сцены " + path);
                return;
            }
            var scene = SceneManager.GetSceneByPath(path);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);   // RenderSettings и новые объекты — в этой сцене
            try
            {
                body(scene);
                if (save) EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (active.IsValid() && active != scene) SceneManager.SetActiveScene(active);
                if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static Transform NewRoot(Scene scene)
        {
            foreach (var g in scene.GetRootGameObjects())
                if (g.name == RootName) Object.DestroyImmediate(g);
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            return root.transform;
        }

        static Transform Group(Transform root, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            return g.transform;
        }

        static GameObject Find(Scene scene, string name)
        {
            foreach (var g in scene.GetRootGameObjects())
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            return null;
        }

        static float Random01(System.Random rng) => (float)rng.NextDouble();

        static Vector2 RingPoint(System.Random rng, float rMin, float rMax)
        {
            float a = Random01(rng) * Mathf.PI * 2f;
            float d = Mathf.Sqrt(Mathf.Lerp(rMin * rMin, rMax * rMax, Random01(rng)));
            return new Vector2(Mathf.Sin(a) * d, Mathf.Cos(a) * d);
        }

        // точка вне площадки с видами, фильтрами и порталом (x −2,4…3,2, z −2,2…4,4) и не у самой камеры (z < −6)
        static Vector2 FreePoint(System.Random rng, float rMin, float rMax)
        {
            for (int i = 0; i < 50; i++)
            {
                var p = RingPoint(rng, rMin, rMax);
                bool onStage = p.x > -2.4f && p.x < 3.2f && p.y > -2.2f && p.y < 4.4f;
                if (!onStage && p.y > -6f) return p;
            }
            return RingPoint(rng, Mathf.Max(rMin, 6f), rMax);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
