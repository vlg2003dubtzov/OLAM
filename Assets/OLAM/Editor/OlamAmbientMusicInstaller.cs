#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Olam.Core;

namespace Olam.EditorTools
{
    /// <summary>
    /// Ставит OlamAmbientMusic на OLAM_Systems во всех игровых сценах.
    /// Клип: Assets/OLAM/Resources/Music/OLAM_bgm_warm.wav (тёплый major bed).
    /// Меню: OLAM → Audio → Install Warm Ambient Music
    /// </summary>
    public static class OlamAmbientMusicInstaller
    {
        static readonly string[] Scenes =
        {
            "Assets/OLAM/Scenes/OlamHub.unity",
            "Assets/OLAM/Scenes/NatureDome.unity",
            "Assets/OLAM/Scenes/Biome_Desert.unity",
            "Assets/OLAM/Scenes/Biome_Adyr.unity",
            "Assets/OLAM/Scenes/Biome_Mountains.unity",
            "Assets/OLAM/Scenes/Biome_Tugai.unity",
            "Assets/OLAM/Scenes/ChatkalNightTrail.unity",
            "Assets/OLAM/Scenes/Tandoor.unity",
            "Assets/OLAM/Scenes/ToprakKala.unity",
        };

        const string ClipPath = "Assets/OLAM/Resources/Music/OLAM_bgm_warm.wav";
        const string ClipPathAlt = "Assets/OLAM/Audio/Music/OLAM_bgm_warm.wav";

        [MenuItem("OLAM/Audio/Install Warm Ambient Music")]
        public static void InstallAll()
        {
            AssetDatabase.Refresh();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath)
                       ?? AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPathAlt);
            if (clip == null)
            {
                Debug.LogError(
                    "OLAM: нет клипа OLAM_bgm_warm.wav. Сначала: " +
                    "python Tools/OLAM_film/generate_olam_score.py");
                return;
            }

            int n = 0;
            foreach (var path in Scenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var systems = GameObject.Find("OLAM_Systems");
                if (systems == null) systems = new GameObject("OLAM_Systems");

                var music = systems.GetComponent<OlamAmbientMusic>();
                if (music == null) music = systems.AddComponent<OlamAmbientMusic>();

                var so = new SerializedObject(music);
                so.FindProperty("clip").objectReferenceValue = clip;
                so.FindProperty("volume").floatValue = 0.28f;
                so.FindProperty("playOnStart").boolValue = true;
                so.FindProperty("resourcesPath").stringValue = "Music/OLAM_bgm_warm";
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                n++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"OLAM Audio: warm ambient music на {n} сценах → {ClipPath}");
        }
    }
}
#endif
