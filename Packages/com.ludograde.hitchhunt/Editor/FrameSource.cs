using System.Collections.Generic;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>
    /// Where the analyzer reads frames from. The Profiler implementation reads a loaded capture;
    /// tests use a fake, so the analysis runs without Unity's Profiler.
    /// </summary>
    public interface IFrameSource
    {
        int FirstFrame { get; }
        int LastFrame { get; }

        /// <summary>CPU time of the frame on the main thread, or NaN when the frame has no data.</summary>
        float GetFrameTimeMs(int frameIndex);

        /// <summary>Every sample of the frame on the main thread, parents before their children.</summary>
        FrameSample ReadFrame(int frameIndex);
    }

    public sealed class FrameSample
    {
        public int FrameIndex { get; }
        public float FrameTimeMs { get; }
        public List<SampleNode> Nodes { get; }

        public FrameSample(int frameIndex, float frameTimeMs, List<SampleNode> nodes)
        {
            FrameIndex = frameIndex;
            FrameTimeMs = frameTimeMs;
            Nodes = nodes;
        }
    }

    /// <summary>One item of the frame hierarchy. Path holds the names from the root down, joined with '/'.</summary>
    public readonly struct SampleNode
    {
        public readonly string Name;
        public readonly string Path;
        public readonly float SelfMs;
        public readonly float TotalMs;
        public readonly int Calls;
        public readonly long GcBytes;
        public readonly string Callstack;

        public SampleNode(string name, string path, float selfMs, float totalMs, int calls, long gcBytes = 0, string callstack = "")
        {
            Name = name;
            Path = path;
            SelfMs = selfMs;
            TotalMs = totalMs;
            Calls = calls;
            GcBytes = gcBytes;
            Callstack = callstack ?? string.Empty;
        }

        public string ParentPath
        {
            get
            {
                int slash = Path.LastIndexOf('/');
                return slash < 0 ? string.Empty : Path.Substring(0, slash);
            }
        }
    }
}
