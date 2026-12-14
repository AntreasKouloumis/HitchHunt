using System.Collections;
using UnityEngine;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>Plants each spike in turn, with quiet frames in between, for a set number of rounds.</summary>
    public sealed class SpikeDirector : MonoBehaviour
    {
        [SerializeField] private float _warmupSeconds = 3f;
        [SerializeField] private float _secondsBetweenSpikes = 1f;
        [SerializeField] private int _rounds = 3;

        [Tooltip("Caps the frame rate so the whole run fits in the Profiler's frame history (Preferences > Analysis > Profiler > Frame count).")]
        [SerializeField] private int _targetFrameRate = 60;

        [Tooltip("In the Editor, stop Profiler recording and leave Play mode when the run is done.")]
        [SerializeField] private bool _exitPlayModeWhenDone = true;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;
        }

        private IEnumerator Start()
        {
            PlantedSpike[] spikes = GetComponentsInChildren<PlantedSpike>();
            yield return new WaitForSeconds(_warmupSeconds);

            for (int round = 0; round < _rounds; round++)
            {
                foreach (PlantedSpike spike in spikes)
                {
                    spike.Arm();
                    yield return new WaitForSeconds(_secondsBetweenSpikes);
                }
            }

            yield return new WaitForSeconds(_secondsBetweenSpikes);
            Debug.Log($"[HitchHunt Lab] Planted {spikes.Length * _rounds} spikes. Save the capture now.");

            if (_exitPlayModeWhenDone)
                StopRecordingAndExitPlayMode();
        }

        /// <summary>Stops the Profiler first, so frames after the run do not push the planted spikes out of its history.</summary>
        private static void StopRecordingAndExitPlayMode()
        {
#if UNITY_EDITOR
            UnityEditorInternal.ProfilerDriver.enabled = false;
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
