using System;
using System.IO;
using Elevator.Core.Save;
using Newtonsoft.Json;
using UnityEngine;

namespace Elevator.Save
{
    /// <summary>
    /// Newtonsoft JSON save in persistentDataPath. Writes to a temp file first,
    /// then swaps it in, so a crash mid-write cannot corrupt the existing save.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Save/Json Save Service", fileName = "JsonSaveService")]
    public sealed class JsonSaveServiceSO : SaveServiceSO
    {
        [SerializeField] private string fileName = "run_save.json";

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            MissingMemberHandling = MissingMemberHandling.Ignore
        };

        private string FilePath => Path.Combine(Application.persistentDataPath, Elevator.Core.Save.SaveSlots.FileName(fileName));

        public override bool HasSave => File.Exists(FilePath);

        public override void Save(RunSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            string tempPath = FilePath + ".tmp";
            try
            {
                File.WriteAllText(tempPath, JsonConvert.SerializeObject(data, Settings));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tempPath, FilePath);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Failed to write {FilePath}: {exception.Message}");
            }
        }

        public override bool TryLoad(out RunSaveData data)
        {
            data = null;
            if (!HasSave) return false;

            try
            {
                data = JsonConvert.DeserializeObject<RunSaveData>(File.ReadAllText(FilePath), Settings);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Corrupt save at {FilePath}: {exception.Message}");
                data = null;
            }

            if (data == null || data.Version != RunSaveData.CurrentVersion)
            {
                data = null;
                return false;
            }
            return true;
        }

        public override void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Failed to delete {FilePath}: {exception.Message}");
            }
        }
    }
}
