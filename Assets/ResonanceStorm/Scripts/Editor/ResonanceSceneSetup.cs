#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ResonanceStorm.Editor
{
    public static class ResonanceSceneSetup
    {
        [MenuItem("Tools/Resonance Storm/Setup Demo Scene")]
        public static void SetupDemoScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.039f, 0.059f, 1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            var root = new GameObject("ResonanceStorm_Root");
            root.AddComponent<GameBootstrap>();

            const string dir = "Assets/ResonanceStorm/Scenes";
            if (!AssetDatabase.IsValidFolder("Assets/ResonanceStorm"))
                AssetDatabase.CreateFolder("Assets", "ResonanceStorm");
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets/ResonanceStorm", "Scenes");

            string scenePath = $"{dir}/ResonanceStormDemo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[ResonanceStorm] Demo scene created at {scenePath}. Press Play to run!");
        }
    }
}
#endif
