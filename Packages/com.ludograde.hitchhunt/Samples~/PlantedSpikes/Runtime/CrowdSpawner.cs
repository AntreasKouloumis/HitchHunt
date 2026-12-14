using System.Collections.Generic;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>Instantiates a crowd of objects in one frame. CrowdCleaner destroys them later.</summary>
    public sealed class CrowdSpawner : PlantedSpike
    {
        [SerializeField] private int _count = 4000;

        private GameObject _template;

        public List<GameObject> Spawned { get; } = new();

        public override string CauseId => "instantiate-burst";

        protected override void Awake()
        {
            base.Awake();
            _template = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _template.name = "CrowdTemplate";
            _template.SetActive(false);
        }

        protected override void Plant()
        {
            for (int i = 0; i < _count; i++)
            {
                GameObject clone = Instantiate(_template, new Vector3(i % 50, 0f, i / 50) * 1.5f, Quaternion.identity, transform);
                clone.SetActive(true);
                Spawned.Add(clone);
            }
        }
    }
}
