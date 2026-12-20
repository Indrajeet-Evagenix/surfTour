using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay.Visuals;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Board spray and landing bursts in a custom simulation space (design 11.5, 28 finding 10).</summary>
    public sealed class SandSprayFx : MonoBehaviour, IWorldShiftListener
    {
        ParticleSystem ps;
        Transform anchor;
        ParticleSystem.EmitParams emit;
        float emitAccum;
        readonly System.Random rng = new System.Random(77);

        public void Init(MaterialLibrary mats, ProceduralTextures tex)
        {
            anchor = new GameObject("SprayAnchor").transform;
            anchor.SetParent(transform.parent, false);
            anchor.position = Vector3.zero;

            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Custom;
            main.customSimulationSpace = anchor;
            main.maxParticles = 200;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startSpeed = 0f;
            main.startColor = (Color)DesertPalette.Spray;
            main.gravityModifier = 0.4f;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var mat = mats.CreateTextured(mats.UnlitAlpha, tex.SoftDot());
            if (mat != null) r.sharedMaterial = mat;
            emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            ps.Play();
        }

        void EmitOne(Vector3 worldPos, Vector3 velocity)
        {
            emit.position = worldPos - anchor.position;
            emit.velocity = velocity;
            ps.Emit(emit, 1);
        }

        /// <summary>Continuous trail while grounded.</summary>
        public void Trail(Vector3 boardPos, Vector3 fwd, Vector3 n, Vector3 right, float speed, float dt)
        {
            emitAccum += speed * dt * 1.2f;
            int count = (int)emitAccum;
            emitAccum -= count;
            if (count > 6) count = 6;
            for (int i = 0; i < count; i++)
                EmitOne(boardPos, -fwd * 2f + n * 3f + right * rng.Range(-2f, 2f));
        }

        public void Burst(Vector3 boardPos, Vector3 fwd, Vector3 n, Vector3 right)
        {
            for (int i = 0; i < 25; i++)
                EmitOne(boardPos, -fwd * rng.Range(0f, 3f) + n * rng.Range(1.5f, 4.5f) + right * rng.Range(-4f, 4f));
        }

        public void Clear()
        {
            ps.Clear(true);
            anchor.position = Vector3.zero;
            emitAccum = 0f;
        }

        public void OnWorldShift(Vector3 delta) { anchor.position += delta; }
    }
}
