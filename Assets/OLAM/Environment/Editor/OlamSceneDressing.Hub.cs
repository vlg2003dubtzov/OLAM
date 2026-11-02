#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Olam.Core;
using Olam.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Olam.EditorTools
{
    /// <summary>
    /// Двор хаба — сад медресе по концепту автора (UI/Covers/Concepts/Hub_MadrasaGarden_concept.jpg):
    /// кирпичное мощение, хауз с фонтанчиком, вокруг арок-порталов три пештака с изразцами, по сторонам стены
    /// с нишами, скамьи и хумы, по углам цветники, на краях кадра фруктовые деревья, за стенами чинары и тополя,
    /// вдали горы, утреннее солнце. Всё строится кодом, текстуры рисуются здесь же: модели Rodin в хаб
    /// не ставим (решение автора). Камера хаба неподвижна, двор собран под её вид.
    /// </summary>
    public static partial class OlamSceneDressing
    {
        // камера хаба дальше и ниже прежней (0; 2; −4,5): над пештаками небо, под ними двор с хаузом
        static readonly Vector3 HubCamera = new(0f, 1.8f, -6f);
        static readonly Vector3 HubLookAt = new(0f, 1.45f, 2f);

        static readonly Color Cobalt = new(0.10f, 0.20f, 0.50f);
        static readonly Color Turquoise = new(0.20f, 0.62f, 0.64f);
        static readonly Color Cream = new(0.93f, 0.89f, 0.78f);

        [MenuItem("OLAM/Environment/Dress Hub")]
        public static void DressHubOnly()
        {
            EnsureFolder("Assets/OLAM", "Environment");
            EnsureFolder(Env, "Meshes");
            EnsureFolder(Env, "Materials");
            InScene("OlamHub", true, DressHub);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Environment: хаб оформлен — сад медресе");

            // снимки: вид камеры, вид сверху и меню поверх двора; шейдеры компилируются сразу, без заглушек
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Directory.CreateDirectory(CaptureDir);
                // первый кадр после открытия сцены путает материалы — снимаем дважды, второй перезаписывает
                InScene("OlamHub", false, scene =>
                {
                    Capture(scene, "OlamHub");
                    Capture(scene, "OlamHub");
                });
                OlamMenuUiBuilder.CaptureMenu();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        // ---------- свет, небо, камера ----------

        static void HubLight(Scene scene, Transform root)
        {
            var cam = FindCamera(scene);
            if (cam != null)
            {
                SetPose(cam.transform, HubCamera, Quaternion.LookRotation(HubLookAt - HubCamera));
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
            foreach (var g in scene.GetRootGameObjects())
                foreach (var light in g.GetComponentsInChildren<Light>(true))
                {
                    if (light.type != LightType.Directional) continue;
                    // утреннее солнце слева из-за спины: лица пештаков освещены, тени деревьев ложатся во двор
                    SetPose(light.transform, light.transform.position, Quaternion.Euler(38f, 40f, 0f));
                    light.color = new Color(1f, 0.87f, 0.7f);
                    light.intensity = 1.6f;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 0.8f;
                    RenderSettings.sun = light;
                }

            RenderSettings.skybox = SkyMat();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.66f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.62f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.30f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // дымка: деревья за стенами (до 16 м) чистые, горы в 60–85 м уходят в голубоватую даль
            RenderSettings.fogColor = new Color(0.74f, 0.79f, 0.84f);
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 120f;
            DynamicGI.UpdateEnvironment();
            HubPostFx(root);
        }

        /// <summary>Transform корневого объекта добавочно открытой сцены — через SerializedObject, как у подписей.</summary>
        static void SetPose(Transform t, Vector3 position, Quaternion rotation)
        {
            var so = new SerializedObject(t);
            so.FindProperty("m_LocalPosition").vector3Value =
                t.parent != null ? t.parent.InverseTransformPoint(position) : position;
            so.FindProperty("m_LocalRotation").quaternionValue =
                t.parent != null ? Quaternion.Inverse(t.parent.rotation) * rotation : rotation;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material SkyMat()
        {
            string path = $"{Env}/Materials/Mat_Hub_Sky.mat";
            var m = Load<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Skybox/Procedural")) { name = "Mat_Hub_Sky" };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", 0.85f);
            m.SetColor("_SkyTint", new Color(0.5f, 0.62f, 0.8f));
            m.SetColor("_GroundColor", new Color(0.55f, 0.5f, 0.45f));
            m.SetFloat("_Exposure", 1.2f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Мягкое свечение светлого (обложка под курсором светится), лёгкая виньетка и насыщенность.</summary>
        static void HubPostFx(Transform root)
        {
            EnsureFolder(Env, "Profiles");
            string path = $"{Env}/Profiles/Hub_PostFx.asset";
            var profile = Load<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            var bloom = Effect<Bloom>(profile);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.65f);
            var vignette = Effect<Vignette>(profile);
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.45f);
            var color = Effect<ColorAdjustments>(profile);
            color.saturation.Override(6f);
            color.contrast.Override(5f);
            EditorUtility.SetDirty(profile);

            var go = new GameObject("PostFx");
            go.transform.SetParent(root, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var effect)) return effect;
            effect = profile.Add<T>(true);
            effect.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }

        // ---------- двор ----------

        static void HubCourtyard(Transform root, List<(ScenePortal, Renderer, SpaceInfo)> covered, HubMats m)
        {
            var group = Group(root, "Courtyard");
            var bench = BenchMesh();
            var khumBig = KhumMesh("Hub_Khum_A", 0.78f, 0.3f);
            var khumSmall = KhumMesh("Hub_Khum_B", 0.46f, 0.19f);
            foreach (var (_, panel, _) in covered)
            {
                var arch = panel.transform.parent;
                arch.GetComponent<MeshRenderer>().sharedMaterial = m.turquoise;
                float x = arch.position.x;
                Pishtaq(group, arch, Mathf.Abs(x) < 0.5f ? 0 : (int)Mathf.Sign(x), m, bench, khumBig, khumSmall);
            }
            Hauz(group, new Vector3(0f, 0f, 0.2f), m);
            FlowerBed(group, new Vector3(-3.7f, 0f, -2.6f), m, 1);
            FlowerBed(group, new Vector3(3.7f, 0f, -2.6f), m, 2);
            HubTrees(group, m);
        }

        /// <summary>
        /// Пештак вокруг арки портала, в её осях: лицо в изразцах, кобальтовая рамка, плашка под подписью
        /// над аркой, каменный цоколь, карниз и бирюзовые колонки по углам. Боковой (side −1 / +1)
        /// продолжает наружу стена с нишей, скамьёй и хумами; у центрального (0) — два малых хума.
        /// </summary>
        static void Pishtaq(Transform parent, Transform arch, int side, HubMats m, Mesh bench, Mesh khumBig, Mesh khumSmall)
        {
            var frame = arch.GetComponent<MeshFilter>().sharedMesh.bounds;
            float a = frame.max.x, h = frame.max.y, d = frame.size.z;
            float halfW = a + 0.55f, top = h + 0.9f;
            float zf = -d * 0.5f + 0.03f, zb = d * 0.5f + 0.12f;   // лицо на 3 см глубже рамки арки
            string key = $"{a * 2f:F2}x{h:F2}".Replace(',', '.');
            var pose = arch.rotation;
            string id = arch.name.Replace("Arch_", "");
            Vector3 At(float x, float y, float z) => arch.TransformPoint(new Vector3(x, y, z));

            Piece(parent, "Pishtaq_" + id, PishtaqMesh("Hub_Pishtaq_" + key, a, h, halfW, top, zf, zb), arch.position, pose,
                m.plaster, m.tile, m.cobalt, m.cream, m.turquoise, m.stone);
            if (side == 0)
            {
                foreach (float x in new[] { -(a + halfW) * 0.5f, (a + halfW) * 0.5f })
                    Piece(parent, "Khum", khumSmall, At(x, 0f, zf - 0.35f), pose, m.clay, m.soil);
                return;
            }

            const float length = 3f;
            float zw = zf + 0.04f, xn = side * (halfW + length * 0.5f);
            Piece(parent, "Wall_" + id,
                PishtaqWallMesh($"Hub_PishtaqWall_{key}_{(side < 0 ? "L" : "R")}",
                    side < 0 ? -halfW - length : halfW, side < 0 ? -halfW : halfW + length, zw, zb, 3f),
                arch.position, pose, m.plaster, m.tile, m.turquoise, m.stone);
            var (nicheFrame, nichePanel) = ArchMeshes(1.2f, 2f);
            var niche = Piece(parent, "Niche_" + id, nicheFrame, At(xn, 0.42f, zw - 0.02f), pose, m.plasterLight);
            Piece(niche.transform, "Panel", nichePanel, niche.transform.position, pose, m.tile);
            Piece(parent, "Bench", bench, At(xn, 0f, zw - 0.55f), pose, m.wood);
            Piece(parent, "Khum", khumBig, At(side * (halfW + 0.4f), 0f, zf - 0.42f), pose, m.clay, m.soil);
            Piece(parent, "Khum", khumSmall, At(xn + side * 0.95f, 0f, zw - 0.5f), pose * Quaternion.Euler(0f, 40f, 0f),
                m.clay, m.soil);
        }

        /// <summary>Подсетки: 0 штукатурка, 1 изразцы, 2 кобальт, 3 светлые линии, 4 бирюза, 5 камень.</summary>
        static Mesh PishtaqMesh(string name, float a, float h, float halfW, float top, float zf, float zb)
        {
            float spring = h - a * Mathf.Sqrt(3f);
            // верх проёма — внешний контур рамки арки: дуги радиусом 2a с центрами в (±a; пята)
            float ArchY(float x) => Mathf.Abs(x) >= a ? spring
                : spring + Mathf.Sqrt(Mathf.Max(0f, 4f * a * a - (a + Mathf.Abs(x)) * (a + Mathf.Abs(x))));
            var kit = new Kit(6);

            // лицо: простенки до пяты и полосы над проёмом; вершина и края проёма — узлы разбиения
            kit.Quad(1, new(-halfW, 0f, zf), new(-a, 0f, zf), new(-a, spring, zf), new(-halfW, spring, zf), Vector3.back);
            kit.Quad(1, new(a, 0f, zf), new(halfW, 0f, zf), new(halfW, spring, zf), new(a, spring, zf), Vector3.back);
            var xs = new List<float>();
            for (int i = 0; i <= 4; i++) xs.Add(Mathf.Lerp(-halfW, -a, i / 4f));
            for (int i = 1; i <= 12; i++) xs.Add(Mathf.Lerp(-a, 0f, i / 12f));
            for (int i = 1; i <= 12; i++) xs.Add(Mathf.Lerp(0f, a, i / 12f));
            for (int i = 1; i <= 4; i++) xs.Add(Mathf.Lerp(a, halfW, i / 4f));
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float x0 = xs[i], x1 = xs[i + 1];
                kit.Quad(1, new(x0, ArchY(x0), zf), new(x1, ArchY(x1), zf), new(x1, top, zf), new(x0, top, zf), Vector3.back);
            }
            kit.Quad(0, new(-halfW, 0f, zf), new(-halfW, 0f, zb), new(-halfW, top, zb), new(-halfW, top, zf), Vector3.left);
            kit.Quad(0, new(halfW, 0f, zf), new(halfW, 0f, zb), new(halfW, top, zb), new(halfW, top, zf), Vector3.right);
            kit.Quad(0, new(-halfW, top, zf), new(halfW, top, zf), new(halfW, top, zb), new(-halfW, top, zb), Vector3.up);
            kit.Quad(0, new(-halfW, 0f, zb), new(halfW, 0f, zb), new(halfW, top, zb), new(-halfW, top, zb), Vector3.forward);

            const float band = 0.18f, line = 0.03f, plinth = 0.42f;
            float zBand = zf - 0.025f, zLine = zf - 0.015f;
            kit.Box(new(-halfW, plinth, zBand), new(-halfW + band, top, zf), 2);
            kit.Box(new(halfW - band, plinth, zBand), new(halfW, top, zf), 2);
            kit.Box(new(-halfW + band, top - band, zBand), new(halfW - band, top, zf), 2);
            kit.Box(new(-halfW + band, plinth, zLine), new(-halfW + band + line, top - band, zf), 3);
            kit.Box(new(halfW - band - line, plinth, zLine), new(halfW - band, top - band, zf), 3);
            kit.Box(new(-halfW + band + line, top - band - line, zLine), new(halfW - band - line, top - band, zf), 3);

            // плашка: подпись портала стоит на 0,38 м выше вершины арки, белым по кобальту
            float py0 = h + 0.14f, py1 = h + 0.62f, px = a + 0.2f, zPlaque = zf - 0.03f, zEdge = zPlaque - 0.005f;
            kit.Box(new(-px, py0, zPlaque), new(px, py1, zf), 2);
            kit.Box(new(-px - line, py0 - line, zEdge), new(px + line, py0, zf), 3);
            kit.Box(new(-px - line, py1, zEdge), new(px + line, py1 + line, zf), 3);
            kit.Box(new(-px - line, py0, zEdge), new(-px, py1, zf), 3);
            kit.Box(new(px, py0, zEdge), new(px + line, py1, zf), 3);

            kit.Box(new(-halfW - 0.02f, 0f, zf - 0.04f), new(-a, plinth, zb), 5);
            kit.Box(new(a, 0f, zf - 0.04f), new(halfW + 0.02f, plinth, zb), 5);
            kit.Box(new(-halfW - 0.06f, top, zf - 0.07f), new(halfW + 0.06f, top + 0.1f, zb), 4);
            foreach (float x in new[] { -halfW, halfW })
            {
                kit.Cylinder(4, new Vector3(x, 0f, zf - 0.02f), 0.1f, 0f, top + 0.32f, 12);
                kit.Cone(5, new Vector3(x, 0f, zf - 0.02f), 0.13f, top + 0.32f, top + 0.6f, 12);
            }
            return kit.Save(name);
        }

        /// <summary>Стена от пештака наружу: штукатурка, каменный цоколь, изразцовый фриз под бирюзовым карнизом.</summary>
        static Mesh PishtaqWallMesh(string name, float x0, float x1, float zw, float zb, float height)
        {
            var kit = new Kit(4);   // 0 штукатурка, 1 изразцы, 2 бирюза, 3 камень
            kit.Box(new(x0, 0f, zw), new(x1, height, zb), 0);
            kit.Box(new(x0, 0f, zw - 0.03f), new(x1, 0.42f, zb), 3);
            kit.Quad(1, new(x0, height - 0.45f, zw - 0.005f), new(x1, height - 0.45f, zw - 0.005f),
                new(x1, height - 0.15f, zw - 0.005f), new(x0, height - 0.15f, zw - 0.005f), Vector3.back);
            kit.Box(new(x0 - 0.04f, height, zw - 0.06f), new(x1 + 0.04f, height + 0.09f, zb), 2);
            return kit.Save(name);
        }

        static void Hauz(Transform parent, Vector3 centre, HubMats m)
        {
            const float hx = 1.8f, hz = 1.1f, rim = 0.24f, rimHeight = 0.22f, water = 0.15f;
            var stone = new Kit(1);
            stone.Box(new(-hx, 0f, -hz), new(hx, rimHeight, -hz + rim), 0);
            stone.Box(new(-hx, 0f, hz - rim), new(hx, rimHeight, hz), 0);
            stone.Box(new(-hx, 0f, -hz + rim), new(-hx + rim, rimHeight, hz - rim), 0);
            stone.Box(new(hx - rim, 0f, -hz + rim), new(hx, rimHeight, hz - rim), 0);
            stone.Cylinder(0, Vector3.zero, 0.09f, 0f, 0.34f, 12);      // ножка фонтанчика
            stone.Cylinder(0, Vector3.zero, 0.24f, 0.34f, 0.4f, 16);    // чаша
            Piece(parent, "Hauz", stone.Save("Hub_Hauz"), centre, Quaternion.identity, m.stone);

            var surface = new Kit(1);
            surface.Quad(0, new(-hx + rim, water, -hz + rim), new(hx - rim, water, -hz + rim),
                new(hx - rim, water, hz - rim), new(-hx + rim, water, hz - rim), Vector3.up);
            var pool = Piece(parent, "Hauz_Water", surface.Save("Hub_HauzWater"), centre, Quaternion.identity, m.water);
            pool.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var jet = new Kit(1);
            jet.Cone(0, Vector3.zero, 0.035f, 0.4f, 0.78f, 10);
            var spout = Piece(parent, "Hauz_Jet", jet.Save("Hub_HauzJet"), centre, Quaternion.identity, m.jet);
            spout.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void FlowerBed(Transform parent, Vector3 centre, HubMats m, int seed)
        {
            const float hx = 0.8f, hz = 0.55f, border = 0.1f, borderHeight = 0.18f, soil = 0.13f;
            var rng = new System.Random(seed * 101);
            var kit = new Kit(4 + m.flowers.Length);   // 0 бортик, 1 земля, 2–3 листва, дальше цветы
            kit.Box(new(-hx, 0f, -hz), new(hx, borderHeight, -hz + border), 0);
            kit.Box(new(-hx, 0f, hz - border), new(hx, borderHeight, hz), 0);
            kit.Box(new(-hx, 0f, -hz + border), new(-hx + border, borderHeight, hz - border), 0);
            kit.Box(new(hx - border, 0f, -hz + border), new(hx, borderHeight, hz - border), 0);
            kit.Quad(1, new(-hx + border, soil, -hz + border), new(hx - border, soil, -hz + border),
                new(hx - border, soil, hz - border), new(-hx + border, soil, hz - border), Vector3.up);
            for (int i = 0; i < 7; i++)
            {
                var p = new Vector3(Mathf.Lerp(-hx + 0.25f, hx - 0.25f, Random01(rng)), soil, Mathf.Lerp(-hz + 0.25f, hz - 0.25f, Random01(rng)));
                float r = 0.13f + 0.1f * Random01(rng);
                kit.Blob(Random01(rng) < 0.5f ? 2 : 3, p + Vector3.up * (r * 0.6f), new Vector3(r, r * 0.8f, r), seed * 13 + i, 1);
            }
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(Mathf.Lerp(-hx + 0.15f, hx - 0.15f, Random01(rng)), soil + 0.15f + 0.22f * Random01(rng),
                    Mathf.Lerp(-hz + 0.15f, hz - 0.15f, Random01(rng)));
                kit.Blob(4 + rng.Next(m.flowers.Length), p, Vector3.one * (0.035f + 0.025f * Random01(rng)), i, 0, 0.2f);
            }
            var mats = new List<Material> { m.clay, m.soil, m.leafDark, m.leafLight };
            mats.AddRange(m.flowers);
            Piece(parent, "FlowerBed_" + seed, kit.Save("Hub_FlowerBed_" + seed), centre,
                Quaternion.Euler(0f, seed * 17f, 0f), mats.ToArray());
        }

        static Mesh BenchMesh()
        {
            const float hl = 0.65f, hd = 0.2f;
            var kit = new Kit(1);
            kit.Box(new(-hl, 0.36f, -hd), new(hl, 0.43f, hd), 0);
            kit.Box(new(-hl + 0.06f, 0f, -hd + 0.04f), new(-hl + 0.16f, 0.36f, hd - 0.04f), 0);
            kit.Box(new(hl - 0.16f, 0f, -hd + 0.04f), new(hl - 0.06f, 0.36f, hd - 0.04f), 0);
            return kit.Save("Hub_Bench");
        }

        /// <summary>Хум — глиняный кувшин: тело вращения, горло закрыто тёмным кругом, чтобы не было видно насквозь.</summary>
        static Mesh KhumMesh(string name, float height, float belly)
        {
            var kit = new Kit(2);   // 0 глина, 1 темнота в горле
            kit.Lathe(0, new List<Vector2>
            {
                new(belly * 0.45f, 0f), new(belly * 0.8f, height * 0.12f), new(belly, height * 0.42f),
                new(belly * 0.88f, height * 0.7f), new(belly * 0.5f, height * 0.88f), new(belly * 0.42f, height * 0.95f),
                new(belly * 0.5f, height), new(belly * 0.38f, height * 0.99f),
            }, 18);
            kit.Disc(1, new Vector3(0f, height * 0.96f, 0f), belly * 0.4f, 18);
            return kit.Save(name);
        }

        // ---------- деревья ----------

        struct TreeShape
        {
            public float height, radius, crown;
            public Vector3 lean, crownScale;
            public int blobs, fruits, branches;
            public bool flatBottom, fill;   // fill — шары по всему объёму кроны, а не по её поверхности (тополь)
        }

        static void HubTrees(Transform parent, HubMats m)
        {
            var mats = new[] { m.bark, m.leafDark, m.leafLight, m.fruit };
            // фруктовые деревья по краям кадра: кроны над стенами с нишами, как на концепте
            var fruit = new TreeShape
            {
                height = 2.4f, radius = 0.12f, crown = 1.6f, crownScale = new(1.25f, 0.7f, 1.2f),
                blobs = 13, fruits = 22, branches = 4, flatBottom = true, lean = new(1f, 0f, 0.25f),
            };
            Tree(parent, "Fruit_L", fruit, 101, new Vector3(-6.3f, 0f, -1.9f), mats);
            fruit.lean = new Vector3(-1f, 0f, 0.25f);
            Tree(parent, "Fruit_R", fruit, 102, new Vector3(6.4f, 0f, -2.2f), mats);

            // за стенами — чинары и пирамидальные тополя
            var chinar = new TreeShape
            {
                height = 5.5f, radius = 0.32f, crown = 2.8f, crownScale = new(1.15f, 0.8f, 1.15f),
                blobs = 18, branches = 5, flatBottom = true,
            };
            var chinars = new[] { new Vector3(-8.5f, 0f, 13f), new Vector3(1f, 0f, 15.5f), new Vector3(8.8f, 0f, 13.5f) };
            for (int i = 0; i < chinars.Length; i++)
            {
                chinar.lean = new Vector3((i - 1) * 0.4f, 0f, 0.2f);
                Tree(parent, "Chinar_" + i, chinar, 201 + i, chinars[i], mats);
            }
            var poplar = new TreeShape
            {
                height = 2.8f, radius = 0.15f, crown = 0.9f, crownScale = new(1f, 5.5f, 1f), blobs = 22, fill = true,
            };
            var poplars = new[]
            {
                new Vector3(-3.6f, 0f, 6.4f), new Vector3(3.2f, 0f, 6.8f), new Vector3(-10.5f, 0f, 4f), new Vector3(10.8f, 0f, 3.6f),
            };
            for (int i = 0; i < poplars.Length; i++)
                Tree(parent, "Poplar_" + i, poplar, 301 + i, poplars[i], mats);
        }

        static void Tree(Transform parent, string name, TreeShape shape, int seed, Vector3 position, Material[] mats) =>
            Piece(parent, "Tree_" + name, TreeMesh("Hub_Tree_" + name, shape, seed), position, Quaternion.identity, mats);

        /// <summary>Подсетки: 0 кора, 1 тёмная листва, 2 светлая (верх кроны), 3 плоды.</summary>
        static Mesh TreeMesh(string name, TreeShape t, int seed)
        {
            var rng = new System.Random(seed);
            var kit = new Kit(4);
            var bend = new Vector3(t.lean.x * 0.3f, t.height * 0.5f, t.lean.z * 0.3f);
            var tip = new Vector3(t.lean.x, t.height, t.lean.z);
            Vector3 Trunk(float s) => 2f * (1f - s) * s * bend + s * s * tip;
            kit.Tube(0, Trunk, s => t.radius * (1f - 0.5f * s) * (1f + 0.35f * Mathf.Max(0f, 1f - s * 12f)), 10, 9);

            var crown = tip + Vector3.up * (t.crown * t.crownScale.y * 0.3f);
            var blobs = new List<(Vector3 centre, float radius)>();
            for (int i = 0; i < t.blobs; i++)
            {
                var dir = i == 0 ? Vector3.zero : RandomDir(rng);
                if (t.fill) dir *= Mathf.Pow(Random01(rng), 1f / 3f);
                if (t.flatBottom) dir.y = Mathf.Abs(dir.y) * 0.9f - 0.15f;
                var c = crown + Vector3.Scale(dir, t.crownScale) * (t.crown * 0.6f);
                float r = t.crown * (0.42f + 0.22f * Random01(rng));
                blobs.Add((c, r));
                bool upper = c.y >= crown.y - 0.1f * t.crown * t.crownScale.y;
                kit.Blob(upper && Random01(rng) < 0.8f ? 2 : 1, c, new Vector3(r, r * 0.85f, r), seed * 31 + i, 2);
            }
            for (int i = 0; i < t.branches && blobs.Count > 1; i++)
            {
                var start = Trunk(0.55f + 0.35f * Random01(rng));
                var end = blobs[1 + rng.Next(blobs.Count - 1)].centre;
                var mid = Vector3.Lerp(start, end, 0.5f) + Vector3.up * 0.25f;
                kit.Tube(0, s => (1f - s) * (1f - s) * start + 2f * (1f - s) * s * mid + s * s * end,
                    s => t.radius * Mathf.Lerp(0.5f, 0.18f, s), 5, 6);
            }
            for (int i = 0; i < t.fruits && blobs.Count > 1; i++)
            {
                var (c, r) = blobs[1 + rng.Next(blobs.Count - 1)];
                var dir = RandomDir(rng);
                dir.y = dir.y * 0.6f - 0.25f;
                kit.Blob(3, c + dir.normalized * (r * 0.93f), Vector3.one * 0.065f, seed + i, 1, 0.1f);
            }
            return kit.Save(name);
        }

        static Vector3 RandomDir(System.Random rng)
        {
            for (int i = 0; i < 20; i++)
            {
                var p = new Vector3(Random01(rng) * 2f - 1f, Random01(rng) * 2f - 1f, Random01(rng) * 2f - 1f);
                if (p.sqrMagnitude > 0.05f && p.sqrMagnitude <= 1f) return p.normalized;
            }
            return Vector3.up;
        }

        // ---------- материалы и текстуры ----------

        sealed class HubMats
        {
            public Material paving, plaster, plasterLight, tile, cobalt, turquoise, cream, stone, water, jet,
                wood, bark, leafDark, leafLight, fruit, clay, soil;
            public Material[] flowers;
        }

        static HubMats HubMaterials()
        {
            EnsureFolder(Env, "Textures");
            var (paving, pavingNormal) = HubPattern("Hub_Paving", 1024, Paving, 0.005f);
            var (tiles, tilesNormal) = HubPattern("Hub_Tiles", 512, Tiles, 0.004f);
            var noise = HubNoise("Hub_Noise", 512);
            var ripples = HubRipples("Hub_Ripples_N", 256);
            return new HubMats
            {
                // UV сеток двора — метры; у плоскости Hub_Floor (30 м) UV 0…1, поэтому мощение повторено 25 раз — по 1,2 м
                paving = HubLit("Mat_Hub_Paving", Color.white, 0.22f, paving, pavingNormal, 25f),
                tile = HubLit("Mat_Hub_Tile", Color.white, 0.55f, tiles, tilesNormal, 1f / 0.9f),
                plaster = HubLit("Mat_Hub_Plaster", new Color(0.88f, 0.6f, 0.47f), 0.1f, noise, null, 0.5f),
                plasterLight = HubLit("Mat_Hub_PlasterLight", new Color(0.95f, 0.75f, 0.6f), 0.12f, noise, null, 0.5f),
                cobalt = HubLit("Mat_Hub_Cobalt", Cobalt, 0.6f),
                turquoise = HubLit("Mat_Hub_Turquoise", Turquoise, 0.6f),
                cream = HubLit("Mat_Hub_Cream", Cream, 0.4f),
                stone = HubLit("Mat_Hub_Stone", new Color(0.9f, 0.86f, 0.78f), 0.2f, noise, null, 1f),
                water = HubLit("Mat_Hub_Water", new Color(0.22f, 0.5f, 0.52f), 0.9f, null, ripples, 1.25f),
                jet = HubGlass("Mat_Hub_WaterJet", new Color(0.85f, 0.95f, 1f, 0.5f)),
                wood = HubLit("Mat_Hub_Wood", new Color(0.55f, 0.36f, 0.22f), 0.2f, noise, null, 2f),
                bark = HubLit("Mat_Hub_Bark", new Color(0.42f, 0.33f, 0.26f), 0.1f, noise, null, 1.5f),
                leafDark = HubLit("Mat_Hub_LeafDark", new Color(0.16f, 0.31f, 0.11f), 0.15f),
                leafLight = HubLit("Mat_Hub_LeafLight", new Color(0.34f, 0.52f, 0.17f), 0.15f),
                fruit = HubLit("Mat_Hub_Fruit", new Color(0.66f, 0.11f, 0.1f), 0.45f),
                clay = HubLit("Mat_Hub_Clay", new Color(0.86f, 0.52f, 0.33f), 0.25f, noise, null, 2f),
                soil = HubLit("Mat_Hub_Soil", new Color(0.33f, 0.24f, 0.17f), 0.05f, noise, null, 2f),
                flowers = new[]
                {
                    HubLit("Mat_Hub_FlowerRed", new Color(0.86f, 0.16f, 0.2f), 0.3f),
                    HubLit("Mat_Hub_FlowerPink", new Color(0.95f, 0.56f, 0.7f), 0.3f),
                    HubLit("Mat_Hub_FlowerWhite", new Color(0.95f, 0.93f, 0.88f), 0.3f),
                    HubLit("Mat_Hub_FlowerYellow", new Color(0.97f, 0.8f, 0.26f), 0.3f),
                },
            };
        }

        static Material HubLit(string name, Color color, float smoothness, Texture2D map = null, Texture2D normal = null, float tile = 1f)
        {
            string path = $"{Env}/Materials/{name}.mat";
            var m = Load<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", map);
            m.SetTextureScale("_BaseMap", Vector2.one * tile);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BumpMap", normal);
            if (normal != null) m.EnableKeyword("_NORMALMAP");
            else m.DisableKeyword("_NORMALMAP");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material HubGlass(string name, Color color)
        {
            var m = HubLit(name, color, 0.9f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            return m;
        }

        /// <summary>Кирпичное мощение «корзинкой»: блоки по два кирпича, соседние повёрнуты на 90°; текстура — 1,2 м.</summary>
        static (Color albedo, float height) Paving(float u, float v)
        {
            const int blocks = 4;
            const float joint = 0.045f;   // шов, в долях блока
            float bu = u * blocks, bv = v * blocks;
            int bx = Mathf.FloorToInt(bu), by = Mathf.FloorToInt(bv);
            float fu = bu - bx, fv = bv - by;
            bool horizontal = ((bx + by) & 1) == 0;
            float across = horizontal ? fv : fu, along = horizontal ? fu : fv;
            int half = across < 0.5f ? 0 : 1;
            float k = across * 2f - half;
            float edge = Mathf.Min(Mathf.Min(k, 1f - k) * 0.5f, Mathf.Min(along, 1f - along));
            float tone = Hash(bx * 2 + half, by, 11), warm = Hash(bx * 2 + half, by, 17);
            var brick = Color.Lerp(new Color(0.56f, 0.34f, 0.26f), new Color(0.7f, 0.46f, 0.35f), tone);
            if (warm > 0.84f) brick = Color.Lerp(brick, new Color(0.78f, 0.6f, 0.42f), 0.6f);
            float grain = TileFbm(u, v, 24, 5);
            brick *= (0.9f + 0.2f * grain) * Mathf.Lerp(0.82f, 1f, Step(0f, 0.06f, edge));   // края стёрты
            var mortar = new Color(0.66f, 0.58f, 0.48f) * (0.9f + 0.2f * TileFbm(u, v, 48, 9));
            float inBrick = Step(joint * 0.5f, joint * 0.5f + 0.01f, edge);
            float height = inBrick * (0.85f + 0.15f * Step(0f, 0.08f, edge)) + 0.05f * grain;
            var albedo = Color.Lerp(mortar, brick, inBrick);
            albedo.a = 1f;
            return (albedo, height);
        }

        /// <summary>
        /// Изразцы: кобальтовые восьмиконечные звёзды с бирюзовой серединой, между ними бирюзовые кресты
        /// с охристым ромбиком, светлые швы. Звезда — квадрат и ромб; по две звезды на сторону текстуры (0,9 м).
        /// </summary>
        static (Color albedo, float height) Tiles(float u, float v)
        {
            const float period = 0.5f, r = 0.25f, line = 0.012f;
            float x = Frac(u / period) * period, y = Frac(v / period) * period;
            float sx = x > period * 0.5f ? x - period : x, sy = y > period * 0.5f ? y - period : y;   // от ближайшей звезды
            float Star(float qx, float qy, float radius)
            {
                qx = Mathf.Abs(qx);
                qy = Mathf.Abs(qy);
                return Mathf.Min(Mathf.Max(qx, qy) - radius / Mathf.Sqrt(2f), (qx + qy - radius) / Mathf.Sqrt(2f));
            }
            float star = Star(sx, sy, r), core = Star(sx, sy, r * 0.52f);
            float diamond = Mathf.Abs(x - period * 0.5f) + Mathf.Abs(y - period * 0.5f) - 0.035f;
            int cell = Mathf.FloorToInt(u / period) * 31 + Mathf.FloorToInt(v / period) * 17;
            float glaze = 0.94f + 0.06f * TileFbm(u, v, 16, 21) + 0.04f * (Hash(cell, 1, 5) - 0.5f);
            Color c = star < 0f
                ? (core < 0f ? (core < -0.012f ? Turquoise : Cream) : Cobalt)
                : (diamond < 0f ? new Color(0.86f, 0.64f, 0.3f) : new Color(0.28f, 0.66f, 0.68f));
            float inTile = Step(line * 0.4f, line, Mathf.Abs(star));
            var albedo = Color.Lerp(new Color(0.9f, 0.87f, 0.78f), c * glaze, inTile);
            albedo.a = 1f;
            return (albedo, inTile);
        }

        static (Texture2D albedo, Texture2D normal) HubPattern(string name, int size,
            System.Func<float, float, (Color, float)> pattern, float bump)
        {
            var albedo = new Color32[size * size];
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var (c, h) = pattern((x + 0.5f) / size, (y + 0.5f) / size);
                    albedo[y * size + x] = c;
                    height[y * size + x] = h;
                }
            return (SavePng(name, size, albedo, false), SavePng(name + "_N", size, HeightNormals(height, size, bump), true));
        }

        static Texture2D HubNoise(string name, int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    float g = 0.82f + 0.18f * (TileFbm(u, v, 8, 31) * 0.6f + TileFbm(u, v, 32, 37) * 0.4f);
                    px[y * size + x] = new Color(g, g, g, 1f);
                }
            return SavePng(name, size, px, false);
        }

        /// <summary>Рябь на воде хауза: синусоиды с целыми частотами (бесшовно) и немного шума.</summary>
        static Texture2D HubRipples(string name, int size)
        {
            var height = new float[size * size];
            const float tau = Mathf.PI * 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    height[y * size + x] = 0.25f * Mathf.Sin(tau * (3f * u + v)) + 0.15f * Mathf.Sin(tau * (-2f * u + 4f * v) + 1.3f)
                        + 0.1f * Mathf.Sin(tau * (5f * u - 3f * v) + 2.1f) + 0.1f * TileFbm(u, v, 8, 41);
                }
            return SavePng(name, size, HeightNormals(height, size, 0.05f), true);
        }

        /// <summary>Карта нормалей по высотам (бесшовно, с переходом через край); bump — высота рельефа к размеру текстуры.</summary>
        static Color32[] HeightNormals(float[] height, int size, float bump)
        {
            float H(int i, int j) => height[(j + size) % size * size + (i + size) % size];
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (H(x - 1, y) - H(x + 1, y)) * size * 0.5f * bump;
                    float dy = (H(x, y - 1) - H(x, y + 1)) * size * 0.5f * bump;
                    var n = new Vector3(dx, dy, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return px;
        }

        static Texture2D SavePng(string name, int size, Color32[] pixels, bool normalMap)
        {
            string path = $"{Env}/Textures/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, normalMap);
            tex.SetPixels32(pixels);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
            return Load<Texture2D>(path);
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>Плавный порог, как smoothstep в шейдерах: 0 до edge0, 1 после edge1. Mathf.SmoothStep — не порог, а интерполяция.</summary>
        static float Step(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Бесшовный шум значений: решётка period×period на квадрате [0; 1).</summary>
        static float TileNoise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int Wrap(int i) => (i % period + period) % period;
            float h00 = Hash(Wrap(x0), Wrap(y0), seed), h10 = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float h01 = Hash(Wrap(x0), Wrap(y0 + 1), seed), h11 = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fy);
        }

        static float TileFbm(float u, float v, int period, int seed) =>
            TileNoise(u, v, period, seed) * 0.55f + TileNoise(u, v, period * 2, seed + 1) * 0.3f
            + TileNoise(u, v, period * 4, seed + 2) * 0.15f;

        // ---------- сборка сеток ----------

        static GameObject Piece(Transform parent, string name, Mesh mesh, Vector3 position, Quaternion rotation,
            params Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            return go;
        }

        static readonly Dictionary<int, (List<Vector3> verts, List<int> faces)> spheres = new();

        /// <summary>Икосфера единичного радиуса; грани смотрят наружу.</summary>
        static (List<Vector3> verts, List<int> faces) Icosphere(int subdiv)
        {
            if (spheres.TryGetValue(subdiv, out var cached)) return cached;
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
            for (int f = 0; f < faces.Count; f += 3)
            {
                Vector3 a = verts[faces[f]], b = verts[faces[f + 1]], c = verts[faces[f + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                    (faces[f + 1], faces[f + 2]) = (faces[f + 2], faces[f + 1]);
            }
            for (int step = 0; step < subdiv; step++)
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
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            spheres[subdiv] = (verts, faces);
            return (verts, faces);
        }

        /// <summary>
        /// Сетка из граней и тел: квады и коробки — с плоскими гранями, шары, трубы и тела вращения — гладкие.
        /// Подсетки — под разные материалы; UV плоских граней — метры в плоскости грани.
        /// </summary>
        sealed class Kit
        {
            readonly List<Vector3> v = new();
            readonly List<Vector2> uv = new();
            readonly List<int>[] sub;

            public Kit(int submeshes)
            {
                sub = new List<int>[submeshes];
                for (int i = 0; i < submeshes; i++) sub[i] = new List<int>();
            }

            /// <summary>Четырёхугольник a-b-c-d по кругу; normal — куда смотрит лицевая сторона.</summary>
            public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int i = Flat(normal, a, b, c, d);
                bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f;
                sub[s].AddRange(front ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            public void Tri(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                int i = Flat(normal, a, b, c);
                bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f;
                sub[s].AddRange(front ? new[] { i, i + 1, i + 2 } : new[] { i, i + 2, i + 1 });
            }

            public void Box(Vector3 min, Vector3 max, int s)
            {
                Vector3 P(int x, int y, int z) => new(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
                Quad(s, P(0, 0, 0), P(1, 0, 0), P(1, 1, 0), P(0, 1, 0), Vector3.back);
                Quad(s, P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), Vector3.forward);
                Quad(s, P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), Vector3.left);
                Quad(s, P(1, 0, 0), P(1, 0, 1), P(1, 1, 1), P(1, 1, 0), Vector3.right);
                Quad(s, P(0, 1, 0), P(1, 1, 0), P(1, 1, 1), P(0, 1, 1), Vector3.up);
                Quad(s, P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1), Vector3.down);
            }

            public void Cylinder(int s, Vector3 c, float r, float y0, float y1, int sides)
            {
                for (int k = 0; k < sides; k++)
                {
                    Vector3 d0 = Ring(k, sides), d1 = Ring(k + 1, sides);
                    Quad(s, c + d0 * r + Vector3.up * y0, c + d1 * r + Vector3.up * y0,
                        c + d1 * r + Vector3.up * y1, c + d0 * r + Vector3.up * y1, d0 + d1);
                    Tri(s, c + Vector3.up * y1, c + d0 * r + Vector3.up * y1, c + d1 * r + Vector3.up * y1, Vector3.up);
                }
            }

            public void Cone(int s, Vector3 c, float r, float y0, float y1, int sides)
            {
                var apex = c + Vector3.up * y1;
                for (int k = 0; k < sides; k++)
                {
                    Vector3 d0 = Ring(k, sides), d1 = Ring(k + 1, sides);
                    Tri(s, c + d0 * r + Vector3.up * y0, c + d1 * r + Vector3.up * y0, apex,
                        (d0 + d1) * (y1 - y0) + Vector3.up * (2f * r));
                }
            }

            public void Disc(int s, Vector3 c, float r, int sides)
            {
                for (int k = 0; k < sides; k++)
                    Tri(s, c, c + Ring(k, sides) * r, c + Ring(k + 1, sides) * r, Vector3.up);
            }

            /// <summary>Шар с мягкими буграми (крона, куст, плод): гладкая икосфера, радиусы по осям.</summary>
            public void Blob(int s, Vector3 centre, Vector3 radius, int seed, int subdiv, float bumps = 0.35f)
            {
                var (sv, sf) = Icosphere(subdiv);
                var verts = new Vector3[sv.Count];
                for (int i = 0; i < sv.Count; i++)
                {
                    var p = sv[i];
                    float n = Mathf.PerlinNoise(p.x * 1.6f + seed * 0.37f, p.y * 1.6f + seed * 0.71f) * 0.5f
                            + Mathf.PerlinNoise(p.z * 1.6f + seed * 0.13f, p.x * 1.6f + seed * 0.53f) * 0.5f;
                    verts[i] = centre + Vector3.Scale(p * (1f - bumps * 0.5f + bumps * n), radius);
                }
                Smooth(s, verts, sf);
            }

            /// <summary>Труба вдоль кривой (ствол, ветка): кольца поперёк касательной.</summary>
            public void Tube(int s, System.Func<float, Vector3> spine, System.Func<float, float> radius, int rings, int sides)
            {
                var verts = new List<Vector3>();
                var centres = new List<Vector3>();
                for (int j = 0; j <= rings; j++)
                {
                    float t = j / (float)rings;
                    var c = spine(t);
                    var tangent = (spine(Mathf.Min(1f, t + 0.01f)) - spine(Mathf.Max(0f, t - 0.01f))).normalized;
                    var n = Vector3.Cross(tangent, Mathf.Abs(tangent.x) < 0.9f ? Vector3.right : Vector3.forward).normalized;
                    var b = Vector3.Cross(tangent, n);
                    float r = radius(t);
                    centres.Add(c);
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Mathf.PI * 2f / sides;
                        verts.Add(c + (n * Mathf.Cos(a) + b * Mathf.Sin(a)) * r);
                    }
                }
                var tris = new List<int>();
                for (int j = 0; j < rings; j++)
                    for (int k = 0; k < sides; k++)
                    {
                        int a0 = j * sides + k, a1 = j * sides + (k + 1) % sides;
                        Outward(tris, verts, a0, a1, a1 + sides, a0 + sides, (verts[a0] + verts[a1]) * 0.5f - centres[j]);
                    }
                Smooth(s, verts, tris);
            }

            /// <summary>Тело вращения вокруг оси Y по профилю (радиус; высота).</summary>
            public void Lathe(int s, IList<Vector2> profile, int sides)
            {
                var verts = new List<Vector3>();
                for (int j = 0; j < profile.Count; j++)
                    for (int k = 0; k < sides; k++)
                        verts.Add(Ring(k, sides) * profile[j].x + Vector3.up * profile[j].y);
                var tris = new List<int>();
                for (int j = 0; j < profile.Count - 1; j++)
                {
                    var dr = profile[j + 1] - profile[j];
                    for (int k = 0; k < sides; k++)
                    {
                        int a0 = j * sides + k, a1 = j * sides + (k + 1) % sides;
                        var outward = (Ring(k, sides) + Ring(k + 1, sides)) * (0.5f * dr.y) - Vector3.up * dr.x;
                        Outward(tris, verts, a0, a1, a1 + sides, a0 + sides, outward);
                    }
                }
                Smooth(s, verts, tris);
            }

            static void Outward(List<int> tris, IList<Vector3> verts, int i0, int i1, int i2, int i3, Vector3 normal)
            {
                bool front = Vector3.Dot(Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]), normal) >= 0f;
                tris.AddRange(front ? new[] { i0, i1, i2, i0, i2, i3 } : new[] { i0, i2, i1, i0, i3, i2 });
            }

            static Vector3 Ring(int k, int sides)
            {
                float a = k * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            }

            int Flat(Vector3 normal, params Vector3[] points)
            {
                int i = v.Count;
                var n = normal.normalized;
                foreach (var p in points)
                {
                    v.Add(p);
                    uv.Add(Mathf.Abs(n.y) > 0.7f ? new Vector2(p.x, p.z)
                        : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                }
                return i;
            }

            void Smooth(int s, IList<Vector3> verts, IList<int> tris)
            {
                int i0 = v.Count;
                foreach (var p in verts)
                {
                    v.Add(p);
                    uv.Add(new Vector2(p.x + p.z, p.y));
                }
                foreach (int t in tris) sub[s].Add(i0 + t);
            }

            public Mesh Save(string name)
            {
                string path = $"{Env}/Meshes/{name}.asset";
                var mesh = Load<Mesh>(path);
                bool fresh = mesh == null;
                if (fresh) mesh = new Mesh { name = name };
                mesh.Clear();
                mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = sub.Length;
                for (int i = 0; i < sub.Length; i++) mesh.SetTriangles(sub[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                if (fresh) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
                return mesh;
            }
        }
    }
}
#endif
