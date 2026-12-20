using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Rider and board model, scarf, flip and lean, blink and crash tumble (design 7, 11.2).</summary>
    public sealed class RiderView : MonoBehaviour, IWorldShiftListener
    {
        const float PivotY = 0.9f;
        const int ScarfSegments = 6;

        Transform root, body, riderPart, board, shadow;
        MeshFilter riderMf, boardMf;
        Renderer riderR, boardR, shadowR;
        readonly Transform[] scarf = new Transform[ScarfSegments];
        readonly Renderer[] scarfR = new Renderer[ScarfSegments];
        MeshFilter[] scarfMf = new MeshFilter[ScarfSegments];
        VisualFactory factory;
        Mesh scarfMesh;
        Color32 scarfColor;

        bool tumbling;
        Vector3 tumbleOrigin, tumbleFwd, tumbleUp, tumbleAxis;
        Quaternion tumbleStartRot;
        bool visible = true;
        float blinkClock;
        float flutterClock;

        // Optional animated art rider (Resources/Art/Sand/Rider prefab built from Mixamo files)
        GameObject art;
        Animator animator;
        Renderer[] artRenderers;
        MaterialPropertyBlock mpb;
        readonly int ModeId = Animator.StringToHash("Mode");
        readonly int ColorId = Shader.PropertyToID("_Color");
        int lastMode = -1;

        /// <summary>Set by GameController: true while the parked menu rider is shown.</summary>
        public bool MenuIdle { get; set; }
        public bool HasArtRider => art != null;

        public Vector3 WorldPosition { get; private set; }
        public Vector3 BoardWorldPos { get; private set; }

        public void Init(VisualFactory f, MaterialLibrary mats, ProceduralTextures tex)
        {
            factory = f;
            root = new GameObject("RiderRoot").transform; root.SetParent(transform, false);
            body = new GameObject("Body").transform; body.SetParent(root, false); body.localPosition = new Vector3(0, PivotY, 0);

            riderPart = new GameObject("Rider").transform; riderPart.SetParent(body, false); riderPart.localPosition = new Vector3(0, -PivotY, 0);
            riderMf = riderPart.gameObject.AddComponent<MeshFilter>();
            riderR = riderPart.gameObject.AddComponent<MeshRenderer>();
            Setup(riderR, mats.Lit);
            TryLoadArt();

            board = new GameObject("Board").transform; board.SetParent(body, false); board.localPosition = new Vector3(0, -PivotY, 0);
            boardMf = board.gameObject.AddComponent<MeshFilter>();
            boardR = board.gameObject.AddComponent<MeshRenderer>();
            Setup(boardR, mats.Lit);

            for (int i = 0; i < ScarfSegments; i++)
            {
                var s = new GameObject("Scarf" + i).transform; s.SetParent(body, false);
                scarfMf[i] = s.gameObject.AddComponent<MeshFilter>();
                scarfR[i] = s.gameObject.AddComponent<MeshRenderer>();
                Setup(scarfR[i], mats.Lit);
                scarf[i] = s;
                if (art != null) scarfR[i].enabled = false;
            }

            shadow = new GameObject("BlobShadow").transform; shadow.SetParent(transform, false);
            var mb = new MeshBuilder();
            mb.AddQuad(new Vector2(1.4f, 1.4f), new Color32(0, 0, 0, 89), Matrix4x4.identity);
            var sm = mb.ToMesh("BlobShadow");
            shadow.gameObject.AddComponent<MeshFilter>().sharedMesh = sm;
            shadowR = shadow.gameObject.AddComponent<MeshRenderer>();
            var shMat = mats.CreateTextured(mats.UnlitAlpha, tex.Radial());
            Setup(shadowR, shMat, false);
            shadow.gameObject.SetActive(false);
        }

        void TryLoadArt()
        {
            var prefab = Resources.Load<GameObject>("Art/Sand/Rider");
            if (prefab == null) return;
            art = Instantiate(prefab, riderPart, false);
            art.name = "ArtRider";
            art.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            animator = art.GetComponentInChildren<Animator>();
            if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            artRenderers = art.GetComponentsInChildren<Renderer>(true);
            if (artRenderers.Length == 0) { GameLog.Warn("Art override Rider has no Renderer; using procedural model"); Destroy(art); art = null; return; }
            mpb = new MaterialPropertyBlock();
            riderR.enabled = false;
        }

        void SetMode(int mode)
        {
            if (animator == null || mode == lastMode) return;
            lastMode = mode;
            animator.SetInteger(ModeId, mode);
        }

        static void Setup(Renderer r, Material m, bool shadows = true)
        {
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            if (m != null) r.sharedMaterial = m;
        }

        public void SetLook(RiderDef rd, BoardDef bd)
        {
            if (rd != null) riderMf.sharedMesh = factory.RiderMesh(rd);
            if (art != null && rd != null)
            {
                Color tint = rd.id == ShopCatalog.DefaultRider ? Color.white : Color.Lerp(Color.white, rd.outfit, 0.35f);
                mpb.SetColor(ColorId, tint);
                for (int i = 0; i < artRenderers.Length; i++) artRenderers[i].SetPropertyBlock(mpb);
            }
            if (bd != null) boardMf.sharedMesh = factory.BoardMesh(bd);
            if (rd != null && (scarfMesh == null || !scarfColor.Equals(rd.scarf)))
            {
                if (scarfMesh != null) Destroy(scarfMesh);
                var mb = factory.Builder; mb.Clear();
                mb.AddBox(Vector3.zero, new Vector3(0.14f, 0.05f, 0.2f), rd.scarf, Matrix4x4.identity);
                scarfMesh = mb.ToMesh("Scarf");
                scarfColor = rd.scarf;
                for (int i = 0; i < ScarfSegments; i++) scarfMf[i].sharedMesh = scarfMesh;
            }
        }

        public void ResetView()
        {
            tumbling = false;
            body.localPosition = new Vector3(0, PivotY, 0);
            body.localRotation = Quaternion.identity;
            board.SetParent(body, false);
            board.localPosition = new Vector3(0, -PivotY, 0);
            board.localRotation = Quaternion.identity;
            SetVisible(true);
            shadow.gameObject.SetActive(false);
        }

        void SetVisible(bool v)
        {
            if (visible == v) return;
            visible = v;
            riderR.enabled = v && art == null; boardR.enabled = v;
            for (int i = 0; i < ScarfSegments; i++) scarfR[i].enabled = v && art == null;
            if (artRenderers != null) for (int i = 0; i < artRenderers.Length; i++) artRenderers[i].enabled = v;
        }

        public void BeginTumble(System.Random rng)
        {
            tumbling = true;
            tumbleOrigin = root.position;
            tumbleFwd = root.forward;
            tumbleUp = root.up;
            tumbleStartRot = root.rotation;
            tumbleAxis = new Vector3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f));
            if (tumbleAxis.sqrMagnitude < 0.01f) tumbleAxis = Vector3.right;
            tumbleAxis.Normalize();
            board.SetParent(transform, true);
            SetVisible(true);
            shadow.gameObject.SetActive(false);
        }

        public void EndTumble() { ResetView(); }

        /// <summary>Positions the rider from track space. Returns the rider world position.</summary>
        public Vector3 Apply(in RiderState st, TrackPath path, float radius, float dt, float unscaledTime)
        {
            if (tumbling)
            {
                float p = Mathf.Clamp01(1f - st.tumbleTimer / RiderPhysics.TumbleSeconds);
                SetMode(3);
                root.position = tumbleOrigin + tumbleFwd * (3f * p) + tumbleUp * (1.5f * Mathf.Sin(Mathf.PI * p));
                // The animated rider plays its own fall, so it only gets a light spin.
                float spin = art != null ? 140f : 720f;
                root.rotation = Quaternion.AngleAxis(spin * p * RiderPhysics.TumbleSeconds, tumbleAxis) * tumbleStartRot;
                board.position = tumbleOrigin + tumbleFwd * (1.5f * p) + tumbleUp * 0.1f;
                board.rotation = Quaternion.AngleAxis(200f * p, tumbleFwd) * tumbleStartRot;
                WorldPosition = root.position;
                BoardWorldPos = board.position;
                return WorldPosition;
            }

            path.GetFrame(st.s, out TrackFrame f);
            Vector3 n = CrossSection.Normal(f, st.theta);
            Vector3 surf = CrossSection.Surface(f, st.theta, radius);
            Vector3 pos = surf + n * st.h;
            Vector3 fwd = Vector3.ProjectOnPlane(f.fwd, n);
            if (fwd.sqrMagnitude < 1e-6f) fwd = f.fwd;
            root.position = pos;
            root.rotation = Quaternion.LookRotation(fwd, n);

            float lean = Mathf.Clamp(-st.thetaVel * 0.08f, -20f, 20f);
            body.localRotation = Quaternion.AngleAxis(-st.flipAngle, Vector3.right) * Quaternion.AngleAxis(lean, Vector3.forward);
            if (MenuIdle) SetMode(4);
            else if (!st.grounded) SetMode(st.flipAngle > 1f || st.holdSpinning ? 2 : 1);
            else SetMode(0);

            // scarf flutter (local to the body; allocation-free)
            flutterClock += dt;
            float sway = Mathf.Clamp(st.thetaVel * 0.004f, -0.3f, 0.3f);
            float speedK = Mathf.Clamp01(st.speed / 30f);
            for (int i = 0; i < ScarfSegments; i++)
            {
                float k = i + 1;
                float wave = Mathf.Sin(flutterClock * 14f - i * 0.9f) * 0.035f * k;
                var lp = new Vector3(-sway * k * 0.12f + wave * 0.5f, RiderModelBuilder.NeckHeight - PivotY - 0.02f * k * (1f - speedK) + wave, -0.12f - 0.17f * k);
                scarf[i].localPosition = lp;
                scarf[i].localRotation = Quaternion.Euler(wave * 120f, 0, 0);
            }

            // blink while invulnerable
            if (st.invulnTimer > 0f)
            {
                blinkClock += dt;
                SetVisible(((int)(blinkClock / 0.1f) & 1) == 0);
            }
            else { blinkClock = 0f; SetVisible(true); }

            // blob shadow while airborne
            bool air = st.h > 0.05f;
            if (shadow.gameObject.activeSelf != air) shadow.gameObject.SetActive(air);
            if (air)
            {
                shadow.position = surf + n * 0.02f;
                shadow.rotation = Quaternion.LookRotation(fwd, n);
                float sc = 1f / (1f + st.h * 0.25f);
                shadow.localScale = new Vector3(sc, 1f, sc);
            }

            WorldPosition = pos;
            BoardWorldPos = surf + n * 0.05f;
            return pos;
        }

        public void OnWorldShift(Vector3 delta)
        {
            tumbleOrigin += delta;
            if (tumbling)
            {
                root.position += delta;
                board.position += delta;
            }
            WorldPosition += delta;
            BoardWorldPos += delta;
        }

        void OnDestroy()
        {
            if (scarfMesh != null) Destroy(scarfMesh);
        }
    }
}
