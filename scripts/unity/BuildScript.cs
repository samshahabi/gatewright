// Nach unity/Assets/Editor/ kopieren, sobald das Unity Projekt existiert. UNGETESTET.
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Gatewright.EditorTools
{
    public static class BuildScript
    {
        public static void BuildIOS()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { UnityEngine.Debug.LogError("Keine aktiven Szenen in den Build Settings."); EditorApplication.Exit(2); return; }
            var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = "../Builds/iOS", target = BuildTarget.iOS, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(opts);
            bool ok = report.summary.result == BuildResult.Succeeded;
            UnityEngine.Debug.Log("Build Ergebnis: " + report.summary.result + ", Fehler: " + report.summary.totalErrors);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
