#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZombieGame.Editor.Build
{
    /// <summary>
    /// Turns the project into something that can be double-clicked.
    /// </summary>
    /// <remarks>
    /// Playing in the editor and playing the game are not the same test: the editor runs scenes
    /// that were never packed, with every asset already imported and a console to catch what
    /// goes wrong quietly. A player is the first thing that says whether a scene is actually
    /// reachable from the boot scene and whether anything was only ever wired up by hand.
    /// Deliberately plain — one target, one output folder, the scene list the project already
    /// keeps. PROJECT.md calls for Windows first, and a build that needs arguments to run is a
    /// build nobody runs.
    /// </remarks>
    public static class WindowsPlayer
    {
        /// <summary>Where the player is written, relative to the project folder.</summary>
        private const string OutputFolder = "Builds/Windows";

        /// <summary>The name of the thing the player double-clicks.</summary>
        private const string ExecutableName = "ZombieGame.exe";

        /// <summary>Builds a Windows player and says where it went.</summary>
        [MenuItem("ZombieGame/Build/Windows Player")]
        public static void Build()
        {
            BuildReport report = Run();
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(OutputPath());
            }
        }

        /// <summary>
        /// The entry point for a build started from the command line.
        /// </summary>
        /// <remarks>
        /// Sets the exit code itself rather than relying on <c>-quit</c>, so a failed build is a
        /// failed command instead of a success with an error buried in the log.
        /// </remarks>
        public static void BuildFromCommandLine()
        {
            BuildReport report;
            try
            {
                report = Run();
            }
            catch (Exception error)
            {
                Debug.LogError($"[Build] it threw: {error}");
                EditorApplication.Exit(1);
                return;
            }

            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static BuildReport Run()
        {
            string[] scenes = EnabledScenes();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException(
                    "no scenes are enabled in the build settings; the player would start on an "
                    + "empty screen.");
            }

            string output = OutputPath();
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };

            Debug.Log($"[Build] building {scenes.Length} scenes into {output}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(
                    $"[Build] done: {output}, {summary.totalSize / (1024 * 1024)} MB, "
                    + $"{summary.totalTime:mm\\:ss}");
            }
            else
            {
                Debug.LogError($"[Build] {summary.result} with {summary.totalErrors} errors.");
            }

            return report;
        }

        /// <summary>
        /// The scenes the project is set to ship, in the order it lists them.
        /// </summary>
        /// <remarks>
        /// Read from the build settings rather than named here, so adding a scene is one place
        /// to change and the player always boots the same scene the editor does.
        /// </remarks>
        private static string[] EnabledScenes()
        {
            var paths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    paths.Add(scene.path);
                }
            }

            return paths.ToArray();
        }

        private static string OutputPath()
        {
            string project = Path.GetDirectoryName(Application.dataPath)!;
            return Path.Combine(project, OutputFolder, ExecutableName);
        }
    }
}
