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
        [TestCase("PxScene.simulate", CauseCatalog.Physics)]
        [TestCase("PhysX.PxsDynamics.solverStart", CauseCatalog.Physics)]
        [TestCase("GameObject.ActivateAwakeRecursively", CauseCatalog.InstantiateBurst)]
        [TestCase("GameObject.Deactivate", CauseCatalog.DestroyBurst)]
        [TestCase("CanvasRenderer.SyncTransform", CauseCatalog.UiRebuild)]
        [TestCase("ReadObjectFromSerializedFile", CauseCatalog.SyncLoad)]
        [TestCase("File.Open", CauseCatalog.SyncLoad)]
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

        [TestCase("Game.dll!Game.Enemies::EnemySpawner.Update() [Invoke]", CauseCatalog.Script)]
        [TestCase("EnemySpawner.Update()", CauseCatalog.Script)]
        [TestCase("EnemySpawner.Update", CauseCatalog.Unknown)]
        [TestCase("Inl_On Record Render Graph", CauseCatalog.Unknown)]
        [TestCase("Unaccounted time between: Profiler.SessionMetadata and PlayerLoop", CauseCatalog.Unknown)]
        [TestCase("PxScene.simulate", CauseCatalog.Physics)]
        public void TopMarkers_AreScriptOnlyWhenTheyNameAMethod(string marker, string expected)
        {
            Assert.AreEqual(expected, CauseCatalog.ClassifyMarker(marker));
        }

        [Test]
        public void EveryIdIsUnique()
        {
            Assert.AreEqual(CauseCatalog.AllIds.Count, new System.Collections.Generic.HashSet<string>(CauseCatalog.AllIds).Count);
        }
    }
}
