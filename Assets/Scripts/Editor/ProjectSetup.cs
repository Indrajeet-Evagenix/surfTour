using System;
using System.IO;
using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Gameplay.Visuals;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SurfTour.EditorTools
{
    /// <summary>Idempotent project setup: folders, tuning, materials, scene, build and player settings (design 17, 28 finding 4).</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string TuningPath = "Assets/Resources/Config/GameTuning.asset";
        const string MatDir = "Assets/Resources/Materials";

        static int retries;
        static int warnings;

        static ProjectSetup() { EditorApplication.delayCall += AutoRun; }

        static void AutoRun()
        {
            if (Application.isBatchMode) return; // batch runs call RunFromCommandLine explicitly
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += AutoRun; return; }
            if (Shader.Find(MaterialSetup.LitShader) == null || Shader.Find(MaterialSetup.UnlitShader) == null)
            {
                if (++retries <= 20) { EditorApplication.delayCall += AutoRun; return; }
                Debug.LogWarning("[SurfTour] Shaders not found after 20 tries; run Surf Tour/Setup Project manually");
                return;
            }
            if (!SetupComplete()) Run(false);
        }

        public static bool SetupComplete() =>
            File.Exists(ScenePath) && File.Exists(TuningPath) &&
            File.Exists(MatDir + "/VertexColorLit.mat") && File.Exists(MatDir + "/UnlitAlpha.mat") &&
            File.Exists(MatDir + "/UnlitOpaque.mat");

        [MenuItem("Surf Tour/Setup Project")]
        static void Menu() => Run(true);

        public static void RunFromCommandLine() => Run(false);

        public static void Run(bool interactive)
        {
            warnings = 0;
            Step("Folders", CreateFolders);
            Step("Tuning", CreateTuning);
            Step("Materials", CreateMaterials);
            Step("Scene", () => CreateScene(interactive));
            Step("Build settings", () =>
            {
                if (File.Exists(ScenePath))
                    EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            });
            Step("Player settings", ApplyPlayerSettings);
            Step("Input handling", ApplyInputHandling);
            Step("Graphics settings", ApplyGraphicsSettings);
            Step("Save assets", () => { AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); });
            Debug.Log("[SurfTour] Setup complete (" + warnings + " warnings)");
        }

        static void Step(string name, Action a)
        {
            try { a(); }
            catch (Exception e) { Debug.LogError("[SurfTour] Setup step '" + name + "' failed: " + e.Message); }
        }

        static void Warn(string msg) { warnings++; Debug.LogWarning("[SurfTour] " + msg); }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }

        static void CreateFolders()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Config");
            EnsureFolder("Assets/Resources", "Materials");
            EnsureFolder("Assets/Resources", "WorldPreviews");
            EnsureFolder("Assets/Resources", "Audio");
            EnsureFolder("Assets/Resources", "Art");
            EnsureFolder("Assets/Resources/Art", "Sand");
        }

        static void CreateTuning()
        {
            if (File.Exists(TuningPath)) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameTuning>(), TuningPath);
        }

        static void CreateMaterials()
        {
            CreateMaterial("VertexColorLit", MaterialSetup.LitShader, false, false);
            CreateMaterial("UnlitAlpha", MaterialSetup.UnlitShader, true, true);
            CreateMaterial("UnlitOpaque", MaterialSetup.UnlitShader, true, false);
        }

        static void CreateMaterial(string name, string shaderName, bool unlit, bool alpha)
        {
            string path = MatDir + "/" + name + ".mat";
            if (File.Exists(path)) return;
            var sh = Shader.Find(shaderName);
            if (sh == null) { Debug.LogError("[SurfTour] Shader " + shaderName + " not found; skipped " + name); return; }
            var m = new Material(sh) { name = name };
            if (unlit) MaterialSetup.ConfigureUnlit(m, alpha);
            else m.enableInstancing = true;
            if (unlit) m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, path);
        }

        static void CreateScene(bool interactive)
        {
            if (File.Exists(ScenePath)) return;
            if (interactive)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { Warn("Scene step cancelled"); return; }
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EnvironmentBuilder.ApplyRenderSettings();
                EditorSceneManager.SaveScene(s, ScenePath);
                return;
            }
            var cur = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(cur.path) && !cur.isDirty)
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EnvironmentBuilder.ApplyRenderSettings();
                EditorSceneManager.SaveScene(s, ScenePath);
                return;
            }
            if (string.IsNullOrEmpty(cur.path))
            {
                Warn("Save or discard the open untitled scene, then run Surf Tour/Setup Project");
                return;
            }
            var ns = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(ns);
            EnvironmentBuilder.ApplyRenderSettings();
            EditorSceneManager.SaveScene(ns, ScenePath);
            EditorSceneManager.SetActiveScene(cur);
            EditorSceneManager.CloseScene(ns, true);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "Surf Tour";
            PlayerSettings.companyName = "Surf Tour Studio";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.surftour.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.surftour.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            if ((int)PlayerSettings.Android.minSdkVersion < 26) PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Low);
        }

        static void ApplyInputHandling()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) { Warn("ProjectSettings asset not found; set Active Input Handling to Input Manager (Old) manually"); return; }
            var so = new SerializedObject(assets[0]);
            var p = so.FindProperty("activeInputHandler");
            if (p == null) { Warn("activeInputHandler not found; set Active Input Handling to Input Manager (Old) manually"); return; }
            if (p.intValue != 0)
            {
                p.intValue = 0;
                so.ApplyModifiedProperties();
                Warn("Active Input Handling set to Input Manager (Old). Restart the editor.");
            }
        }

        static void ApplyGraphicsSettings()
        {
            var gs = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SetInt(gs, "m_FogStripping", 1);
            var keepLinear = gs.FindProperty("m_FogKeepLinear");
            if (keepLinear != null) keepLinear.boolValue = true; else Warn("m_FogKeepLinear not found");
            SetInt(gs, "m_InstancingStripping", 2);
            var arr = gs.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) Warn("m_AlwaysIncludedShaders not found; add the SurfTour shaders to Always Included manually");
            else
            {
                AddShader(arr, MaterialSetup.LitShader);
                AddShader(arr, MaterialSetup.UnlitShader);
            }
            gs.ApplyModifiedProperties();
        }

        static void SetInt(SerializedObject so, string name, int v)
        {
            var p = so.FindProperty(name);
            if (p == null) { Warn(name + " not found"); return; }
            p.intValue = v;
        }

        static void AddShader(SerializedProperty arr, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[SurfTour] Shader " + shaderName + " not found for Always Included"); return; }
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            int n = arr.arraySize;
            arr.InsertArrayElementAtIndex(n);
            arr.GetArrayElementAtIndex(n).objectReferenceValue = shader;
        }
    }
}
