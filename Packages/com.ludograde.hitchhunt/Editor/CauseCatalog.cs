using System;
using System.Collections.Generic;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>
    /// Maps Profiler marker names to the cause ids in skills/hitchhunt/references/spike-causes.md.
    /// Keep the two in step: every id here has an entry there with its fix and source.
    /// </summary>
    public static class CauseCatalog
    {
        public const string GcCollect = "gc-collect";
        public const string GcAlloc = "gc-alloc";
        public const string InstantiateBurst = "instantiate-burst";
        public const string DestroyBurst = "destroy-burst";
        public const string ShaderCompile = "shader-compile";
        public const string Physics = "physics";
        public const string UiRebuild = "ui-rebuild";
        public const string SyncLoad = "sync-load";
        public const string UploadBufferResize = "upload-buffer-resize";
        public const string Jit = "jit";
        public const string ExpensiveApi = "expensive-api";
        public const string GpuWait = "gpu-wait";
        public const string JobWait = "job-wait";
        public const string Script = "script";
        public const string Unknown = "unknown";

        public const string GcAllocMarker = "GC.Alloc";
        public const string EditorLoopMarker = "EditorLoop";

        /// <summary>The Profiler's own bookkeeping. Never a cause worth reporting, so it is left out of top markers.</summary>
        public static bool IsProfilerOverhead(string markerName) =>
            markerName.StartsWith("Profiler.", StringComparison.Ordinal);

        private static readonly Rule[] Rules =
        {
            new(GcCollect, exact: new[] { "GC.Collect" }),
            new(ShaderCompile, exact: new[] { "Shader.CreateGPUProgram", "CreateGPUProgram", "Shader.Parse" }),
            new(UiRebuild, exact: new[] { "Canvas.SendWillRenderCanvases", "Canvas.BuildBatch", "UGUI.Rendering.UpdateBatches", "PostLateUpdate.UpdateRectTransform" }, prefixes: new[] { "CanvasUpdate.", "CanvasRenderer.Sync" }),
            new(UploadBufferResize, exact: new[] { "AsyncUploadManager.AsyncBufferResized", "AsyncUploadManager.AsyncBufferDelete" }),
            new(Jit, exact: new[] { "Mono.JIT" }),
            new(ExpensiveApi, exact: new[] { "Animation.DestroyAnimationClip", "Animation.AddClip", "Animation.RemoveClip", "Animation.Clone", "Animation.Deactivate", "Rigidbody.SetKinematic" }),
            new(GpuWait, exact: new[] { "Gfx.WaitForPresentOnGfxThread", "Gfx.PresentFrame", "WaitForTargetFPS", "Gfx.WaitForRenderThread" }, suffixes: new[] { ".WaitForLastPresent" }),
            new(SyncLoad, exact: new[] { "AssetBundle.asset", "AssetBundle.allAssets", "File.Read", "File.Open", "ReadObjectFromSerializedFile" }, prefixes: new[] { "Loading.", "Resources.Load", "SerializedFile" }),
            new(JobWait, exact: new[] { "Semaphore.WaitForSignal", "JobHandle.Complete", "WaitForJobGroupID" }),
            new(InstantiateBurst, exact: new[] { "GameObject.ActivateAwakeRecursively" }, prefixes: new[] { "Instantiate" }),
            new(DestroyBurst, exact: new[] { "GameObject.Deactivate" }, prefixes: new[] { "Destroy" }),
            new(Physics, prefixes: new[] { "Physics.", "Px", "PhysX." }),
        };

        /// <summary>The cause id for a marker name, or an empty string when the marker is not a known cause.</summary>
        public static string Classify(string markerName)
        {
            if (string.IsNullOrEmpty(markerName) || markerName == GcAllocMarker)
                return string.Empty;

            foreach (Rule rule in Rules)
                if (rule.Matches(markerName))
                    return rule.Id;

            return string.Empty;
        }

        /// <summary>
        /// The cause for a top marker: a known cause, "script" for a script method sample, or "unknown" for anything else
        /// (an engine marker the catalog does not know, a custom ProfilerMarker, or the Profiler's unaccounted time).
        /// </summary>
        public static string ClassifyMarker(string markerName)
        {
            string cause = Classify(markerName);
            if (cause.Length > 0)
                return cause;

            return IsScriptMarker(markerName) ? Script : Unknown;
        }

        /// <summary>
        /// True for samples Unity writes for script methods: "Assembly.dll!Namespace::Class.Method() [Invoke]" in Unity 6,
        /// "Class.Method()" in older versions.
        /// </summary>
        public static bool IsScriptMarker(string markerName) =>
            !string.IsNullOrEmpty(markerName)
            && (markerName.Contains(".dll!", StringComparison.Ordinal) || markerName.Contains("()", StringComparison.Ordinal));

        private readonly struct Rule
        {
            public readonly string Id;
            private readonly string[] _exact;
            private readonly string[] _prefixes;
            private readonly string[] _suffixes;

            public Rule(string id, string[] exact = null, string[] prefixes = null, string[] suffixes = null)
            {
                Id = id;
                _exact = exact ?? Array.Empty<string>();
                _prefixes = prefixes ?? Array.Empty<string>();
                _suffixes = suffixes ?? Array.Empty<string>();
            }

            public bool Matches(string name)
            {
                foreach (string exact in _exact)
                    if (string.Equals(name, exact, StringComparison.Ordinal))
                        return true;

                foreach (string prefix in _prefixes)
                    if (name.StartsWith(prefix, StringComparison.Ordinal))
                        return true;

                foreach (string suffix in _suffixes)
                    if (name.EndsWith(suffix, StringComparison.Ordinal))
                        return true;

                return false;
            }
        }

        /// <summary>Every cause id the catalog can report, for tests and the skill's reference check.</summary>
        public static IReadOnlyList<string> AllIds { get; } = new[]
        {
            GcCollect, GcAlloc, InstantiateBurst, DestroyBurst, ShaderCompile, Physics, UiRebuild,
            SyncLoad, UploadBufferResize, Jit, ExpensiveApi, GpuWait, JobWait, Script, Unknown,
        };
    }
}
