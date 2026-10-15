using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Localization
{
    [Serializable]
    public sealed class LocalizedEntry
    {
        public string Key;
        [TextArea(1, 6)] public string Tr;
        [TextArea(1, 6)] public string En;

        // Last seeded defaults. If Tr/En still equal these, nobody edited them and a newer
        // default may replace them; edited text is never overwritten.
        [HideInInspector] public string DefaultTr;
        [HideInInspector] public string DefaultEn;
    }

    /// <summary>
    /// Key -> TR/EN strings. Lives at Resources/LocalizationTable. Content keys follow
    /// conventions (skill.&lt;asset&gt;.name, item.&lt;id&gt;.desc, ...) so data assets need no extra fields.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Localization/Table", fileName = "LocalizationTable")]
    public sealed class LocalizationTableSO : ScriptableObject
    {
        public const string ResourcePath = "LocalizationTable";

        public List<LocalizedEntry> Entries = new List<LocalizedEntry>();

        [NonSerialized] private Dictionary<string, LocalizedEntry> _lookup;

        public bool TryGet(string key, out LocalizedEntry entry)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, LocalizedEntry>();
                foreach (LocalizedEntry e in Entries)
                {
                    if (e != null && !string.IsNullOrEmpty(e.Key)) _lookup[e.Key] = e;
                }
            }
            return _lookup.TryGetValue(key, out entry);
        }

        public void InvalidateCache() => _lookup = null;

        private void OnValidate() => _lookup = null;
    }
}
