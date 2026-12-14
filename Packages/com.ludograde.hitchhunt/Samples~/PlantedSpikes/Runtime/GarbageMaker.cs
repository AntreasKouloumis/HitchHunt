using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>Allocates small arrays in one frame until it has cost at least the target time, then drops them.</summary>
    public sealed class GarbageMaker : PlantedSpike
    {
        [SerializeField] private int _bytesEach = 256;
        [SerializeField] private float _targetMs = 30f;
        [SerializeField] private int _maxAllocations = 2000000;

        private readonly List<byte[]> _held = new();

        public override string CauseId => "gc-alloc";

        protected override void Plant()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < _maxAllocations && stopwatch.Elapsed.TotalMilliseconds < _targetMs; i++)
                _held.Add(new byte[_bytesEach]);

            _held.Clear();
        }
    }
}
