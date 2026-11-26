using System.Collections.Generic;
using Elevator.Audio;
using Elevator.Core.Audio;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Generated sounds + SoundLibrary + Resources/AudioConfig + sound channels.</summary>
    internal static class AudioSetup
    {
        internal const string GeneratedAudio = Root + "/Audio/Generated";
        internal const string DataAudio = Root + "/Data/Audio";
        internal const string ResourcesDir = Root + "/Resources";
        internal const string MusicDir = Root + "/Audio/Music";

        private static readonly (SoundId, string, float)[] Music =
        {
            (SoundId.MusicMenu, "Music_Menu", 0.75f),
            (SoundId.MusicExplore, "Music_Explore", 0.6f),
            (SoundId.MusicCombat, "Music_Combat", 0.6f),
            (SoundId.MusicBoss, "Music_Boss", 0.65f),
            (SoundId.MusicDeath, "Music_Death", 0.7f),
        };

        internal sealed class AudioAssets
        {
            public SoundChannelSO Sfx;
            public SoundChannelSO Ambience;
            public AudioConfigSO Config;

            public SoundCue Cue(SoundId id) => new SoundCue(Sfx, id);
        }

        [MenuItem("Elevator/Audio/Regenerate Sounds")]
        private static void RegenerateMenu()
        {
            int n = ProceduralAudioGenerator.WriteAll(GeneratedAudio, overwrite: true);
            AssetDatabase.Refresh();
            Ensure();
            Debug.Log($"[Elevator] Regenerated {n} sounds in {GeneratedAudio}.");
        }

        /// <summary>
        /// Idempotent. Writes only missing wavs, and only fills library slots that are empty or
        /// still point at a generated clip, so clips you dropped in by hand survive Build All.
        /// </summary>
        internal static AudioAssets Ensure()
        {
            EnsureFolderPath(GeneratedAudio);
            EnsureFolderPath(DataAudio);
            EnsureFolderPath(ResourcesDir);

            if (ProceduralAudioGenerator.WriteAll(GeneratedAudio, overwrite: false) > 0) AssetDatabase.Refresh();

            var a = new AudioAssets
            {
                Sfx = GetOrCreate<SoundChannelSO>(DataEvents, "SfxRequested"),
                Ambience = GetOrCreate<SoundChannelSO>(DataEvents, "AmbienceRequested")
            };

            var library = GetOrCreate<SoundLibrarySO>(DataAudio, "SoundLibrary");
            var byId = new Dictionary<SoundId, SoundEntry>();
            foreach (SoundEntry e in library.Entries) if (e != null) byId[e.Id] = e;

            var entries = new List<SoundEntry>();
            foreach (ProceduralAudioGenerator.Recipe r in ProceduralAudioGenerator.Recipes)
            {
                string clipPath = $"{GeneratedAudio}/{r.File}.wav";
                ConfigureImporter(clipPath, r.Id == SoundId.AmbIndustrialDrone);
                var generated = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);

                if (!byId.TryGetValue(r.Id, out SoundEntry entry))
                {
                    entry = new SoundEntry
                    {
                        Id = r.Id, Volume = r.Volume, PitchMin = r.PitchMin, PitchMax = r.PitchMax, MinInterval = r.MinInterval
                    };
                }
                bool custom = entry.Clip != null && !AssetDatabase.GetAssetPath(entry.Clip).StartsWith(GeneratedAudio);
                if (!custom) entry.Clip = generated;
                entries.Add(entry);
            }
            // Music loops (Audio/Music/Music_<Name>.ogg), stereo and streamed. Music_Main.ogg, when
            // present, is the one soundtrack for the menu, the hub and the floors (not the death sting).
            string mainTrack = $"{MusicDir}/Music_Main.ogg";
            bool hasMain = AssetDatabase.LoadAssetAtPath<AudioClip>(mainTrack) != null;
            foreach ((SoundId id, string file, float volume) in Music)
            {
                string path = hasMain && id != SoundId.MusicDeath ? mainTrack : $"{MusicDir}/{file}.ogg";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;
                ConfigureMusicImporter(path);
                if (!byId.TryGetValue(id, out SoundEntry entry)) entry = new SoundEntry { Id = id, Volume = volume, PitchMin = 1f, PitchMax = 1f };
                bool custom = entry.Clip != null && !AssetDatabase.GetAssetPath(entry.Clip).StartsWith(MusicDir);
                if (!custom) entry.Clip = clip;
                entries.Add(entry);
            }
            library.Entries = entries;
            EditorUtility.SetDirty(library);

            a.Config = GetOrCreate<AudioConfigSO>(ResourcesDir, AudioConfigSO.ResourcePath);
            a.Config.Library = library;
            a.Config.SfxChannel = a.Sfx;
            a.Config.AmbienceChannel = a.Ambience;
            EditorUtility.SetDirty(a.Config);
            AssetDatabase.SaveAssets();
            return a;
        }

        private static void ConfigureImporter(string path, bool longLoop)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            AudioClipLoadType load = longLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (importer.forceToMono && s.loadType == load) return;
            importer.forceToMono = true;
            s.loadType = load;
            s.compressionFormat = longLoop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            s.quality = 0.7f;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }

        private static void ConfigureMusicImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            if (!importer.forceToMono && s.loadType == AudioClipLoadType.Streaming) return;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }

        /// <summary>Floor soundtrack: explore / combat / boss loops driven by the rooms.</summary>
        internal static void AddFloorMusic(Transform parent)
        {
            var go = new GameObject("Floor_Music");
            go.transform.SetParent(parent, false);
            var director = go.AddComponent<Elevator.Rooms.FloorMusicDirector>();
            Set(director, "musicChannel", AmbienceChannel);
        }

        internal static void EnsureFolderPath(string folder)
        {
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        internal static SoundChannelSO SfxChannel => AssetDatabase.LoadAssetAtPath<SoundChannelSO>(DataEvents + "/SfxRequested.asset");
        internal static SoundChannelSO AmbienceChannel => AssetDatabase.LoadAssetAtPath<SoundChannelSO>(DataEvents + "/AmbienceRequested.asset");

        /// <summary>SFX cue on the shared SfxRequested channel.</summary>
        internal static SoundCue Cue(SoundId id) => new SoundCue(SfxChannel, id);

        /// <summary>Writes cue field(s) for a component in one line.</summary>
        internal static void SetCue(Object target, string field, SoundId id) => SetCue(target, field, Cue(id));

        /// <summary>Adds a SceneAmbience requester (None = silence) to a scene root.</summary>
        internal static void AddSceneAmbience(Transform parent, SoundId ambience)
        {
            var go = new GameObject("Scene_Ambience");
            go.transform.SetParent(parent, false);
            var amb = go.AddComponent<SceneAmbience>();
            Set(amb, "ambienceChannel", AmbienceChannel);
            Set(amb, "ambience", ambience);
        }

        /// <summary>Writes a SoundCue field (channel + id) through SerializedObject.</summary>
        internal static void SetCue(Object target, string field, SoundCue cue)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"[Elevator] Cue field '{field}' not found on {target.GetType().Name}.");
                return;
            }
            p.FindPropertyRelative("Channel").objectReferenceValue = cue.Channel;
            SerializedProperty id = p.FindPropertyRelative("Id");
            id.enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(SoundId)), cue.Id);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
