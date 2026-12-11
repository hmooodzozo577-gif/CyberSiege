using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CyberSiege.EditorTools
{
    /// <summary>
    /// Windows x64 player build into Builds/Windows/CyberSiege.exe and a plain-text BuildReport summary in Docs/Evidence.
    /// Menu: Cyber Siege > Build Windows x64.
    /// Batch: Unity -batchmode -quit -projectPath . -executeMethod CyberSiege.EditorTools.BuildScript.BuildWindows -logFile build.log
    /// </summary>
    public static class BuildScript
    {
        [MenuItem("Cyber Siege/Build Windows x64", priority = 20)]
        public static void BuildWindows()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(projectRoot, "Builds", "Windows");
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outDir, "CyberSiege.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            var sb = new StringBuilder();
            sb.AppendLine("Cyber Siege - Windows x64 BuildReport");
            sb.AppendLine("Date: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Unity: " + Application.unityVersion);
            sb.AppendLine("Result: " + summary.result);
            sb.AppendLine("Platform: " + summary.platform);
            sb.AppendLine("Output: " + summary.outputPath);
            sb.AppendLine("Total size (bytes): " + summary.totalSize);
            sb.AppendLine("Build time: " + summary.totalTime);
            sb.AppendLine("Errors: " + summary.totalErrors + ", Warnings: " + summary.totalWarnings);
            sb.AppendLine("Scenes: " + string.Join(", ", scenes));
            sb.AppendLine("Scripting backend: " + PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone));
            sb.AppendLine();
            sb.AppendLine("Steps:");
            foreach (var step in report.steps)
                sb.AppendLine($"  {step.name} ({step.duration.TotalSeconds:0.0}s)");
            sb.AppendLine();
            sb.AppendLine("Messages (errors/warnings):");
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Warning)
                        sb.AppendLine($"  [{m.type}] {m.content.Split('\n')[0]}");

            string evidence = Path.Combine(projectRoot, "Docs", "Evidence");
            Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence, "build_report.txt"), sb.ToString());

            string readme = Path.Combine(projectRoot, "Docs", "Build-README.txt");
            if (File.Exists(readme)) File.Copy(readme, Path.Combine(outDir, "README.txt"), true);
            string burst = Path.Combine(outDir, "CyberSiege_BurstDebugInformation_DoNotShip");
            if (Directory.Exists(burst)) Directory.Delete(burst, true);

            Debug.Log(sb.ToString());
            if (summary.result != BuildResult.Succeeded)
                throw new Exception("Windows build failed: " + summary.result);
        }
    }
}
