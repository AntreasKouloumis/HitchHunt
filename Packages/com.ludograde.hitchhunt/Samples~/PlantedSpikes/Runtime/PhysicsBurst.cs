using System.Diagnostics;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>
    /// Keeps a pile of rigidbodies and runs physics steps in one frame until it has cost at least the target time.
    /// Physics runs only when this script calls it, so normal frames stay quiet.
    /// </summary>
    public sealed class PhysicsBurst : PlantedSpike
    {
        [SerializeField] private int _bodies = 400;
        [SerializeField] private float _targetMs = 30f;
        [SerializeField] private int _maxSteps = 2000;

        private Rigidbody[] _rigidbodies;
        private Vector3[] _startPositions;

        public override string CauseId => "physics";

        protected override void Awake()
        {
            base.Awake();
            Physics.simulationMode = SimulationMode.Script;

            _rigidbodies = new Rigidbody[_bodies];
            _startPositions = new Vector3[_bodies];

            for (int i = 0; i < _bodies; i++)
            {
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.transform.SetParent(transform, false);
                body.transform.localPosition = new Vector3(i % 10, 1f + i / 100, (i / 10) % 10) * 0.6f;
                _startPositions[i] = body.transform.position;
                _rigidbodies[i] = body.AddComponent<Rigidbody>();
            }
        }

        /// <summary>Resets the pile first, so every round simulates the same falling bodies instead of a pile at rest.</summary>
        protected override void Plant()
        {
            for (int i = 0; i < _rigidbodies.Length; i++)
            {
                _rigidbodies[i].position = _startPositions[i];
                _rigidbodies[i].linearVelocity = Vector3.zero;
                _rigidbodies[i].WakeUp();
            }

            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int step = 0; step < _maxSteps && stopwatch.Elapsed.TotalMilliseconds < _targetMs; step++)
                Physics.Simulate(Time.fixedDeltaTime);
        }
    }
}
