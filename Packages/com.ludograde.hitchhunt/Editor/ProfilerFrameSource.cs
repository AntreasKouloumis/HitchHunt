using System.Collections.Generic;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace LudoGrade.HitchHunt.Editor
{
    /// <summary>Reads the frames of the capture that is loaded in the Profiler, main thread only.</summary>
    public sealed class ProfilerFrameSource : IFrameSource
    {
        private const int MainThreadIndex = 0;

        private const HierarchyFrameDataView.ViewModes ViewMode =
            HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName |
            HierarchyFrameDataView.ViewModes.HideEditorOnlySamples;

        private readonly List<int> _children = new();
        private readonly Stack<int> _pending = new();
        private readonly bool _excludeEditorLoop;

        /// <param name="excludeEditorLoop">
        /// Leave out the EditorLoop sample, the Editor's own work, which only exists when a player is profiled in the Editor.
        /// Frame times then cover the game alone.
        /// </param>
        public ProfilerFrameSource(bool excludeEditorLoop = true) => _excludeEditorLoop = excludeEditorLoop;

        public int FirstFrame => ProfilerDriver.firstFrameIndex;
        public int LastFrame => ProfilerDriver.lastFrameIndex;

        public float GetFrameTimeMs(int frameIndex)
        {
            using HierarchyFrameDataView view = OpenView(frameIndex);
            if (view == null || !view.valid)
                return float.NaN;

            return view.frameTimeMs - EditorLoopMs(view);
        }

        public FrameSample ReadFrame(int frameIndex)
        {
            List<SampleNode> nodes = new();

            using HierarchyFrameDataView view = OpenView(frameIndex);
            if (view == null || !view.valid)
                return new FrameSample(frameIndex, float.NaN, nodes);

            int editorLoopId = FindEditorLoop(view);

            _pending.Clear();
            PushChildren(view, view.GetRootItemID());

            while (_pending.Count > 0)
            {
                int id = _pending.Pop();
                if (id == editorLoopId)
                    continue;

                nodes.Add(ReadNode(view, id));
                PushChildren(view, id);
            }

            float editorLoopMs = editorLoopId == HierarchyFrameDataView.invalidSampleId
                ? 0f
                : view.GetItemColumnDataAsFloat(editorLoopId, HierarchyFrameDataView.columnTotalTime);

            return new FrameSample(frameIndex, view.frameTimeMs - editorLoopMs, nodes);
        }

        /// <summary>Total time of the top-level EditorLoop sample, or 0 when it is kept or absent.</summary>
        private float EditorLoopMs(HierarchyFrameDataView view)
        {
            int id = FindEditorLoop(view);
            return id == HierarchyFrameDataView.invalidSampleId
                ? 0f
                : view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
        }

        /// <summary>The id of the top-level EditorLoop sample, or invalidSampleId when it is kept or absent.</summary>
        private int FindEditorLoop(HierarchyFrameDataView view)
        {
            if (!_excludeEditorLoop)
                return HierarchyFrameDataView.invalidSampleId;

            view.GetItemChildren(view.GetRootItemID(), _children);
            foreach (int id in _children)
                if (view.GetItemName(id) == CauseCatalog.EditorLoopMarker)
                    return id;

            return HierarchyFrameDataView.invalidSampleId;
        }

        private static HierarchyFrameDataView OpenView(int frameIndex) =>
            ProfilerDriver.GetHierarchyFrameDataView(frameIndex, MainThreadIndex, ViewMode, HierarchyFrameDataView.columnSelfTime, false);

        /// <summary>Pushes in reverse, so children pop in hierarchy order and parents always come before their children.</summary>
        private void PushChildren(HierarchyFrameDataView view, int id)
        {
            view.GetItemChildren(id, _children);
            for (int i = _children.Count - 1; i >= 0; i--)
                _pending.Push(_children[i]);
        }

        private static SampleNode ReadNode(HierarchyFrameDataView view, int id)
        {
            string name = view.GetItemName(id);
            long gcBytes = (long)view.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnGcMemory);

            return new SampleNode(
                name,
                view.GetItemPath(id),
                view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime),
                view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime),
                (int)view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnCalls),
                gcBytes,
                name == CauseCatalog.GcAllocMarker ? ResolveCallstack(view, id) : string.Empty);
        }

        /// <summary>Only filled when the capture recorded allocation call stacks and is read in the Editor that made it.</summary>
        private static string ResolveCallstack(HierarchyFrameDataView view, int id)
        {
            string callstack = view.ResolveItemCallstack(id);
            if (string.IsNullOrEmpty(callstack) && view.GetItemMergedSamplesCount(id) > 1)
                callstack = view.ResolveItemMergedSampleCallstack(id, 0);

            return callstack ?? string.Empty;
        }
    }
}
