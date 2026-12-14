using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>Destroys everything CrowdSpawner made, in one frame.</summary>
    public sealed class CrowdCleaner : PlantedSpike
    {
        [SerializeField] private CrowdSpawner _spawner;

        public override string CauseId => "destroy-burst";

        protected override void Awake()
        {
            base.Awake();
            if (_spawner == null)
                _spawner = FindAnyObjectByType<CrowdSpawner>();
        }

        protected override void Plant()
        {
            foreach (GameObject clone in _spawner.Spawned)
                Destroy(clone);

            _spawner.Spawned.Clear();
        }
    }
}
