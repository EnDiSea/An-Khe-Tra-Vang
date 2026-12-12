using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnKhe.Editor
{
    public static partial class SetupAnKheGameScene
    {
        public static void InstallAudioInMainScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent(out GameManager game)) continue;
                ConfigureAudio(game);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return;
            }
            throw new InvalidOperationException($"Game manager missing from {ScenePath}.");
        }

        private static void ConfigureAudio(GameManager game)
        {
            if (!game.TryGetComponent(out GameAudio audio))
                audio = game.gameObject.AddComponent<GameAudio>();

            audio.music = AudioSourceOn(game.transform, "Village Music");
            audio.music.clip = LoadClip("village_theme", true);
            audio.music.loop = true;
            audio.music.playOnAwake = true;
            audio.music.volume = 0.40f;
            audio.effects = AudioSourceOn(game.transform, "Sound Effects");
            audio.effects.priority = 96;
            audio.effects.loop = false;
            audio.effects.playOnAwake = false;
            audio.wingFlap = LoadClip("wing_flap", false);
            audio.starfruit = LoadClip("starfruit_pickup", false);
            audio.gold = LoadClip("gold_pickup", false);
            audio.impact = LoadClip("flight_impact", false);
        }

        private static AudioSource AudioSourceOn(Transform parent, string name)
        {
            var node = parent.Find(name);
            if (node == null)
            {
                node = new GameObject(name).transform;
                node.SetParent(parent, false);
            }
            if (!node.TryGetComponent(out AudioSource source))
                source = node.gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            return source;
        }

        private static AudioClip LoadClip(string name, bool music)
        {
            string path = $"Assets/Audio/{name}.wav";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException($"Missing audio asset {path}.");

            var settings = importer.defaultSampleSettings;
            var compression = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            var loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (settings.compressionFormat != compression || settings.loadType != loadType || !settings.preloadAudioData)
            {
                settings.compressionFormat = compression;
                settings.loadType = loadType;
                settings.preloadAudioData = true;
                settings.quality = 0.82f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
