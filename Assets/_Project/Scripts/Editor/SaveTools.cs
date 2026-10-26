using System.IO;
using System.Linq;
using Elevator.Core.Save;
using Elevator.Items;
using UnityEditor;
using UnityEngine;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Elevator > Save: wipe progress to test from scratch (scrap, cabin upgrades, run save,
    /// history), or top up scrap for testing upgrades. Settings (volume, language) are kept.
    /// </summary>
    public static class SaveTools
    {
        private const string MetaDbPath = "Assets/_Project/Data/Items/MetaUpgrades.asset";
        private const string RunStatePath = "Assets/_Project/Data/Run/RunState.asset";

        [MenuItem("Elevator/Save/Reset All Progress")]
        public static void ResetAllProgress()
        {
            if (!EditorUtility.DisplayDialog("Reset progress",
                    "Delete the run save, all scrap, every cabin upgrade level and the run history?\n\nSettings stay.",
                    "Reset", "Cancel")) return;

            int files = 0;
            foreach (string f in Directory.GetFiles(Application.persistentDataPath, "run_save*"))
            {
                File.Delete(f);
                files++;
            }

            var db = AssetDatabase.LoadAssetAtPath<MetaUpgradeDatabaseSO>(MetaDbPath);
            var ids = db != null ? db.Upgrades.Where(u => u != null).Select(u => u.Id).ToList() : new System.Collections.Generic.List<string>();
            MetaProgress.ResetAll(ids);
            RunHistory.ResetAll();

            var run = AssetDatabase.LoadAssetAtPath<RunStateSO>(RunStatePath);
            if (run != null) run.Clear();

            Debug.Log($"[Elevator] Progress reset: {files} save file(s), scrap and {ids.Count} upgrades cleared.");
        }

        [MenuItem("Elevator/Save/Add 200 Scrap (test)")]
        public static void AddScrap()
        {
            MetaProgress.AddScrap(200);
            Debug.Log($"[Elevator] Scrap: {MetaProgress.Scrap}");
        }

        [MenuItem("Elevator/Save/Open Save Folder")]
        public static void OpenFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
