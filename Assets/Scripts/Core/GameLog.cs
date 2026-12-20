using System.Diagnostics;
using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>All runtime logging. Prefixes every message with [SurfTour].</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class GameLog
    {
        const string Prefix = "[SurfTour] ";

        // Mutable statics: "logged once" flags. Reset on every Play entry (no-domain-reload safe).
        static bool trackRangeWarned;
        static bool saveErrorLogged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            trackRangeWarned = false;
            saveErrorLogged = false;
        }

        public static void Info(string msg) { UnityEngine.Debug.Log(Prefix + msg); }
        public static void Warn(string msg) { UnityEngine.Debug.LogWarning(Prefix + msg); }
        public static void Error(string msg) { UnityEngine.Debug.LogError(Prefix + msg); }

        [Conditional("SURFTOUR_VERBOSE")]
        public static void Verbose(string msg) { UnityEngine.Debug.Log(Prefix + msg); }

        /// <summary>One Warning per run for an out-of-window track query.</summary>
        public static void TrackRangeOnce()
        {
            if (trackRangeWarned) return;
            trackRangeWarned = true;
            Warn("Track query out of range");
        }

        public static void ResetTrackRangeWarning() { trackRangeWarned = false; }

        /// <summary>First save failure is an Error, later ones are Warnings.</summary>
        public static void SaveFailure(string msg)
        {
            if (!saveErrorLogged) { saveErrorLogged = true; Error(msg); }
            else Warn(msg);
        }
    }
}
