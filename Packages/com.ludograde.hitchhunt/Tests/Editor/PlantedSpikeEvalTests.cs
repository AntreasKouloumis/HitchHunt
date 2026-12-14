using System.Collections.Generic;
using NUnit.Framework;

namespace LudoGrade.HitchHunt.Editor.Tests
{
    public sealed class PlantedSpikeEvalTests
    {
        [Test]
        public void FindFlags_ReadsCauseFromMarkerName()
        {
            FakeFrameSource source = new();
            source.AddFrame(10f, new SampleNode("PlayerLoop", "PlayerLoop", 1f, 10f, 1));
            source.AddFrame(40f, new SampleNode("HitchHuntLab.Planted.physics", "PlayerLoop/PhysicsBurst.Update/HitchHuntLab.Planted.physics", 0f, 0f, 1));

            List<PlantedFlag> flags = PlantedSpikeEval.FindFlags(source);

            Assert.AreEqual(1, flags.Count);
            Assert.AreEqual(1, flags[0].frameIndex);
            Assert.AreEqual("physics", flags[0].cause);
        }

        [Test]
        public void Score_CountsMatchesInsideTheWindow()
        {
            List<PlantedFlag> flags = new()
            {
                new PlantedFlag { frameIndex = 100, cause = CauseCatalog.Physics },
                new PlantedFlag { frameIndex = 200, cause = CauseCatalog.GcCollect },
                new PlantedFlag { frameIndex = 300, cause = CauseCatalog.Script },
            };

            SpikeReport report = new();
            report.spikes.Add(SpikeWithCause(101, CauseCatalog.Physics));
            report.spikes.Add(SpikeWithCause(205, CauseCatalog.GcCollect));
            report.spikes.Add(SpikeWithTopMarker(300, CauseCatalog.Script));
            report.spikes.Add(SpikeWithCause(500, CauseCatalog.UiRebuild));

            EvalResult result = PlantedSpikeEval.Score(flags, report, 2);

            Assert.AreEqual(3, result.planted);
            Assert.AreEqual(2, result.detected);
            Assert.AreEqual(0.667f, result.detectionRate, 0.001f);
            Assert.AreEqual(2, result.unplantedSpikes);

            CauseScore gc = result.byCause.Find(s => s.cause == CauseCatalog.GcCollect);
            Assert.AreEqual(0, gc.detected);
            Assert.AreEqual(200, gc.missedFrames[0]);
        }

        [Test]
        public void Score_WrongCauseInWindow_IsAMiss()
        {
            List<PlantedFlag> flags = new() { new PlantedFlag { frameIndex = 10, cause = CauseCatalog.SyncLoad } };
            SpikeReport report = new();
            report.spikes.Add(SpikeWithCause(10, CauseCatalog.Physics));

            EvalResult result = PlantedSpikeEval.Score(flags, report);

            Assert.AreEqual(0, result.detected);
            Assert.AreEqual(0, result.unplantedSpikes);
        }

        private static SpikeFrame SpikeWithCause(int frameIndex, string cause)
        {
            SpikeFrame spike = new() { frameIndex = frameIndex };
            spike.causes.Add(new CauseHit { id = cause, ms = 5f });
            return spike;
        }

        private static SpikeFrame SpikeWithTopMarker(int frameIndex, string cause)
        {
            SpikeFrame spike = new() { frameIndex = frameIndex };
            spike.topMarkers.Add(new MarkerSample { name = "ScriptHog.Update", cause = cause, selfMs = 20f });
            return spike;
        }
    }
}
