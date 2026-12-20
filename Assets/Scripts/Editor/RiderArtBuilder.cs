using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SurfTour.EditorTools
{
    /// <summary>
    /// Imports Mixamo files from Assets/Art/Rider as Humanoid and builds Resources/Art/Sand/Rider.prefab with an
    /// Animator driven by the int parameter "Mode" (0 ride, 1 air, 2 flip, 3 crash, 4 idle).
    /// Expected files: Rider.fbx (with skin), Anim_Ride.fbx, Anim_Jump.fbx, Anim_Crash.fbx, Anim_Idle.fbx, optional Anim_Flip.fbx.
    /// </summary>
    public sealed class RiderArtImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/Art/Rider/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            bool isAnim = file.StartsWith("Anim_");
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = isAnim;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = isAnim ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            if (!file.StartsWith("Anim_")) return;
            bool loop = file == "Anim_Ride" || file == "Anim_Idle" || file == "Anim_Jump";
            var clips = mi.defaultClipAnimations;
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].name = file.Substring(5);
                clips[i].loopTime = loop;
                clips[i].loopPose = loop;
                clips[i].lockRootRotation = true;
                clips[i].lockRootHeightY = true;
                clips[i].lockRootPositionXZ = true;
                clips[i].keepOriginalOrientation = true;
                clips[i].keepOriginalPositionY = true;
                clips[i].keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class RiderArtBuilder
    {
        const string ControllerPath = RiderArtImporter.Folder + "RiderAnimator.controller";
        const string PrefabPath = "Assets/Resources/Art/Sand/Rider.prefab";
        const float TargetHeight = 1.75f;

        public static bool SourcePresent => File.Exists(RiderArtImporter.Folder + "Rider.fbx");

        [MenuItem("Surf Tour/Build Rider From Mixamo")]
        public static void BuildMenu() { Build(); }

        public static void BuildFromCommandLine() { if (!Build()) EditorApplication.Exit(1); }

        static AnimationClip Clip(string file)
        {
            string path = RiderArtImporter.Folder + file + ".fbx";
            if (!File.Exists(path)) return null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
            return null;
        }

        public static bool Build()
        {
            AssetDatabase.Refresh();
            string modelPath = RiderArtImporter.Folder + "Rider.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { Debug.LogError("[SurfTour] " + modelPath + " not found"); return false; }

            var ride = Clip("Anim_Ride");
            var jump = Clip("Anim_Jump");
            var crash = Clip("Anim_Crash");
            var idle = Clip("Anim_Idle");
            var flip = Clip("Anim_Flip");
            if (ride == null) { Debug.LogError("[SurfTour] Anim_Ride.fbx is required"); return false; }
            if (jump == null) jump = ride;
            if (idle == null) idle = ride;
            if (crash == null) crash = jump;
            // The flip itself is a whole-body rotation done in code; the air pose plays during flips
            // unless a dedicated tuck clip is provided.
            if (flip == null) flip = jump;

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Mode", AnimatorControllerParameterType.Int);
            var sm = ctrl.layers[0].stateMachine;
            AddState(sm, "Ride", ride, 0, true);
            AddState(sm, "Air", jump, 1, false);
            AddState(sm, "Flip", flip, 2, false);
            AddState(sm, "Crash", crash, 3, false);
            AddState(sm, "Idle", idle, 4, false);

            Directory.CreateDirectory("Assets/Resources/Art/Sand");
            var root = new GameObject("Rider");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);

            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Normalise height and put the feet at the origin.
            var b = BoundsOf(inst);
            float h = Mathf.Max(0.01f, b.size.y);
            float s = TargetHeight / h;
            inst.transform.localScale = Vector3.one * s;
            b = BoundsOf(inst);
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Object.DestroyImmediate(root);
                Debug.LogError("[SurfTour] Rider.fbx has no mesh. Download the character from Mixamo with Skin: 'With Skin'.");
                return false;
            }
            Debug.Log("[SurfTour] Rider model: " + renderers.Length + " renderers, height before scale " + h.ToString("0.###"));
            foreach (var r in renderers)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[SurfTour] Rider prefab built: " + PrefabPath + " (scale " + s.ToString("0.###") + ")");
            return true;
        }

        static void AddState(AnimatorStateMachine sm, string name, AnimationClip clip, int mode, bool isDefault)
        {
            var st = sm.AddState(name);
            st.motion = clip;
            if (isDefault) sm.defaultState = st;
            var t = sm.AddAnyStateTransition(st);
            t.AddCondition(AnimatorConditionMode.Equals, mode, "Mode");
            t.canTransitionToSelf = false;
            t.hasExitTime = false;
            t.duration = mode == 3 ? 0.05f : 0.15f;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
