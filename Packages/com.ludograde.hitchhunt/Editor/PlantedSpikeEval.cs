using System;
using System.Collections.Generic;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>A spike planted on purpose, found from its flag marker in the capture.</summary>
    [Serializable]
    public sealed class PlantedFlag
    {
        public int frameIndex;
        public string cause = string.Empty;
    }

    [Serializable]
    public sealed class CauseScore
    {
        public string cause = string.Empty;
        public int planted;
        public int detected;
        public float detectionRate;
        public List<int> missedFrames = new();
    }

    [Serializable]
    public sealed class EvalResult
    {
        public string capture = string.Empty;
        public float budgetMs;
        public int planted;
        public int detected;
        public float detectionRate;
        public int spikeFrames;
        public int unplantedSpikes;
        public List<CauseScore> byCause = new();
    }

    /// <summary>
    /// Scores a report against the spikes the Planted Spikes sample put in the capture. Each planted spike emits an empty
    /// marker named HitchHuntLab.Planted.&lt;cause id&gt; in the frame it plants, which is the ground truth.
    /// </summary>
    public static class PlantedSpikeEval
    {
        public const string FlagPrefix = "HitchHuntLab.Planted.";

        /// <summary>The planted cost can land a frame or two after its flag, for example physics that runs in the next fixed step.</summary>
        public const int DefaultFrameWindow = 2;

        public static List<PlantedFlag> FindFlags(IFrameSource source)
        {
            List<PlantedFlag> flags = new();

            for (int frameIndex = source.FirstFrame; frameIndex >= 0 && frameIndex <= source.LastFrame; frameIndex++)
            {
                FrameSample frame = source.ReadFrame(frameIndex);
                foreach (SampleNode node in frame.Nodes)
                    if (node.Name.StartsWith(FlagPrefix, StringComparison.Ordinal))
                        flags.Add(new PlantedFlag { frameIndex = frameIndex, cause = node.Name.Substring(FlagPrefix.Length) });
            }

            return flags;
        }

        public static EvalResult Score(List<PlantedFlag> flags, SpikeReport report, int frameWindow = DefaultFrameWindow)
        {
            EvalResult result = new()
            {
                capture = report.capture,
                budgetMs = report.budgetMs,
                planted = flags.Count,
                spikeFrames = report.spikes.Count,
            };

            Dictionary<string, CauseScore> byCause = new();
            HashSet<int> explainedSpikes = new();

            foreach (PlantedFlag flag in flags)
            {
                if (!byCause.TryGetValue(flag.cause, out CauseScore score))
                {
                    score = new CauseScore { cause = flag.cause };
                    byCause.Add(flag.cause, score);
                }

                score.planted++;

                SpikeFrame match = FindMatch(report.spikes, flag, frameWindow);
                if (match == null)
                {
                    score.missedFrames.Add(flag.frameIndex);
                    continue;
                }

                score.detected++;
                result.detected++;
                explainedSpikes.Add(match.frameIndex);
            }

            foreach (SpikeFrame spike in report.spikes)
                if (!explainedSpikes.Contains(spike.frameIndex) && !IsNearAnyFlag(spike.frameIndex, flags, frameWindow))
                    result.unplantedSpikes++;

            foreach (CauseScore score in byCause.Values)
            {
                score.detectionRate = Rate(score.detected, score.planted);
                result.byCause.Add(score);
            }

            result.byCause.Sort((a, b) => string.CompareOrdinal(a.cause, b.cause));
            result.detectionRate = Rate(result.detected, result.planted);
            return result;
        }

        /// <summary>A spike in the window that names the planted cause, either as a cause hit or as one of its top 3 markers.</summary>
        public static SpikeFrame FindMatch(List<SpikeFrame> spikes, PlantedFlag flag, int frameWindow)
        {
            foreach (SpikeFrame spike in spikes)
            {
                if (spike.frameIndex < flag.frameIndex || spike.frameIndex > flag.frameIndex + frameWindow)
                    continue;

                foreach (CauseHit hit in spike.causes)
                    if (hit.id == flag.cause)
                        return spike;

                int limit = Math.Min(3, spike.topMarkers.Count);
                for (int i = 0; i < limit; i++)
                    if (spike.topMarkers[i].cause == flag.cause)
                        return spike;
            }

            return null;
        }

        private static bool IsNearAnyFlag(int frameIndex, List<PlantedFlag> flags, int frameWindow)
        {
            foreach (PlantedFlag flag in flags)
                if (frameIndex >= flag.frameIndex && frameIndex <= flag.frameIndex + frameWindow)
                    return true;

            return false;
        }

        private static float Rate(int detected, int planted) => planted == 0 ? 0f : (float)Math.Round((double)detected / planted, 3);
    }
}
