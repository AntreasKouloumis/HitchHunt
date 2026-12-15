using System;
using System.Collections.Generic;

namespace LudoGrade.HitchHunt.Editor
{
    [Serializable]
    public sealed class AnalyzerSettings
    {
        /// <summary>Display refresh rate the game targets. Sets the budget when BudgetMs is 0.</summary>
        public int TargetHz = 60;

        /// <summary>Frame budget in ms. 0 means 1000 / TargetHz.</summary>
        public float BudgetMs;

        /// <summary>How many markers to keep per spike frame, by self time.</summary>
        public int TopMarkers = 8;

        /// <summary>The worst spike frames to analyze in detail. The rest still count toward the stats.</summary>
        public int MaxSpikes = 50;

        /// <summary>A marker counts as an offender of a spike when it is among this many top markers of that frame.</summary>
        public int OffenderRank = 3;

        /// <summary>Cause hits below this time are left out of a spike, unless they allocate.</summary>
        public float MinCauseMs = 0.5f;

        /// <summary>A spike frame allocating at least this much gets a gc-alloc cause.</summary>
        public long GcAllocBytesThreshold = 16 * 1024;

        /// <summary>Leave the Editor's own work (EditorLoop) out of frame times. Only matters for captures made in Play mode.</summary>
        public bool ExcludeEditorLoop = true;

        public float ResolveBudgetMs() => BudgetMs > 0f ? BudgetMs : 1000f / Math.Max(1, TargetHz);
    }

    /// <summary>Finds frames over budget and explains each one from its samples. Pure logic: reads only an IFrameSource.</summary>
    public static class SpikeAnalyzer
    {
        public static SpikeReport Analyze(IFrameSource source, AnalyzerSettings settings)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            float budgetMs = settings.ResolveBudgetMs();
            SpikeReport report = new()
            {
                targetHz = settings.TargetHz,
                budgetMs = Round(budgetMs),
                firstFrame = source.FirstFrame,
                lastFrame = source.LastFrame,
            };

            List<float> frameTimes = new();
            List<(int frameIndex, float frameTimeMs)> overBudget = new();
            int worstFrame = -1;
            float worstMs = float.MinValue;

            for (int frameIndex = source.FirstFrame; frameIndex >= 0 && frameIndex <= source.LastFrame; frameIndex++)
            {
                float frameTimeMs = source.GetFrameTimeMs(frameIndex);
                if (float.IsNaN(frameTimeMs))
                    continue;

                frameTimes.Add(frameTimeMs);
                if (frameTimeMs > worstMs)
                {
                    worstMs = frameTimeMs;
                    worstFrame = frameIndex;
                }

                if (frameTimeMs > budgetMs)
                    overBudget.Add((frameIndex, frameTimeMs));
            }

            report.frameCount = frameTimes.Count;
            report.framesOverBudget = overBudget.Count;
            report.stats = BuildStats(frameTimes);
            report.stats.worstFrame = worstFrame;

            overBudget.Sort((a, b) => b.frameTimeMs.CompareTo(a.frameTimeMs));
            int detailed = Math.Min(overBudget.Count, Math.Max(0, settings.MaxSpikes));

            for (int i = 0; i < detailed; i++)
            {
                FrameSample frame = source.ReadFrame(overBudget[i].frameIndex);
                report.spikes.Add(BuildSpike(frame, budgetMs, settings));
            }

            report.offenders = BuildOffenders(report.spikes, settings.OffenderRank, settings.MinCauseMs);
            return report;
        }

        public static SpikeFrame BuildSpike(FrameSample frame, float budgetMs, AnalyzerSettings settings)
        {
            SpikeFrame spike = new()
            {
                frameIndex = frame.FrameIndex,
                frameTimeMs = Round(frame.FrameTimeMs),
                overBudgetMs = Round(frame.FrameTimeMs - budgetMs),
            };

            spike.topMarkers = BuildTopMarkers(frame.Nodes, settings.TopMarkers);
            spike.gcAllocations = BuildGcAllocations(frame.Nodes);

            long gcTotal = 0;
            foreach (GcAllocation allocation in spike.gcAllocations)
                gcTotal += allocation.bytes;
            spike.gcTotalBytes = gcTotal;

            spike.causes = BuildCauses(frame, gcTotal, settings);
            return spike;
        }

        /// <summary>Markers by self time, merged by name across paths. Keeps the path where the marker cost the most.</summary>
        public static List<MarkerSample> BuildTopMarkers(List<SampleNode> nodes, int count)
        {
            Dictionary<string, MarkerSample> byName = new();
            Dictionary<string, float> bestPathSelf = new();

            foreach (SampleNode node in nodes)
            {
                if (node.Name == CauseCatalog.GcAllocMarker || CauseCatalog.IsProfilerOverhead(node.Name))
                    continue;

                if (!byName.TryGetValue(node.Name, out MarkerSample marker))
                {
                    marker = new MarkerSample { name = node.Name, cause = CauseCatalog.ClassifyMarker(node.Name) };
                    byName.Add(node.Name, marker);
                    bestPathSelf.Add(node.Name, float.MinValue);
                }

                marker.selfMs += node.SelfMs;
                marker.totalMs += node.TotalMs;
                marker.calls += node.Calls;

                if (node.SelfMs > bestPathSelf[node.Name])
                {
                    bestPathSelf[node.Name] = node.SelfMs;
                    marker.path = node.Path;
                }
            }

            List<MarkerSample> markers = new(byName.Values);
            markers.Sort((a, b) => b.selfMs.CompareTo(a.selfMs));
            if (markers.Count > count)
                markers.RemoveRange(count, markers.Count - count);

            foreach (MarkerSample marker in markers)
            {
                marker.selfMs = Round(marker.selfMs);
                marker.totalMs = Round(marker.totalMs);
            }

            return markers;
        }

        /// <summary>GC.Alloc samples grouped by the sample that allocated, largest first.</summary>
        public static List<GcAllocation> BuildGcAllocations(List<SampleNode> nodes)
        {
            Dictionary<string, GcAllocation> byParent = new();

            foreach (SampleNode node in nodes)
            {
                if (node.Name != CauseCatalog.GcAllocMarker || node.GcBytes <= 0)
                    continue;

                string parentPath = node.ParentPath;
                if (!byParent.TryGetValue(parentPath, out GcAllocation allocation))
                {
                    allocation = new GcAllocation { parentPath = parentPath };
                    byParent.Add(parentPath, allocation);
                }

                allocation.bytes += node.GcBytes;
                allocation.calls += node.Calls;
                if (allocation.callstack.Length == 0)
                    allocation.callstack = node.Callstack;
            }

            List<GcAllocation> allocations = new(byParent.Values);
            allocations.Sort((a, b) => b.bytes.CompareTo(a.bytes));
            return allocations;
        }

        /// <summary>
        /// Time per known cause. A matched sample counts with its total time, and samples nested under it for the same cause
        /// are skipped, so nothing is counted twice.
        /// </summary>
        public static List<CauseHit> BuildCauses(FrameSample frame, long gcTotalBytes, AnalyzerSettings settings)
        {
            Dictionary<string, CauseHit> byCause = new();
            Dictionary<string, List<string>> matchedPaths = new();

            foreach (SampleNode node in frame.Nodes)
            {
                string cause = CauseCatalog.Classify(node.Name);
                if (cause.Length == 0)
                    continue;

                if (!matchedPaths.TryGetValue(cause, out List<string> paths))
                {
                    paths = new List<string>();
                    matchedPaths.Add(cause, paths);
                }

                if (IsUnderAny(node.Path, paths))
                    continue;

                paths.Add(node.Path);

                if (!byCause.TryGetValue(cause, out CauseHit hit))
                {
                    hit = new CauseHit { id = cause };
                    byCause.Add(cause, hit);
                }

                hit.ms += node.TotalMs;
                if (!hit.markers.Contains(node.Name))
                    hit.markers.Add(node.Name);
            }

            if (gcTotalBytes >= settings.GcAllocBytesThreshold)
            {
                CauseHit gcHit = new() { id = CauseCatalog.GcAlloc, bytes = gcTotalBytes };
                gcHit.markers.Add(CauseCatalog.GcAllocMarker);
                byCause[CauseCatalog.GcAlloc] = gcHit;
            }

            List<CauseHit> causes = new();
            foreach (CauseHit hit in byCause.Values)
            {
                if (hit.ms < settings.MinCauseMs && hit.bytes == 0)
                    continue;

                hit.share = frame.FrameTimeMs > 0f ? Round(hit.ms / frame.FrameTimeMs) : 0f;
                hit.ms = Round(hit.ms);
                causes.Add(hit);
            }

            causes.Sort((a, b) => b.ms.CompareTo(a.ms));
            return causes;
        }

        /// <summary>
        /// Markers that rank among the top markers of more than one spike frame, most frequent first. A marker only counts in a
        /// frame where its self time reaches minSelfMs, so trivial markers that top a quiet frame are not offenders.
        /// </summary>
        public static List<Offender> BuildOffenders(List<SpikeFrame> spikes, int rank, float minSelfMs = 0f)
        {
            Dictionary<string, Offender> byName = new();

            foreach (SpikeFrame spike in spikes)
            {
                int limit = Math.Min(rank, spike.topMarkers.Count);
                for (int i = 0; i < limit; i++)
                {
                    MarkerSample marker = spike.topMarkers[i];
                    if (marker.selfMs < minSelfMs)
                        continue;

                    if (!byName.TryGetValue(marker.name, out Offender offender))
                    {
                        offender = new Offender { name = marker.name, cause = marker.cause };
                        byName.Add(marker.name, offender);
                    }

                    offender.spikeFrames++;
                    offender.totalSelfMs += marker.selfMs;
                    offender.maxSelfMs = Math.Max(offender.maxSelfMs, marker.selfMs);
                }
            }

            List<Offender> offenders = new();
            foreach (Offender offender in byName.Values)
            {
                if (offender.spikeFrames < 2)
                    continue;

                offender.totalSelfMs = Round(offender.totalSelfMs);
                offenders.Add(offender);
            }

            offenders.Sort((a, b) => a.spikeFrames != b.spikeFrames
                ? b.spikeFrames.CompareTo(a.spikeFrames)
                : b.totalSelfMs.CompareTo(a.totalSelfMs));
            return offenders;
        }

        public static FrameStats BuildStats(List<float> frameTimes)
        {
            FrameStats stats = new();
            if (frameTimes.Count == 0)
                return stats;

            List<float> sorted = new(frameTimes);
            sorted.Sort();

            stats.medianMs = Round(Percentile(sorted, 0.5f));
            stats.p95Ms = Round(Percentile(sorted, 0.95f));
            stats.p99Ms = Round(Percentile(sorted, 0.99f));
            stats.worstMs = Round(sorted[sorted.Count - 1]);
            return stats;
        }

        /// <summary>Nearest-rank percentile on an ascending list.</summary>
        public static float Percentile(List<float> sortedAscending, float fraction)
        {
            if (sortedAscending.Count == 0)
                return 0f;

            int rank = (int)Math.Ceiling(fraction * sortedAscending.Count);
            int index = Math.Clamp(rank - 1, 0, sortedAscending.Count - 1);
            return sortedAscending[index];
        }

        private static bool IsUnderAny(string path, List<string> ancestorPaths)
        {
            foreach (string ancestor in ancestorPaths)
                if (path.Length > ancestor.Length && path[ancestor.Length] == '/' && path.StartsWith(ancestor, StringComparison.Ordinal))
                    return true;

            return false;
        }

        private static float Round(float value) => (float)Math.Round(value, 2);
    }
}
