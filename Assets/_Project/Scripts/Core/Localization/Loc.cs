using System;
using Elevator.Core.Settings;
using UnityEngine;

namespace Elevator.Core.Localization
{
    /// <summary>
    /// Runtime string lookup in the current language (GameSettings.Language).
    /// Missing keys fall back to the given fallback text, then to the key itself.
    /// </summary>
    public static class Loc
    {
        private static LocalizationTableSO _table;
        private static bool _loaded;
        private static GameLanguage _language;
        private static bool _hooked;

        /// <summary>Raised when the language changes (not on volume changes).</summary>
        public static event Action LanguageChanged;

        public static GameLanguage Language => GameSettings.Language;

        public static LocalizationTableSO Table
        {
            get
            {
                if (!_loaded)
                {
                    _table = Resources.Load<LocalizationTableSO>(LocalizationTableSO.ResourcePath);
                    _loaded = true;
                }
                return _table;
            }
        }

        public static string Get(string key, string fallback = null)
        {
            EnsureHooked();
            if (!string.IsNullOrEmpty(key) && Table != null && Table.TryGet(key, out LocalizedEntry e))
            {
                string value = Language == GameLanguage.Turkish ? e.Tr : e.En;
                if (!string.IsNullOrEmpty(value)) return value;
                string other = Language == GameLanguage.Turkish ? e.En : e.Tr;
                if (!string.IsNullOrEmpty(other)) return other;
            }
            return fallback ?? key;
        }

        /// <summary>Upper case by the game language's rules (Turkish ı→I, i→İ; ToUpperInvariant leaves ı alone).</summary>
        public static string Upper(string text) => text?.ToUpper(new System.Globalization.CultureInfo(
            Language == GameLanguage.Turkish ? "tr-TR" : "en-US"));

        public static bool Has(string key) => !string.IsNullOrEmpty(key) && Table != null && Table.TryGet(key, out _);

        private static void EnsureHooked()
        {
            if (_hooked) return;
            _hooked = true;
            _language = GameSettings.Language;
            GameSettings.Changed += OnSettingsChanged;
        }

        private static void OnSettingsChanged()
        {
            GameLanguage now = GameSettings.Language;
            if (now == _language) return;
            _language = now;
            LanguageChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _table = null;
            _loaded = false;
            if (_hooked) GameSettings.Changed -= OnSettingsChanged;
            _hooked = false;
            LanguageChanged = null;
        }
    }
}
