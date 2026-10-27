using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Elevator.Core.Save
{
    /// <summary>Summary of one save slot for the slot picker.</summary>
    public readonly struct SlotInfo
    {
        public readonly bool Exists;
        public readonly int Attempts;
        public readonly int Escapes;
        public readonly int Scrap;
        public readonly int LastFloor;
        public readonly DateTime LastPlayed;

        public SlotInfo(bool exists, int attempts, int escapes, int scrap, int lastFloor, DateTime lastPlayed)
        {
            Exists = exists;
            Attempts = attempts;
            Escapes = escapes;
            Scrap = scrap;
            LastFloor = lastFloor;
            LastPlayed = lastPlayed;
        }
    }

    /// <summary>
    /// Four Hades-style save slots. Every per-player PlayerPrefs key (scrap, upgrades, history,
    /// records) goes through <see cref="Key"/>, which prefixes it with the active slot; the run
    /// save file gets the slot in its name. Settings and key bindings stay global.
    /// </summary>
    public static class SaveSlots
    {
        public const int Count = 4;
        private const string ActiveKey = "slots.active";
        private const string RegistryKey = "slots.registry";
        private const string MigratedKey = "slots.migrated";

        private static int _active = -1;
        private static HashSet<string> _registry;

        public static int Active
        {
            get
            {
                if (_active < 0)
                {
                    _active = Mathf.Clamp(PlayerPrefs.GetInt(ActiveKey, 0), 0, Count - 1);
                    Migrate();
                }
                return _active;
            }
        }

        /// <summary>Active slot changed (meta caches re-read).</summary>
        public static event Action<int> Changed;

        public static string Key(string key) => Key(Active, key);

        public static string Key(int slot, string key)
        {
            Register(key);
            return $"slot{slot}.{key}";
        }

        /// <summary>Run save file name for the active slot.</summary>
        public static string FileName(string file) => FileName(Active, file);
        public static string FileName(int slot, string file) => $"slot{slot}_{file}";

        public static bool Exists(int slot)
        {
            _ = Active; // runs the one-time migration of pre-slot saves
            return PlayerPrefs.GetInt($"slot{slot}.created", 0) == 1;
        }

        /// <summary>Make the slot active (creating it if empty) and stamp it as played now.</summary>
        public static void Select(int slot)
        {
            _ = Active;
            _active = Mathf.Clamp(slot, 0, Count - 1);
            PlayerPrefs.SetInt(ActiveKey, _active);
            if (!Exists(_active))
            {
                PlayerPrefs.SetInt($"slot{_active}.created", 1);
            }
            Touch();
            Changed?.Invoke(_active);
        }

        /// <summary>Update "last played" of the active slot.</summary>
        public static void Touch()
        {
            PlayerPrefs.SetString($"slot{Active}.lastPlayed", DateTime.Now.ToString("o"));
            PlayerPrefs.Save();
        }

        public static SlotInfo Info(int slot)
        {
            if (!Exists(slot)) return new SlotInfo(false, 0, 0, 0, 0, DateTime.MinValue);
            int deaths = PlayerPrefs.GetInt(Key(slot, "history.deaths"), 0);
            int escapes = PlayerPrefs.GetInt(Key(slot, "history.escapes"), 0);
            int scrap = PlayerPrefs.GetInt(Key(slot, "meta.scrap"), 0);
            int floor = PlayerPrefs.GetInt(Key(slot, "history.lastFloor"), 0);
            DateTime.TryParse(PlayerPrefs.GetString($"slot{slot}.lastPlayed", ""), null,
                              System.Globalization.DateTimeStyles.RoundtripKind, out DateTime last);
            return new SlotInfo(true, deaths + escapes, escapes, scrap, floor, last);
        }

        /// <summary>Wipe a slot: every registered key and its run save file.</summary>
        public static void Delete(int slot, string runFile = "run_save.json")
        {
            LoadRegistry();
            foreach (string k in _registry) PlayerPrefs.DeleteKey($"slot{slot}.{k}");
            PlayerPrefs.DeleteKey($"slot{slot}.created");
            PlayerPrefs.DeleteKey($"slot{slot}.lastPlayed");
            PlayerPrefs.Save();
            string path = Path.Combine(Application.persistentDataPath, FileName(slot, runFile));
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception e) { Debug.LogWarning($"[Save] Could not delete {path}: {e.Message}"); }
            if (slot == Active) Changed?.Invoke(slot);
        }

        // ------------------------------------------------------------------ registry / migration

        private static void LoadRegistry()
        {
            if (_registry != null) return;
            _registry = new HashSet<string>();
            string raw = PlayerPrefs.GetString(RegistryKey, "");
            foreach (string k in raw.Split('|')) if (!string.IsNullOrEmpty(k)) _registry.Add(k);
        }

        private static void Register(string key)
        {
            LoadRegistry();
            if (!_registry.Add(key)) return;
            PlayerPrefs.SetString(RegistryKey, string.Join("|", _registry));
        }

        /// <summary>Saves from before slots existed become slot 1.</summary>
        private static void Migrate()
        {
            if (PlayerPrefs.GetInt(MigratedKey, 0) == 1) return;
            PlayerPrefs.SetInt(MigratedKey, 1);
            string[] keys =
            {
                "meta.scrap", "history.deaths", "history.escapes", "history.hubVisits", "history.lastOutcome", "history.lastFloor",
                "meta.upgrade.reinforced_hull", "meta.upgrade.whetstone", "meta.upgrade.greased_pulley",
                "meta.upgrade.coil_spring", "meta.upgrade.shock_absorber", "meta.upgrade.scrap_sense"
            };
            bool any = false;
            foreach (string k in keys)
            {
                if (!PlayerPrefs.HasKey(k)) continue;
                any = true;
                PlayerPrefs.SetInt($"slot0.{k}", PlayerPrefs.GetInt(k, 0));
                Register(k);
                PlayerPrefs.DeleteKey(k);
            }
            string oldFile = Path.Combine(Application.persistentDataPath, "run_save.json");
            if (File.Exists(oldFile))
            {
                any = true;
                try { File.Move(oldFile, Path.Combine(Application.persistentDataPath, FileName(0, "run_save.json"))); }
                catch (Exception e) { Debug.LogWarning($"[Save] Migration move failed: {e.Message}"); }
            }
            if (any)
            {
                PlayerPrefs.SetInt("slot0.created", 1);
                PlayerPrefs.SetString("slot0.lastPlayed", DateTime.Now.ToString("o"));
            }
            PlayerPrefs.Save();
        }
    }
}
