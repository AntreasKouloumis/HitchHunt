using System.Diagnostics;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>Busy work in a script's Update. HitchHunt should name ScriptHog.Update as the cost.</summary>
    public sealed class ScriptHog : PlantedSpike
    {
        [SerializeField] private float _burnMs = 30f;

        public float Result { get; private set; }

        public override string CauseId => "script";

        protected override void Plant()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            float sum = 0f;
            int i = 0;

            while (stopwatch.Elapsed.TotalMilliseconds < _burnMs)
                sum += Mathf.Sqrt(++i);

            Result = sum;
        }
    }
}
