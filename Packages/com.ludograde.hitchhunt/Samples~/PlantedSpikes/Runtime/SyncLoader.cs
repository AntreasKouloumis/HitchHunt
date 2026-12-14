using System.Diagnostics;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>
    /// Loads a large asset synchronously from Resources and unloads it, again and again in one frame, until it has cost at
    /// least the target time. Repeating keeps the spike over budget once the operating system has the file cached.
    /// </summary>
    public sealed class SyncLoader : PlantedSpike
    {
        public const string ResourcePath = "HitchHuntLab/Blob";

        [SerializeField] private float _targetMs = 30f;
        [SerializeField] private int _maxLoads = 50;

        public override string CauseId => "sync-load";

        protected override void Plant()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < _maxLoads && stopwatch.Elapsed.TotalMilliseconds < _targetMs; i++)
            {
                TextAsset blob = Resources.Load<TextAsset>(ResourcePath);
                if (blob == null)
                {
                    UnityEngine.Debug.LogWarning("[HitchHunt Lab] No blob asset. Run Tools > HitchHunt Lab > Build Planted Spikes Scene first.");
                    return;
                }

                Resources.UnloadAsset(blob);
            }
        }
    }
}
