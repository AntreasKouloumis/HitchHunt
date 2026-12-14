using System.Collections.Generic;
using System.IO;
using LudoGrade.HitchHunt.Editor;
using UnityEditor;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab.Editor
{
    /// <summary>Scores a Planted Spikes capture: how many of the planted spikes HitchHunt found with the right cause.</summary>
    public static class PlantedSpikesEvaluator
    {
        [MenuItem("Tools/HitchHunt Lab/Evaluate Capture...")]
        public static void EvaluateFromMenu()
        {
            string capturePath = EditorUtility.OpenFilePanel("Planted Spikes capture", string.Empty, "data");
            if (string.IsNullOrEmpty(capturePath))
                return;

            try
            {
                EditorUtility.DisplayProgressBar("HitchHunt Lab", "Analyzing the capture", 0.3f);
                EvalResult result = Evaluate(capturePath, 60);
                Debug.Log(Describe(result));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        public static EvalResult Evaluate(string capturePath, int targetHz)
        {
            AnalyzerSettings settings = new() { TargetHz = targetHz, MaxSpikes = 100000 };
            SpikeReport report = HitchHuntRunner.AnalyzeCapture(capturePath, settings);

            List<PlantedFlag> flags = PlantedSpikeEval.FindFlags(new ProfilerFrameSource(settings.ExcludeEditorLoop));
            EvalResult result = PlantedSpikeEval.Score(flags, report);

            string folder = HitchHuntRunner.DefaultReportFolder;
            string name = Path.GetFileNameWithoutExtension(capturePath);
            HitchHuntRunner.WriteReport(report, Path.Combine(folder, name + ".hitchhunt.json"));
            File.WriteAllText(Path.Combine(folder, name + ".eval.json"), JsonUtility.ToJson(result, true));
            return result;
        }

        public static string Describe(EvalResult result)
        {
            System.Text.StringBuilder text = new();
            text.AppendLine($"[HitchHunt Lab] Detected {result.detected} of {result.planted} planted spikes ({result.detectionRate:P0}) at {result.budgetMs} ms. {result.unplantedSpikes} other spike frames.");

            foreach (CauseScore score in result.byCause)
            {
                string missed = score.missedFrames.Count > 0 ? $"  missed frames: {string.Join(", ", score.missedFrames)}" : string.Empty;
                text.AppendLine($"  {score.cause}: {score.detected}/{score.planted}{missed}");
            }

            return text.ToString();
        }
    }
}
