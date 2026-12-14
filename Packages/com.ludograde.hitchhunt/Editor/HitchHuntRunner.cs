using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>Loads a saved Profiler capture, analyzes it and writes the report. Used by the window and by batch mode.</summary>
    public static class HitchHuntRunner
    {
        public const string DefaultReportFolder = "HitchHuntReports";

        public static SpikeReport AnalyzeCapture(string capturePath, AnalyzerSettings settings)
        {
            if (string.IsNullOrEmpty(capturePath) || !File.Exists(capturePath))
                throw new FileNotFoundException("No Profiler capture at this path.", capturePath);

            if (!ProfilerDriver.LoadProfile(capturePath, false))
                throw new InvalidOperationException($"Unity could not load the capture at {capturePath}. Save it as a .data file from the Profiler window.");

            SpikeReport report = SpikeAnalyzer.Analyze(new ProfilerFrameSource(settings.ExcludeEditorLoop), settings);
            report.editorLoopExcluded = settings.ExcludeEditorLoop;
            report.capture = Path.GetFileName(capturePath);
            report.unityVersion = Application.unityVersion;
            return report;
        }

        public static string WriteReport(SpikeReport report, string outputPath)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            File.WriteAllText(outputPath, JsonUtility.ToJson(report, true));
            return Path.GetFullPath(outputPath);
        }

        /// <summary>Report path next to the project: HitchHuntReports/capture-name.hitchhunt.json.</summary>
        public static string DefaultReportPath(string capturePath) =>
            Path.Combine(DefaultReportFolder, Path.GetFileNameWithoutExtension(capturePath) + ".hitchhunt.json");

        /// <summary>
        /// Batch mode entry point. Close the project in the Editor first, then run:
        /// Unity -batchmode -nographics -projectPath PROJECT -executeMethod LudoGrade.HitchHunt.Editor.HitchHuntRunner.RunFromCommandLine
        ///   -hitchhuntCapture CAPTURE.data [-hitchhuntOut REPORT.json] [-hitchhuntHz 72] [-hitchhuntBudgetMs 13.9] [-hitchhuntKeepEditorLoop] -logFile -
        /// Exits with 0 on success, 1 on failure.
        /// </summary>
        public static void RunFromCommandLine()
        {
            int exitCode = 0;

            try
            {
                string[] args = Environment.GetCommandLineArgs();
                string capturePath = GetArgument(args, "-hitchhuntCapture");
                if (string.IsNullOrEmpty(capturePath))
                    throw new ArgumentException("Pass the capture with -hitchhuntCapture <path to .data file>.");

                AnalyzerSettings settings = new()
                {
                    TargetHz = ParseInt(GetArgument(args, "-hitchhuntHz"), 60),
                    BudgetMs = ParseFloat(GetArgument(args, "-hitchhuntBudgetMs"), 0f),
                    ExcludeEditorLoop = !HasFlag(args, "-hitchhuntKeepEditorLoop"),
                };

                string outputPath = GetArgument(args, "-hitchhuntOut");
                if (string.IsNullOrEmpty(outputPath))
                    outputPath = DefaultReportPath(capturePath);

                SpikeReport report = AnalyzeCapture(capturePath, settings);
                string written = WriteReport(report, outputPath);
                Debug.Log($"[HitchHunt] {report.framesOverBudget} of {report.frameCount} frames over {report.budgetMs} ms. Report: {written}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[HitchHunt] {exception.Message}");
                exitCode = 1;
            }

            EditorApplication.Exit(exitCode);
        }

        public static string GetArgument(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];

            return string.Empty;
        }

        public static bool HasFlag(string[] args, string name)
        {
            foreach (string arg in args)
                if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }

        private static int ParseInt(string value, int fallback) =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : fallback;

        private static float ParseFloat(string value, float fallback) =>
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result) ? result : fallback;
    }
}
