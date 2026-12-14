using NUnit.Framework;

namespace LudoGrade.HitchHunt.Editor.Tests
{
    public sealed class CauseCatalogTests
    {
        [TestCase("GC.Collect", CauseCatalog.GcCollect)]
        [TestCase("Shader.CreateGPUProgram", CauseCatalog.ShaderCompile)]
        [TestCase("Shader.Parse", CauseCatalog.ShaderCompile)]
        [TestCase("Canvas.SendWillRenderCanvases", CauseCatalog.UiRebuild)]
        [TestCase("Canvas.BuildBatch", CauseCatalog.UiRebuild)]
        [TestCase("Physics.Processing", CauseCatalog.Physics)]
        [TestCase("Physics.TriggerStays", CauseCatalog.Physics)]
        [TestCase("Loading.ReadObject", CauseCatalog.SyncLoad)]
        [TestCase("AssetBundle.allAssets", CauseCatalog.SyncLoad)]
        [TestCase("AsyncUploadManager.AsyncBufferResized", CauseCatalog.UploadBufferResize)]
        [TestCase("Mono.JIT", CauseCatalog.Jit)]
        [TestCase("Rigidbody.SetKinematic", CauseCatalog.ExpensiveApi)]
        [TestCase("Gfx.WaitForPresentOnGfxThread", CauseCatalog.GpuWait)]
        [TestCase("GfxDeviceD3D12.WaitForLastPresent", CauseCatalog.GpuWait)]
        [TestCase("Instantiate", CauseCatalog.InstantiateBurst)]
        [TestCase("Destroy", CauseCatalog.DestroyBurst)]
        [TestCase("CanvasUpdate.Layout", CauseCatalog.UiRebuild)]
        [TestCase("CanvasUpdate.PreRender", CauseCatalog.UiRebuild)]
        [TestCase("File.Read", CauseCatalog.SyncLoad)]
        [TestCase("Semaphore.WaitForSignal", CauseCatalog.JobWait)]
        public void KnownMarkers_MapToTheirCause(string marker, string expected)
        {
            Assert.AreEqual(expected, CauseCatalog.Classify(marker));
        }

        [TestCase("EnemySpawner.Update")]
        [TestCase("PlayerLoop")]
        [TestCase("GC.Alloc")]
        [TestCase("")]
        public void OtherMarkers_HaveNoCause(string marker)
        {
            Assert.AreEqual(string.Empty, CauseCatalog.Classify(marker));
        }

        [TestCase("Profiler.FlushMemoryCounters", true)]
        [TestCase("Profiler.CollectUIStats", true)]
        [TestCase("PlayerLoop", false)]
        public void ProfilerOverhead_IsRecognised(string marker, bool expected)
        {
            Assert.AreEqual(expected, CauseCatalog.IsProfilerOverhead(marker));
        }

        [Test]
        public void UnknownMarkers_CountAsScript()
        {
            Assert.AreEqual(CauseCatalog.Script, CauseCatalog.ClassifyOrScript("EnemySpawner.Update"));
        }
    }
}
