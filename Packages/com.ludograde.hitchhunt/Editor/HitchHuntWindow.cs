using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>Window > Analysis > HitchHunt: pick a capture, set the target refresh rate, analyze, export the report.</summary>
    public sealed class HitchHuntWindow : EditorWindow
    {
        private static readonly int[] RefreshRates = { 60, 72, 90, 120 };
        private static readonly string[] RefreshRateLabels = { "60 Hz (16.67 ms)", "72 Hz (13.89 ms)", "90 Hz (11.11 ms)", "120 Hz (8.33 ms)" };

        [SerializeField] private string _capturePath = string.Empty;
        [SerializeField] private int _refreshRateIndex;
        [SerializeField] private float _budgetOverrideMs;
        [SerializeField] private bool _excludeEditorLoop = true;

        private SpikeReport _report;
        private string _error = string.Empty;
        private Vector2 _scroll;

        [MenuItem("Window/Analysis/HitchHunt")]
        public static void Open() => GetWindow<HitchHuntWindow>("HitchHunt");

        private void OnGUI()
        {
            DrawCaptureField();

            _refreshRateIndex = EditorGUILayout.Popup("Target refresh rate", _refreshRateIndex, RefreshRateLabels);
            _budgetOverrideMs = EditorGUILayout.FloatField(new GUIContent("Budget override (ms)", "0 uses the refresh rate's budget."), _budgetOverrideMs);
            _excludeEditorLoop = EditorGUILayout.Toggle(new GUIContent("Ignore Editor overhead", "Leave EditorLoop out of frame times. Only matters for captures made in Play mode."), _excludeEditorLoop);

            using (new EditorGUI.DisabledScope(!File.Exists(_capturePath)))
                if (GUILayout.Button("Analyze capture"))
                    Analyze();

            if (_error.Length > 0)
                EditorGUILayout.HelpBox(_error, MessageType.Error);

            if (_report != null)
                DrawReport();
        }

        private void DrawCaptureField()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _capturePath = EditorGUILayout.TextField("Capture (.data)", _capturePath);
                if (GUILayout.Button("Browse", GUILayout.Width(70f)))
                {
                    string folder = string.IsNullOrEmpty(_capturePath) ? string.Empty : Path.GetDirectoryName(_capturePath);
                    string picked = EditorUtility.OpenFilePanel("Profiler capture", folder, "data");
                    if (!string.IsNullOrEmpty(picked))
                        _capturePath = picked;
                }
            }
        }

        private void Analyze()
        {
            _error = string.Empty;
            AnalyzerSettings settings = new() { TargetHz = RefreshRates[_refreshRateIndex], BudgetMs = _budgetOverrideMs, ExcludeEditorLoop = _excludeEditorLoop };

            try
            {
                EditorUtility.DisplayProgressBar("HitchHunt", "Reading the capture", 0.5f);
                _report = HitchHuntRunner.AnalyzeCapture(_capturePath, settings);
            }
            catch (Exception exception)
            {
                _report = null;
                _error = exception.Message;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void DrawReport()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{_report.framesOverBudget} of {_report.frameCount} frames over {_report.budgetMs} ms", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Median {_report.stats.medianMs} ms · p95 {_report.stats.p95Ms} ms · p99 {_report.stats.p99Ms} ms · worst {_report.stats.worstMs} ms (frame {_report.stats.worstFrame})");

            if (GUILayout.Button("Export report (JSON)"))
                Export();

            if (_report.offenders.Count > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Recurring offenders", EditorStyles.boldLabel);
                foreach (Offender offender in _report.offenders)
                    EditorGUILayout.LabelField($"{offender.name}  [{offender.cause}]", $"{offender.spikeFrames} spikes · max {offender.maxSelfMs} ms");
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Worst frames", EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (SpikeFrame spike in _report.spikes)
                DrawSpike(spike);
            EditorGUILayout.EndScrollView();
        }

        private static void DrawSpike(SpikeFrame spike)
        {
            string cause = spike.causes.Count > 0 ? spike.causes[0].id : "script";
            string top = spike.topMarkers.Count > 0 ? $"{spike.topMarkers[0].name} {spike.topMarkers[0].selfMs} ms" : "no samples";
            EditorGUILayout.LabelField($"Frame {spike.frameIndex}: {spike.frameTimeMs} ms (+{spike.overBudgetMs})", $"{cause} · {top}");
        }

        private void Export()
        {
            string defaultPath = HitchHuntRunner.DefaultReportPath(_capturePath);
            string path = EditorUtility.SaveFilePanel("Save HitchHunt report", Path.GetDirectoryName(Path.GetFullPath(defaultPath)), Path.GetFileName(defaultPath), "json");
            if (string.IsNullOrEmpty(path))
                return;

            string written = HitchHuntRunner.WriteReport(_report, path);
            EditorUtility.RevealInFinder(written);
        }
    }
}
