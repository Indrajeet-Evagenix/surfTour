using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Chase camera with smoothing, FOV kick, crash shake and menu orbit (design 10).</summary>
    public sealed class CameraRig : MonoBehaviour, IWorldShiftListener
    {
        public Camera Cam { get; private set; }

        CameraTuning c;
        float radius, boostMax;
        Vector3 pos, vel;
        Quaternion rot = Quaternion.identity;
        float kick, shakeTimer;

        public void Init(GameTuning t)
        {
            c = t.cam; radius = t.track.pipeRadius; boostMax = Mathf.Max(0.01f, t.rider.boostMax);
            gameObject.tag = "MainCamera";
            Cam = gameObject.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = DesertPalette.Fog;
            Cam.cullingMask = ~(1 << EnvironmentBuilder.PreviewLayer);
            Cam.nearClipPlane = 0.3f;
            Cam.farClipPlane = 650f;
            Cam.fieldOfView = c.fov;
            gameObject.AddComponent<AudioListener>();
        }

        public void LandingKick() { kick = c.landKickFov; }
        public void Shake() { shakeTimer = c.shakeTime; }

        void Desired(in RiderState st, TrackPath path, Vector3 riderPos, out Vector3 desiredPos, out Vector3 lookAt, out Vector3 up)
        {
            path.GetFrame(st.s, out TrackFrame f);
            Vector3 anchor = CrossSection.Surface(f, st.theta * c.lateralFollow, radius);
            desiredPos = anchor - f.fwd * c.back + f.up * c.up;
            lookAt = riderPos + f.fwd * c.lookAhead + f.up * 1.0f;
            up = Vector3.Slerp(f.up, CrossSection.Normal(f, st.theta), 0.15f);
        }

        /// <summary>Jumps straight to the desired pose with zero velocity.</summary>
        public void Snap(in RiderState st, TrackPath path, Vector3 riderPos)
        {
            Desired(st, path, riderPos, out pos, out Vector3 look, out Vector3 up);
            vel = Vector3.zero;
            rot = Quaternion.LookRotation(look - pos, up);
            kick = 0f; shakeTimer = 0f;
            transform.SetPositionAndRotation(pos, rot);
        }

        public void Tick(CameraTick mode, in RiderState st, TrackPath path, Vector3 riderPos, float dt, float unscaledTime)
        {
            if (mode == CameraTick.None) return;
            if (mode == CameraTick.MenuOrbit)
            {
                path.GetFrame(st.s, out TrackFrame f);
                float yaw = 12f * Mathf.Sin(unscaledTime * Mathf.PI * 2f / 8f);
                Vector3 offset = Quaternion.AngleAxis(yaw + 25f, f.up) * (-f.fwd * 7f) + f.up * 2.6f;
                Vector3 target = riderPos + offset;
                float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                pos = Vector3.SmoothDamp(pos, target, ref vel, 0.25f, Mathf.Infinity, udt);
                rot = Quaternion.LookRotation(riderPos + f.up * 1.1f - pos, f.up);
                Cam.fieldOfView = c.fov;
                transform.SetPositionAndRotation(pos, rot);
                return;
            }

            if (dt <= 0f) return;
            Desired(st, path, riderPos, out Vector3 desired, out Vector3 lookAt, out Vector3 upBlend);
            pos = Vector3.SmoothDamp(pos, desired, ref vel, c.posSmooth, Mathf.Infinity, dt);
            Vector3 dir = lookAt - pos;
            if (dir.sqrMagnitude > 1e-4f)
                rot = Quaternion.Slerp(rot, Quaternion.LookRotation(dir, upBlend), 1f - Mathf.Exp(-c.rotSharpness * dt));

            kick = Mathf.Max(0f, kick - kick * dt / 0.6f * 3f);
            Cam.fieldOfView = c.fov + st.boost / boostMax * c.boostFov + kick;

            Vector3 shake = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer -= dt;
                float a = c.shakeAmp * Mathf.Clamp01(shakeTimer / c.shakeTime);
                float tt = Time.time * 25f;
                shake = new Vector3(Mathf.PerlinNoise(tt, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, tt) - 0.5f, 0f) * (2f * a);
            }
            transform.SetPositionAndRotation(pos + rot * shake, rot);
        }

        public void OnWorldShift(Vector3 delta)
        {
            pos += delta;
            transform.position += delta;
        }
    }
}
