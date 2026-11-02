#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Olam.EditorTools
{
    /// <summary>
    /// Poly Haven 2K → URP/Lit материалы пола/стен/коры.
    /// Меню: OLAM → Environment → Install Poly Haven Textures.
    /// </summary>
    public static class OlamPolyHavenInstall
    {
        const string TexRoot = "Assets/OLAM/Environment/Textures/PolyHaven";
        const string MatRoot = "Assets/OLAM/Environment/Materials/PolyHaven";

        struct Pack
        {
            public string id;
            public string matName;
            public float tiling;
            public Color tint;
        }

        static readonly Pack[] Packs =
        {
            new() { id = "sand_02", matName = "Mat_PH_SandDesert", tiling = 8f, tint = Color.white },
            new() { id = "dry_ground_rocks", matName = "Mat_PH_DryGround", tiling = 6f, tint = Color.white },
            new() { id = "rocks_ground_02", matName = "Mat_PH_RocksGround", tiling = 5f, tint = Color.white },
            new() { id = "forest_ground_05", matName = "Mat_PH_ForestFloor", tiling = 5f, tint = Color.white },
            new() { id = "grass_ground", matName = "Mat_PH_GrassGround", tiling = 7f, tint = Color.white },
            new() { id = "plaster_brick_01", matName = "Mat_PH_BrickPaving", tiling = 4f, tint = Color.white },
            new() { id = "patterned_clay_plaster", matName = "Mat_PH_ClayPlaster", tiling = 3f, tint = Color.white },
            new() { id = "bark_brown_02", matName = "Mat_PH_Bark", tiling = 2f, tint = Color.white },
            new() { id = "forest_leaves_03", matName = "Mat_PH_Leaves", tiling = 4f, tint = Color.white },
        };

        [MenuItem("OLAM/Environment/Install Poly Haven Textures")]
        public static void InstallMenu()
        {
            Install();
            ApplyToEnvMaterials();
            // стены музея / тандыра пересоздать уже с PH-глиной
            try { OlamToprakMuseumDress.Dress(); }
            catch (System.Exception e) { Debug.LogWarning("Toprak dress: " + e.Message); }
            try { OlamTandoorCourtyardDress.Dress(); }
            catch (System.Exception e) { Debug.LogWarning("Tandoor dress: " + e.Message); }
            AssetDatabase.SaveAssets();
            Debug.Log("OLAM: Poly Haven 2K материалы на полах биомов + стены Toprak/Tandoor.");
        }

        public static void Install()
        {
            Directory.CreateDirectory(MatRoot.Replace("Assets/", Application.dataPath + "/").Replace('/', Path.DirectorySeparatorChar));
            if (!AssetDatabase.IsValidFolder("Assets/OLAM/Environment/Materials/PolyHaven"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/OLAM/Environment/Materials"))
                    AssetDatabase.CreateFolder("Assets/OLAM/Environment", "Materials");
                AssetDatabase.CreateFolder("Assets/OLAM/Environment/Materials", "PolyHaven");
            }

            foreach (var p in Packs)
            {
                ConfigureTextures(p.id);
                BuildLit(p);
            }
            AssetDatabase.Refresh();
        }

        static void ConfigureTextures(string id)
        {
            var albedo = $"{TexRoot}/{id}/{id}_albedo_2k.jpg";
            var normal = $"{TexRoot}/{id}/{id}_normal_2k.png";
            var rough = $"{TexRoot}/{id}/{id}_rough_2k.jpg";
            SetTex(albedo, isNormal: false, sRGB: true);
            SetTex(normal, isNormal: true, sRGB: false);
            SetTex(rough, isNormal: false, sRGB: false);
        }

        static void SetTex(string path, bool isNormal, bool sRGB)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            bool dirty = false;
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (importer.mipmapEnabled != true) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.streamingMipmaps != true) { importer.streamingMipmaps = true; dirty = true; }
            var wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != wantType) { importer.textureType = wantType; dirty = true; }
            if (importer.sRGBTexture != sRGB) { importer.sRGBTexture = sRGB; dirty = true; }
            var settings = importer.GetDefaultPlatformTextureSettings();
            if (settings.format != TextureImporterFormat.Automatic
                || settings.maxTextureSize != 2048
                || settings.compressionQuality < 50)
            {
                settings.maxTextureSize = 2048;
                settings.format = TextureImporterFormat.Automatic;
                settings.textureCompression = TextureImporterCompression.Compressed;
                settings.compressionQuality = 50;
                importer.SetPlatformTextureSettings(settings);
                dirty = true;
            }
            if (dirty)
                importer.SaveAndReimport();
        }

        static Material BuildLit(Pack p)
        {
            var path = $"{MatRoot}/{p.matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("URP/Lit");
            if (mat == null)
            {
                mat = new Material(shader) { name = p.matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
                mat.shader = shader;

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{p.id}/{p.id}_albedo_2k.jpg");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{p.id}/{p.id}_normal_2k.png");
            var rough = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{p.id}/{p.id}_rough_2k.jpg");

            mat.SetColor("_BaseColor", p.tint);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", 1f);
            }
            // URP Lit: smoothness from glossiness; rough map → invert via smoothness=0.25 + metallic 0
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.18f);
            if (rough != null && mat.HasProperty("_MetallicGlossMap"))
            {
                // без packed mask — просто чуть матовее
                mat.SetFloat("_Smoothness", 0.12f);
            }
            mat.SetTextureScale("_BaseMap", new Vector2(p.tiling, p.tiling));
            if (mat.HasProperty("_BumpMap"))
                mat.SetTextureScale("_BumpMap", new Vector2(p.tiling, p.tiling));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Подменить procedural Mat_Env_* на Poly Haven Lit.</summary>
        public static void ApplyToEnvMaterials()
        {
            Bind("Assets/OLAM/Environment/Materials/Mat_Env_AdyrGround.mat", "Mat_PH_DryGround");
            Bind("Assets/OLAM/Environment/Materials/Mat_Env_TugaiGround.mat", "Mat_PH_ForestFloor");
            Bind("Assets/OLAM/Environment/Materials/Mat_Env_MountainGround.mat", "Mat_PH_RocksGround");
            Bind("Assets/OLAM/Environment/Materials/Mat_Env_HubYard.mat", "Mat_PH_BrickPaving");
            Bind("Assets/OLAM/Environment/Materials/Mat_Env_ArchClay.mat", "Mat_PH_ClayPlaster");

            // пустыня — отдельный мат (раньше Sand Ground shader)
            CopyOnto("Assets/OLAM/Environment/Materials/Mat_Env_DesertSand.mat", "Mat_PH_SandDesert", create: true);
            Bind("Assets/OLAM/Materials/Mat_DesertSand.mat", "Mat_PH_SandDesert");

            // музей / тандыр ambient
            Bind("Assets/OLAM/Materials/Ambient/Mat_MuseumAdobe.mat", "Mat_PH_ClayPlaster");
            Bind("Assets/OLAM/Materials/Ambient/Mat_MuseumSand.mat", "Mat_PH_SandDesert");
            Bind("Assets/OLAM/Materials/Ambient/Mat_Tandoor_Adobe.mat", "Mat_PH_ClayPlaster");
            Bind("Assets/OLAM/Materials/Ambient/Mat_Tandoor_AdobeDark.mat", "Mat_PH_ClayPlaster");
            Bind("Assets/OLAM/Materials/Ambient/Mat_Tandoor_ClayFloor.mat", "Mat_PH_DryGround");

            // хаб
            Bind("Assets/OLAM/Environment/Materials/Mat_Hub_Paving.mat", "Mat_PH_BrickPaving");
            Bind("Assets/OLAM/Environment/Materials/Mat_Hub_Bark.mat", "Mat_PH_Bark");
            Bind("Assets/OLAM/Environment/Materials/Mat_Hub_LeafDark.mat", "Mat_PH_Leaves");
            Bind("Assets/OLAM/Environment/Materials/Mat_Hub_LeafLight.mat", "Mat_PH_Leaves");
        }

        static void Bind(string targetPath, string phMatName)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/{phMatName}.mat");
            if (src == null) return;
            var dst = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (dst == null) return;
            dst.shader = src.shader;
            dst.CopyPropertiesFromMaterial(src);
            dst.enableInstancing = true;
            EditorUtility.SetDirty(dst);
        }

        static void CopyOnto(string targetPath, string phMatName, bool create)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/{phMatName}.mat");
            if (src == null) return;
            var dst = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (dst == null && create)
            {
                dst = new Material(src) { name = Path.GetFileNameWithoutExtension(targetPath) };
                AssetDatabase.CreateAsset(dst, targetPath);
            }
            else if (dst != null)
            {
                dst.shader = src.shader;
                dst.CopyPropertiesFromMaterial(src);
                EditorUtility.SetDirty(dst);
            }
        }
    }
}
#endif
