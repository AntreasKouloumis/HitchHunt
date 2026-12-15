using System.Collections.Generic;
using NUnit.Framework;

namespace LudoGrade.HitchHunt.Editor.Tests
{
    public sealed class SpikeAnalyzerTests
    {
        private const float Budget72Hz = 1000f / 72f;

        [Test]
        public void NoFramesOverBudget_ReportsNoSpikes()
        {
            FakeFrameSource source = new();
            source.AddFrame(10f, new SampleNode("PlayerLoop", "PlayerLoop", 1f, 10f, 1));
            source.AddFrame(12f, new SampleNode("PlayerLoop", "PlayerLoop", 1f, 12f, 1));

            SpikeReport report = SpikeAnalyzer.Analyze(source, new AnalyzerSettings { TargetHz = 72 });

            Assert.AreEqual(2, report.frameCount);
            Assert.AreEqual(0, report.framesOverBudget);
            Assert.IsEmpty(report.spikes);
            Assert.AreEqual(13.89f, report.budgetMs, 0.001f);
        }

        [Test]
        public void FrameOverBudget_IsReportedWithItsOverrun()
        {
            FakeFrameSource source = new();
            source.AddFrame(10f, new SampleNode("PlayerLoop", "PlayerLoop", 1f, 10f, 1));
            source.AddFrame(30f, new SampleNode("PlayerLoop", "PlayerLoop", 30f, 30f, 1));

            SpikeReport report = SpikeAnalyzer.Analyze(source, new AnalyzerSettings { TargetHz = 72 });

            Assert.AreEqual(1, report.framesOverBudget);
            Assert.AreEqual(1, report.spikes[0].frameIndex);
            Assert.AreEqual(Round(30f - Budget72Hz), report.spikes[0].overBudgetMs, 0.001f);
            Assert.AreEqual(1, report.stats.worstFrame);
            Assert.AreEqual(30f, report.stats.worstMs, 0.001f);
        }

        [Test]
        public void BudgetOverride_TakesPrecedenceOverRefreshRate()
        {
            AnalyzerSettings settings = new() { TargetHz = 60, BudgetMs = 8f };
            Assert.AreEqual(8f, settings.ResolveBudgetMs(), 0.0001f);
        }

        [Test]
        public void Spikes_AreOrderedWorstFirst_AndCappedAtMaxSpikes()
        {
            FakeFrameSource source = new();
            source.AddFrame(20f, new SampleNode("A", "A", 20f, 20f, 1));
            source.AddFrame(40f, new SampleNode("A", "A", 40f, 40f, 1));
            source.AddFrame(30f, new SampleNode("A", "A", 30f, 30f, 1));

            SpikeReport report = SpikeAnalyzer.Analyze(source, new AnalyzerSettings { TargetHz = 60, MaxSpikes = 2 });

            Assert.AreEqual(3, report.framesOverBudget);
            Assert.AreEqual(2, report.spikes.Count);
            Assert.AreEqual(1, report.spikes[0].frameIndex);
            Assert.AreEqual(2, report.spikes[1].frameIndex);
        }

        [Test]
        public void TopMarkers_MergeByNameAndSortBySelfTime()
        {
            List<SampleNode> nodes = new()
            {
                new SampleNode("PlayerLoop", "PlayerLoop", 0.5f, 25f, 1),
                new SampleNode("EnemySpawner.Update()", "PlayerLoop/EnemySpawner.Update()", 2f, 12f, 1),
                new SampleNode("Instantiate", "PlayerLoop/EnemySpawner.Update()/Instantiate", 10f, 10f, 48),
                new SampleNode("Instantiate", "PlayerLoop/WaveDirector.Update/Instantiate", 1f, 1f, 2),
            };

            List<MarkerSample> markers = SpikeAnalyzer.BuildTopMarkers(nodes, 2);

            Assert.AreEqual(2, markers.Count);
            Assert.AreEqual("Instantiate", markers[0].name);
            Assert.AreEqual(11f, markers[0].selfMs, 0.001f);
            Assert.AreEqual(50, markers[0].calls);
            Assert.AreEqual("PlayerLoop/EnemySpawner.Update()/Instantiate", markers[0].path);
            Assert.AreEqual(CauseCatalog.InstantiateBurst, markers[0].cause);
            Assert.AreEqual("EnemySpawner.Update()", markers[1].name);
            Assert.AreEqual(CauseCatalog.Script, markers[1].cause);
        }

        [Test]
        public void TopMarkers_SkipProfilerOverhead()
        {
            List<SampleNode> nodes = new()
            {
                new SampleNode("Profiler.FlushMemoryCounters", "PlayerLoop/Profiler.FlushMemoryCounters", 5f, 5f, 1),
                new SampleNode("EnemySpawner.Update", "PlayerLoop/EnemySpawner.Update", 2f, 2f, 1),
            };

            List<MarkerSample> markers = SpikeAnalyzer.BuildTopMarkers(nodes, 5);

            Assert.AreEqual(1, markers.Count);
            Assert.AreEqual("EnemySpawner.Update", markers[0].name);
        }

        [Test]
        public void GcAllocations_AreGroupedByParentSample()
        {
            List<SampleNode> nodes = new()
            {
                new SampleNode("Inventory.Refresh", "PlayerLoop/Inventory.Refresh", 3f, 4f, 1),
                new SampleNode("GC.Alloc", "PlayerLoop/Inventory.Refresh/GC.Alloc", 0.1f, 0.1f, 30, 24000),
                new SampleNode("Hud.Update", "PlayerLoop/Hud.Update", 1f, 1.2f, 1),
                new SampleNode("GC.Alloc", "PlayerLoop/Hud.Update/GC.Alloc", 0.01f, 0.01f, 2, 512),
            };

            List<GcAllocation> allocations = SpikeAnalyzer.BuildGcAllocations(nodes);

            Assert.AreEqual(2, allocations.Count);
            Assert.AreEqual("PlayerLoop/Inventory.Refresh", allocations[0].parentPath);
            Assert.AreEqual(24000, allocations[0].bytes);
            Assert.AreEqual(30, allocations[0].calls);
        }

        [Test]
        public void Causes_CountNestedSamplesOfTheSameCauseOnce()
        {
            FrameSample frame = new(0, 20f, new List<SampleNode>
            {
                new SampleNode("Physics.Processing", "PlayerLoop/Physics.Processing", 1f, 6f, 1),
                new SampleNode("Physics.Simulate", "PlayerLoop/Physics.Processing/Physics.Simulate", 5f, 5f, 1),
                new SampleNode("Physics.ProcessReports", "PlayerLoop/Physics.ProcessReports", 2f, 2f, 1),
            });

            List<CauseHit> causes = SpikeAnalyzer.BuildCauses(frame, 0, new AnalyzerSettings());

            Assert.AreEqual(1, causes.Count);
            Assert.AreEqual(CauseCatalog.Physics, causes[0].id);
            Assert.AreEqual(8f, causes[0].ms, 0.001f);
            Assert.AreEqual(0.4f, causes[0].share, 0.001f);
            CollectionAssert.AreEquivalent(new[] { "Physics.Processing", "Physics.ProcessReports" }, causes[0].markers);
        }

        [Test]
        public void Causes_IncludeGcAllocOnlyAboveThreshold()
        {
            FrameSample frame = new(0, 20f, new List<SampleNode>());
            AnalyzerSettings settings = new() { GcAllocBytesThreshold = 1000 };

            Assert.IsEmpty(SpikeAnalyzer.BuildCauses(frame, 999, settings));

            List<CauseHit> causes = SpikeAnalyzer.BuildCauses(frame, 1000, settings);
            Assert.AreEqual(CauseCatalog.GcAlloc, causes[0].id);
            Assert.AreEqual(1000, causes[0].bytes);
        }

        [Test]
        public void Causes_BelowMinimumTime_AreDropped()
        {
            FrameSample frame = new(0, 20f, new List<SampleNode>
            {
                new SampleNode("GC.Collect", "PlayerLoop/GC.Collect", 0.2f, 0.2f, 1),
            });

            Assert.IsEmpty(SpikeAnalyzer.BuildCauses(frame, 0, new AnalyzerSettings { MinCauseMs = 0.5f }));
        }

        [Test]
        public void Offenders_NeedAtLeastTwoSpikeFrames()
        {
            List<SpikeFrame> spikes = new()
            {
                Spike("EnemySpawner.Update", 6f, "Hud.Update", 1f),
                Spike("EnemySpawner.Update", 9f, "Physics.Processing", 2f),
            };

            List<Offender> offenders = SpikeAnalyzer.BuildOffenders(spikes, 3);

            Assert.AreEqual(1, offenders.Count);
            Assert.AreEqual("EnemySpawner.Update", offenders[0].name);
            Assert.AreEqual(2, offenders[0].spikeFrames);
            Assert.AreEqual(15f, offenders[0].totalSelfMs, 0.001f);
            Assert.AreEqual(9f, offenders[0].maxSelfMs, 0.001f);
        }

        [Test]
        public void Offenders_IgnoreMarkersUnderTheMinimum()
        {
            List<SpikeFrame> spikes = new()
            {
                Spike("EnemySpawner.Update", 6f, "Inl_On Record Render Graph", 0.18f),
                Spike("EnemySpawner.Update", 9f, "Inl_On Record Render Graph", 0.15f),
            };

            List<Offender> offenders = SpikeAnalyzer.BuildOffenders(spikes, 3, 0.5f);

            Assert.AreEqual(1, offenders.Count);
            Assert.AreEqual("EnemySpawner.Update", offenders[0].name);
        }

        [Test]
        public void Percentile_UsesNearestRank()
        {
            List<float> sorted = new() { 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f };

            Assert.AreEqual(5f, SpikeAnalyzer.Percentile(sorted, 0.5f));
            Assert.AreEqual(10f, SpikeAnalyzer.Percentile(sorted, 0.95f));
            Assert.AreEqual(1f, SpikeAnalyzer.Percentile(sorted, 0f));
        }

        [Test]
        public void FramesWithoutData_AreSkipped()
        {
            FakeFrameSource source = new();
            source.AddFrame(float.NaN);
            source.AddFrame(25f, new SampleNode("A", "A", 25f, 25f, 1));

            SpikeReport report = SpikeAnalyzer.Analyze(source, new AnalyzerSettings());

            Assert.AreEqual(1, report.frameCount);
            Assert.AreEqual(1, report.spikes[0].frameIndex);
        }

        private static SpikeFrame Spike(string first, float firstMs, string second, float secondMs)
        {
            SpikeFrame spike = new();
            spike.topMarkers.Add(new MarkerSample { name = first, selfMs = firstMs, cause = CauseCatalog.ClassifyMarker(first) });
            spike.topMarkers.Add(new MarkerSample { name = second, selfMs = secondMs, cause = CauseCatalog.ClassifyMarker(second) });
            return spike;
        }

        private static float Round(float value) => (float)System.Math.Round(value, 2);
    }
}
