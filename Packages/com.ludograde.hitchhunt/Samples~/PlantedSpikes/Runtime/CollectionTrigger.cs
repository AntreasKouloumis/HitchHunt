using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>Fills the heap with garbage, then forces a full collection.</summary>
    public sealed class CollectionTrigger : PlantedSpike
    {
        [SerializeField] private int _garbageArrays = 20000;

        public override string CauseId => "gc-collect";

        protected override void Plant()
        {
            object[] garbage = new object[_garbageArrays];
            for (int i = 0; i < garbage.Length; i++)
                garbage[i] = new int[64];

            System.GC.Collect();
        }
    }
}
