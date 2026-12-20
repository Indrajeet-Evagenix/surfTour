using SurfTour.Config;
using SurfTour.Gameplay.Visuals;
using SurfTour.Track;
using UnityEngine;
using UnityEngine.Rendering;

namespace SurfTour.Gameplay
{
    /// <summary>Light, ambient, fog, sky dome, sun and the ground plane that follows the camera (design 11.3).</summary>
    public sealed class EnvironmentBuilder : MonoBehaviour
    {
        public const int PreviewLayer = 31;

        Transform sky, sun, ground;
        TrackGenerator gen;
        float slopeDeg;
        Vector3 sunDir;
        Material groundMat;
        float cosG;

        public Light WorldLight { get; private set; }

        public static void ApplyRenderSettings()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = DesertPalette.Fog;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DesertPalette.Hex(0xB9D3E6);
            RenderSettings.ambientEquatorColor = DesertPalette.Hex(0xE6C49A);
            RenderSettings.ambientGroundColor = DesertPalette.Hex(0x9A7450);
            RenderSettings.ambientLight = DesertPalette.Ambient;
        }

        public void Init(GameTuning t, MaterialLibrary mats, ProceduralTextures tex, TrackGenerator generator)
        {
            gen = generator;
            slopeDeg = t.track.groundSlopeDeg;
            cosG = Mathf.Cos(slopeDeg * Mathf.Deg2Rad);
            ApplyRenderSettings();

            var lightGo = new GameObject("WorldLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            WorldLight = lightGo.AddComponent<Light>();
            WorldLight.type = LightType.Directional;
            WorldLight.color = DesertPalette.LightColor;
            WorldLight.intensity = 1.25f;
            WorldLight.shadows = LightShadows.Soft;
            WorldLight.shadowStrength = 0.75f;
            WorldLight.shadowBias = 0.06f;
            WorldLight.shadowNormalBias = 0.5f;
            WorldLight.cullingMask = ~(1 << PreviewLayer);

            var mb = new MeshBuilder();
            // sky dome (outward winding, drawn with Cull Front)
            mb.AddSphereGradient(600f, 8, 16, Matrix4x4.identity, SkyColor, DesertPalette.SkyHorizon);
            sky = MakeRenderer("SkyDome", mb.ToMesh("SkyDome"), mats.UnlitOpaque).transform;

            // sun disc
            mb.Clear();
            mb.AddQuad(new Vector2(70f, 70f), DesertPalette.Sun, Matrix4x4.identity);
            var sunMat = mats.CreateTextured(mats.UnlitAlpha, tex.Radial(), 1001);
            sun = MakeRenderer("Sun", mb.ToMesh("Sun"), sunMat).transform;
            sunDir = Quaternion.Euler(-25f, 20f, 0f) * Vector3.forward;

            // ground
            mb.Clear();
            mb.AddQuad(new Vector2(1400f, 1400f), DesertPalette.Ground, Matrix4x4.identity);
            groundMat = mats.CreateTextured(mats.Lit, tex.Sand());
            if (groundMat != null) groundMat.mainTextureScale = new Vector2(1400f / 4f, 1400f / 4f);
            ground = MakeRenderer("Ground", mb.ToMesh("Ground"), groundMat != null ? groundMat : mats.Lit).transform;
            ground.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        static Color32 SkyColor(float elev)
        {
            float deg = Mathf.Asin(Mathf.Clamp(elev, -1f, 1f)) * Mathf.Rad2Deg;
            if (deg <= 0f) return DesertPalette.SkyHorizon;
            if (deg < 20f) return Color32.Lerp(DesertPalette.SkyHorizon, DesertPalette.SkyMid, deg / 20f);
            return Color32.Lerp(DesertPalette.SkyMid, DesertPalette.SkyZenith, Mathf.Clamp01((deg - 20f) / 60f));
        }

        GameObject MakeRenderer(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (mat != null) r.sharedMaterial = mat;
            return go;
        }

        /// <summary>Keeps sky, sun and ground centred on the camera. Reads the ground plane from the generator.</summary>
        public void Follow(Vector3 camPos)
        {
            sky.position = camPos;
            sun.position = camPos + sunDir * 560f;
            sun.rotation = Quaternion.FromToRotation(Vector3.up, -sunDir);
            ground.position = new Vector3(camPos.x, gen.GroundY(camPos.z) - 0.02f, camPos.z);
            ground.rotation = Quaternion.Euler(slopeDeg, 0f, 0f);
            if (groundMat != null)
            {
                float ux = (camPos.x + gen.XOffset) / 4f, uz = gen.UnshiftZ(camPos.z) / (4f * cosG);
                groundMat.mainTextureOffset = new Vector2(ux - Mathf.Floor(ux), uz - Mathf.Floor(uz));
            }
        }
    }
}
