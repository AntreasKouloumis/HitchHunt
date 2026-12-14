using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LudoGrade.HitchHunt.Lab.Editor
{
    /// <summary>Builds the Planted Spikes scene and the large asset SyncLoader reads.</summary>
    public static class PlantedSpikesSetup
    {
        private const string SceneFolder = "Assets/HitchHuntLab";
        private const string ScenePath = SceneFolder + "/PlantedSpikes.unity";
        private const string BlobFolder = "Assets/HitchHuntLab/Resources/HitchHuntLab";
        private const string BlobPath = BlobFolder + "/Blob.bytes";
        private const int BlobMegabytes = 32;

        [MenuItem("Tools/HitchHunt Lab/Build Planted Spikes Scene")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            WriteBlob();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject director = new("SpikeDirector", typeof(SpikeDirector));
            AddSpike<ScriptHog>(director);
            AddSpike<GarbageMaker>(director);
            AddSpike<CollectionTrigger>(director);
            AddSpike<CrowdSpawner>(director);
            AddSpike<CrowdCleaner>(director);
            AddSpike<PhysicsBurst>(director);
            AddSpike<CanvasChurn>(director);
            AddSpike<SyncLoader>(director);

            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[HitchHunt Lab] Scene saved to {ScenePath}. Open the Profiler, start recording, then enter Play mode.");
        }

        private static void AddSpike<T>(GameObject director) where T : PlantedSpike
        {
            GameObject child = new(typeof(T).Name, typeof(T));
            child.transform.SetParent(director.transform, false);
        }

        /// <summary>Random bytes, so the asset cannot be compressed away. It is generated, so keep it out of version control.</summary>
        private static void WriteBlob()
        {
            if (File.Exists(BlobPath))
                return;

            Directory.CreateDirectory(BlobFolder);
            byte[] bytes = new byte[BlobMegabytes * 1024 * 1024];
            new System.Random(7).NextBytes(bytes);
            File.WriteAllBytes(BlobPath, bytes);
            AssetDatabase.ImportAsset(BlobPath);
        }
    }
}
