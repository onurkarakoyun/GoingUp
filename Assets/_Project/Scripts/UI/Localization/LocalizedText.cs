using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>Sets a TMP text from a localization key and follows language changes live.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;
        [Tooltip("Shown if the key is missing from the table.")]
        [SerializeField] private string fallback;
        [SerializeField] private bool upperCase;

        private TMP_Text _text;

        public string Key
        {
            get => key;
            set { key = value; Refresh(); }
        }

        private void Awake() => _text = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => Loc.LanguageChanged -= Refresh;

        public void Refresh()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            string value = Loc.Get(key, string.IsNullOrEmpty(fallback) ? _text.text : fallback);
            _text.text = upperCase ? value.ToUpper(new System.Globalization.CultureInfo(Loc.Language == Core.Settings.GameLanguage.Turkish ? "tr-TR" : "en-US")) : value;
        }
    }
}
