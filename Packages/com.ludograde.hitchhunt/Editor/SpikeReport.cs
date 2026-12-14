using System;
using System.Collections.Generic;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>The result of one analysis: frame-time stats, recurring offenders and every spike frame, worst first.</summary>
    [Serializable]
    public sealed class SpikeReport
    {
        public string tool = HitchHuntInfo.ToolName;
        public string version = HitchHuntInfo.Version;
        public string capture = string.Empty;
        public string unityVersion = string.Empty;
        public string thread = "Main Thread";
        public bool editorLoopExcluded;
        public int targetHz;
        public float budgetMs;
        public int firstFrame;
        public int lastFrame;
        public int frameCount;
        public int framesOverBudget;
        public FrameStats stats = new();
        public List<Offender> offenders = new();
        public List<SpikeFrame> spikes = new();
    }

    [Serializable]
    public sealed class FrameStats
    {
        public float medianMs;
        public float p95Ms;
        public float p99Ms;
        public float worstMs;
        public int worstFrame;
    }

    /// <summary>A marker that sits among the top markers of many spike frames. Fixing it can clear several hitches at once.</summary>
    [Serializable]
    public sealed class Offender
    {
        public string name = string.Empty;
        public string cause = string.Empty;
        public int spikeFrames;
        public float totalSelfMs;
        public float maxSelfMs;
    }

    [Serializable]
    public sealed class SpikeFrame
    {
        public int frameIndex;
        public float frameTimeMs;
        public float overBudgetMs;
        public long gcTotalBytes;
        public List<CauseHit> causes = new();
        public List<MarkerSample> topMarkers = new();
        public List<GcAllocation> gcAllocations = new();
    }

    /// <summary>A known cause from the catalog that showed up in a spike frame, with the time spent in its markers.</summary>
    [Serializable]
    public sealed class CauseHit
    {
        public string id = string.Empty;
        public float ms;
        public float share;
        public long bytes;
        public List<string> markers = new();
    }

    [Serializable]
    public sealed class MarkerSample
    {
        public string name = string.Empty;
        public string path = string.Empty;
        public string cause = string.Empty;
        public float selfMs;
        public float totalMs;
        public int calls;
    }

    [Serializable]
    public sealed class GcAllocation
    {
        public string parentPath = string.Empty;
        public long bytes;
        public int calls;
        public string callstack = string.Empty;
    }

    public static class HitchHuntInfo
    {
        public const string ToolName = "HitchHunt";
        public const string Version = "0.1.0";
    }
}
