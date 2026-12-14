using Unity.Profiling;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>
    /// One kind of spike, planted on purpose. The director arms it, and on its next Update it does the expensive work and
    /// emits an empty marker named HitchHuntLab.Planted.&lt;cause id&gt;. The evaluator reads that marker as ground truth.
    /// </summary>
    public abstract class PlantedSpike : MonoBehaviour
    {
        private ProfilerMarker _flag;
        private bool _armed;

        /// <summary>The cause id from HitchHunt's catalog that this spike should be detected as.</summary>
        public abstract string CauseId { get; }

        public void Arm() => _armed = true;

        protected virtual void Awake() => _flag = new ProfilerMarker("HitchHuntLab.Planted." + CauseId);

        private void Update()
        {
            if (!_armed)
                return;

            _armed = false;
            using (_flag.Auto()) { }
            Plant();
        }

        protected abstract void Plant();
    }
}
