using System;
using UnityEngine;

namespace Elevator.Core.Settings
{
    public enum GameLanguage
    {
        Turkish = 0,
        English = 1
    }

    /// <summary>
    /// Player options stored in PlayerPrefs. Master volume is applied to the AudioListener;
    /// Music/SFX are stored for the audio system; Language for the localization pass.
    /// </summary>
    public static class GameSettings
    {
        private const string MasterKey = "settings.master";
        private const string MusicKey = "settings.music";
        private const string SfxKey = "settings.sfx";
        private const string LanguageKey = "settings.language";
        private const string ShakeKey = "settings.shake";

        public static event Action Changed;

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(MasterKey, 1f);
            set { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); Apply(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.8f);
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Apply(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 0.8f);
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Apply(); }
        }

        /// <summary>Screen shake strength, 0 (off) .. 1 (full). Accessibility option.</summary>
        public static float ScreenShake
        {
            get => PlayerPrefs.GetFloat(ShakeKey, 1f);
            set { PlayerPrefs.SetFloat(ShakeKey, Mathf.Clamp01(value)); Apply(); }
        }

        public static GameLanguage Language
        {
            get => (GameLanguage)PlayerPrefs.GetInt(LanguageKey, (int)GameLanguage.Turkish);
            set { PlayerPrefs.SetInt(LanguageKey, (int)value); Apply(); }
        }

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnBoot() => AudioListener.volume = MasterVolume;
    }
}
