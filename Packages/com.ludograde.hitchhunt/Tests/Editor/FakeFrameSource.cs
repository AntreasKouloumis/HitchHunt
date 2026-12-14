using System.Collections.Generic;

namespace LudoGrade.HitchHunt.Editor.Tests
{
    /// <summary>A capture built by hand: one entry per frame, with its frame time and samples.</summary>
    public sealed class FakeFrameSource : IFrameSource
    {
        private readonly List<FrameSample> _frames = new();

        public int FirstFrame => _frames.Count > 0 ? 0 : -1;
        public int LastFrame => _frames.Count - 1;

        public void AddFrame(float frameTimeMs, params SampleNode[] nodes) =>
            _frames.Add(new FrameSample(_frames.Count, frameTimeMs, new List<SampleNode>(nodes)));

        public float GetFrameTimeMs(int frameIndex) => _frames[frameIndex].FrameTimeMs;

        public FrameSample ReadFrame(int frameIndex) => _frames[frameIndex];
    }
}
