using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Gameplay.Visuals;
using UnityEngine;

namespace SurfTour.Shop
{
    /// <summary>Off-screen layer-31 stage rendering the rider and board to a RenderTexture (design 14.3).</summary>
    public sealed class ShopPreviewStage : MonoBehaviour
    {
        public RenderTexture Texture { get; private set; }

        Transform spin;
        MeshFilter riderMf, boardMf;
        Camera cam;
        VisualFactory factory;
        float angle;

        public void Init(VisualFactory f, MaterialLibrary mats)
        {
            factory = f;
            int layer = EnvironmentBuilder.PreviewLayer;
            transform.position = new Vector3(0f, -5000f, 0f);
            gameObject.layer = layer;

            spin = new GameObject("Spin").transform;
            spin.SetParent(transform, false);
            spin.gameObject.layer = layer;
            riderMf = MakePart("Rider", mats.Lit, layer);
            boardMf = MakePart("Board", mats.Lit, layer);

            Texture = new RenderTexture(512, 512, 16) { name = "ShopPreview" };
            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(transform, false);
            camGo.layer = layer;
            cam = camGo.AddComponent<Camera>();
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DesertPalette.ShopBg;
            cam.fieldOfView = 30f;
            cam.targetTexture = Texture;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 6.2f);
            camGo.transform.LookAt(transform.position + new Vector3(0f, 0.95f, 0f));

            var lightGo = new GameObject("PreviewLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.layer = layer;
            lightGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            l.cullingMask = 1 << layer;
            l.shadows = LightShadows.None;
            gameObject.SetActive(false);
        }

        MeshFilter MakePart(string name, Material mat, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(spin, false);
            go.layer = layer;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat != null) mr.sharedMaterial = mat;
            return mf;
        }

        GameObject art;
        Renderer[] artRenderers;
        MaterialPropertyBlock mpb;
        bool artChecked;

        void EnsureArt()
        {
            if (artChecked) return;
            artChecked = true;
            var prefab = Resources.Load<GameObject>("Art/Sand/Rider");
            if (prefab == null) return;
            art = Instantiate(prefab, spin, false);
            art.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            foreach (var t in art.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = EnvironmentBuilder.PreviewLayer;
            var anim = art.GetComponentInChildren<Animator>();
            if (anim != null) { anim.applyRootMotion = false; anim.updateMode = AnimatorUpdateMode.UnscaledTime; anim.SetInteger("Mode", 4); }
            artRenderers = art.GetComponentsInChildren<Renderer>(true);
            mpb = new MaterialPropertyBlock();
            riderMf.GetComponent<MeshRenderer>().enabled = false;
        }

        public void Show(RiderDef r, BoardDef b)
        {
            EnsureArt();
            if (r != null) riderMf.sharedMesh = factory.RiderMesh(r);
            if (r != null && art != null)
            {
                Color tint = r.id == ShopCatalog.DefaultRider ? Color.white : Color.Lerp(Color.white, r.outfit, 0.35f);
                mpb.SetColor("_Color", tint);
                for (int i = 0; i < artRenderers.Length; i++) artRenderers[i].SetPropertyBlock(mpb);
            }
            if (b != null) boardMf.sharedMesh = factory.BoardMesh(b);
        }

        public void SetActive(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }

        public void Tick(float udt)
        {
            angle = (angle + 30f * udt) % 360f;
            spin.localRotation = Quaternion.Euler(0f, angle + 90f, 0f);
        }

        void OnDestroy()
        {
            if (Texture != null) { Texture.Release(); Destroy(Texture); }
        }
    }
}
