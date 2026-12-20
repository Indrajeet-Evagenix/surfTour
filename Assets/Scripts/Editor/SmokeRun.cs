using System.Text;
using SurfTour.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SurfTour.EditorTools
{
    /// <summary>
    /// Batch-mode smoke test: enters Play mode in Main.unity, starts a run, lets it ride, and exits with
    /// code 0 only if no Error or Exception was logged. -executeMethod SurfTour.EditorTools.SmokeRun.Run
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [InitializeOnLoad]
    public static class SmokeRun
    {
        const string Key = "SurfTour.SmokeRun.Active";
        static double startTime;
        static int phase;
        static int errors;
        static readonly StringBuilder report = new StringBuilder();

        static SmokeRun()
        {
            if (!SessionState.GetBool(Key, false)) return;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            ProjectSetup.Run(false);
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath);
            SessionState.SetBool(Key, true);
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            // The editor's own search indexer can throw on a batch-mode startup; it is not game code.
            if (stack != null && stack.Contains("UnityEditor.Search")) { report.AppendLine("IGNORED editor-internal: " + msg); return; }
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errors++;
                report.AppendLine("ERROR: " + msg);
            }
            else if (type == LogType.Warning && msg.StartsWith("[SurfTour]"))
                report.AppendLine("WARN: " + msg);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            var gc = GameController.Instance;
            if (gc == null) return;
            if (startTime == 0) startTime = EditorApplication.timeSinceStartup;
            double t = EditorApplication.timeSinceStartup - startTime;
            if (phase == 0 && t > 2)
            {
                report.AppendLine("Boot state: " + gc.State);
                report.AppendLine("Locked start refused: " + !gc.TryStartRun("lava") + " state " + gc.State);
                bool ok = gc.TryStartRun("sand");
                report.AppendLine("Start sand: " + ok + " state " + gc.State);
                phase = 1;
            }
            else if (phase == 1 && t > 20)
            {
                var s = gc.Session;
                report.AppendLine("After ride: state " + gc.State + " dist " + (s != null ? s.MaxDistance : -1) + " coins " + (s != null ? s.coinsThisRun : -1));
                if (gc.State == GameState.Playing) gc.PauseRun();
                if (gc.State == GameState.Paused || gc.State == GameState.GameOver) gc.GoHome();
                phase = 2;
            }
            else if (phase == 2 && t > 22)
            {
                report.AppendLine("Final state: " + gc.State);
                Finish();
            }
            else if (t > 60) { report.AppendLine("Timeout"); errors++; Finish(); }
        }

        static void Finish()
        {
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            report.AppendLine("Errors: " + errors);
            System.IO.Directory.CreateDirectory("Builds");
            System.IO.File.WriteAllText("Builds/smoke.txt", report.ToString());
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
    }
}
