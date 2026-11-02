#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Olam.EditorTools
{
    /// <summary>
    /// Музейный двор Топрак-калы: стены ближе, один пол без z-fighting, матовые материалы.
    /// Меню: OLAM → History → Dress Toprak Museum Courtyard.
    /// </summary>
    public static class OlamToprakMuseumDress
    {
        const string ScenePath = "Assets/OLAM/Scenes/ToprakKala.unity";
        const string AmbientTex = "Assets/OLAM/UI/Covers/Concepts/Ambient_ToprakKala.jpg";

        [MenuItem("OLAM/History/Dress Toprak Museum Courtyard")]
        public static void Dress()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var rootGo = GameObject.Find("OLAM_MuseumDress");
            if (rootGo != null) Object.DestroyImmediate(rootGo);
            rootGo = new GameObject("OLAM_MuseumDress");
            var root = rootGo.transform;

            // Poly Haven clay/sand, если установлены; иначе плоский цвет
            var adobe = PreferPh("Mat_MuseumAdobe", "Mat_PH_ClayPlaster", new Color(0.72f, 0.58f, 0.38f));
            var plaster = MakeMat("Mat_MuseumPlaster", new Color(0.88f, 0.82f, 0.68f), matte: true);
            var reed = MakeMat("Mat_MuseumReed", new Color(0.55f, 0.45f, 0.28f), matte: true);
            var sand = PreferPh("Mat_MuseumSand", "Mat_PH_SandDesert", new Color(0.78f, 0.68f, 0.48f));

            // убрать сверкающий Desert_Ground (плоскость y=0 → z-fighting с музейным полом)
            KillCoplanarGrounds();

            // один видимый пол двора чуть выше нуля
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Museum_Floor";
            floor.transform.SetParent(root, false);
            floor.transform.localPosition = new Vector3(0f, 0.04f, 1.5f);
            floor.transform.localScale = new Vector3(16f, 0.12f, 14f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = sand;

            // стены ближе к игроку — закрытый двор, юг с проёмом
            const float wallH = 2.6f;
            const float thick = 0.4f;
            Wall(root, "Wall_N", new Vector3(0f, wallH * 0.5f, 7.2f), new Vector3(14f, wallH, thick), adobe);
            Wall(root, "Wall_E", new Vector3(7f, wallH * 0.5f, 1.5f), new Vector3(thick, wallH, 12f), adobe);
            Wall(root, "Wall_W", new Vector3(-7f, wallH * 0.5f, 1.5f), new Vector3(thick, wallH, 12f), adobe);
            // юг — два крыла, проём ~3 м к игроку
            Wall(root, "Wall_S_L", new Vector3(-4.2f, wallH * 0.5f, -4.2f), new Vector3(5.2f, wallH, thick), adobe);
            Wall(root, "Wall_S_R", new Vector3(4.2f, wallH * 0.5f, -4.2f), new Vector3(5.2f, wallH, thick), adobe);
            Wall(root, "Lintel_S", new Vector3(0f, wallH - 0.2f, -4.2f), new Vector3(3.4f, 0.45f, thick * 1.1f), adobe);

            Wall(root, "Niche_L", new Vector3(-4.5f, 1.2f, 6.9f), new Vector3(2.0f, 2.0f, 0.45f), plaster);
            Wall(root, "Niche_R", new Vector3(4.5f, 1.2f, 6.9f), new Vector3(2.0f, 2.0f, 0.45f), plaster);

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Reed_Roof";
            roof.transform.SetParent(root, false);
            roof.transform.localPosition = new Vector3(0f, wallH + 0.2f, 1.8f);
            roof.transform.localScale = new Vector3(13f, 0.1f, 11f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = reed;
            Object.DestroyImmediate(roof.GetComponent<Collider>());

            // стол-маркер только если нет WorkTable в сцене
            if (GameObject.Find("WorkTable") == null)
            {
                var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                table.name = "Assembly_Table";
                table.transform.SetParent(root, false);
                table.transform.localPosition = new Vector3(0f, 0.45f, 1.2f);
                table.transform.localScale = new Vector3(2.8f, 0.7f, 1.8f);
                table.GetComponent<MeshRenderer>().sharedMaterial = plaster;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.82f, 0.72f, 0.52f);
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.68f, 0.58f, 0.42f);
            // backdrop дальше и без коллайдера — не мерцает с полом
            PlaceBackdrop(root, AmbientTex);

            // один невидимый пол для CharacterController
            var walk = GameObject.Find("OLAM_WalkFloor");
            if (walk == null)
            {
                walk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                walk.name = "OLAM_WalkFloor";
            }
            walk.transform.position = new Vector3(0f, -0.08f, 1.5f);
            walk.transform.localScale = new Vector3(40f, 0.16f, 40f);
            var walkMr = walk.GetComponent<MeshRenderer>();
            if (walkMr != null) walkMr.enabled = false;

            // свет: без жёстких бликов по песку
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type != LightType.Directional) continue;
                light.shadows = LightShadows.None;
                light.intensity = Mathf.Min(light.intensity, 1.05f);
            }

            var systems = GameObject.Find("OLAM_Systems") ?? new GameObject("OLAM_Systems");
            if (systems.GetComponent<Olam.Core.OlamGuideVoice>() == null)
                systems.AddComponent<Olam.Core.OlamGuideVoice>();

            // explorer на музейный пол
            var ex = GameObject.Find("OLAM_Explorer");
            if (ex != null)
                ex.transform.position = new Vector3(0f, 0.12f, -3.2f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM Toprak: museum fixed — no z-fight floor, closer walls, matte sand.");
        }

        static void KillCoplanarGrounds()
        {
            foreach (var name in new[] { "Desert_Ground", "Ground", "Relief" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                    mr.enabled = false;
            }
            // старые backdrop в OLAM_Dressing — один оставим из MuseumDress
            var dressing = GameObject.Find("OLAM_Dressing");
            if (dressing != null)
            {
                var bd = dressing.transform.Find("AmbientBackdrop");
                if (bd != null) Object.DestroyImmediate(bd.gameObject);
            }
        }

        static void Wall(Transform root, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(root, false);
            w.transform.localPosition = pos;
            w.transform.localScale = scale;
            w.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static Material PreferPh(string localName, string phName, Color fallback)
        {
            var ph = AssetDatabase.LoadAssetAtPath<Material>(
                $"Assets/OLAM/Environment/Materials/PolyHaven/{phName}.mat");
            if (ph != null)
            {
                var dir = "Assets/OLAM/Materials/Ambient";
                Directory.CreateDirectory(dir);
                var path = $"{dir}/{localName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(ph) { name = localName };
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = ph.shader;
                    mat.CopyPropertiesFromMaterial(ph);
                }
                EditorUtility.SetDirty(mat);
                return mat;
            }
            return MakeMat(localName, fallback, matte: true);
        }

        static Material MakeMat(string name, Color c, bool matte = false)
        {
            var dir = "Assets/OLAM/Materials/Ambient";
            Directory.CreateDirectory(dir);
            var path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", c);
            if (matte)
            {
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
                if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void PlaceBackdrop(Transform preferParent, string texturePath)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) return;
            // backdrop под MuseumDress, далеко — не пересекает пол
            var old = preferParent.Find("AmbientBackdrop");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "AmbientBackdrop";
            cyl.transform.SetParent(preferParent, false);
            cyl.transform.localPosition = new Vector3(0f, 10f, 2f);
            cyl.transform.localScale = new Vector3(-70f, 14f, 70f);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            var matDir = "Assets/OLAM/Materials/Ambient";
            Directory.CreateDirectory(matDir);
            var matPath = $"{matDir}/Mat_Backdrop_Ambient_ToprakKala.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            cyl.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
#endif
