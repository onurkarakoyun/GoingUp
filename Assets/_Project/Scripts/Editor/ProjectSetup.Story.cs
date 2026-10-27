using System.Collections.Generic;
using System.IO;
using Elevator.UI;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Story cutscenes: panel art from Art/AI/Cutscenes, captions from localization.</summary>
    public static partial class ProjectSetup
    {
        private const string DataCutscenes = Root + "/Data/Cutscenes";

        /// <summary>Creates / refreshes every cutscene asset; returns the intro.</summary>
        private static CutsceneSO CreateCutscenes()
        {
            if (!AssetDatabase.IsValidFolder(DataCutscenes)) AssetDatabase.CreateFolder(Root + "/Data", "Cutscenes");
            CutsceneSO intro = MakeCutscene("Cutscene_Intro", "intro", "Intro", 5, new[]
            {
                (new Vector2(1.12f, 1.0f), new Vector2(0f, 0.03f), new Vector2(0f, -0.02f)),
                (new Vector2(1.0f, 1.1f), new Vector2(-0.02f, 0f), new Vector2(0.02f, 0f)),
                (new Vector2(1.05f, 1.15f), new Vector2(0f, 0f), new Vector2(0f, 0.02f)),
                (new Vector2(1.15f, 1.05f), new Vector2(0.02f, 0f), new Vector2(-0.01f, 0f)),
                (new Vector2(1.0f, 1.2f), new Vector2(0f, -0.02f), new Vector2(0f, 0.02f))
            });
            MakeCutscene("Cutscene_Escape1", "escape1", "Escape1", 3, new[]
            {
                (new Vector2(1.1f, 1.0f), new Vector2(0.02f, 0f), new Vector2(-0.02f, 0f)),
                (new Vector2(1.0f, 1.12f), new Vector2(0f, 0f), new Vector2(0f, 0.02f)),
                (new Vector2(1.05f, 1.15f), new Vector2(0f, 0.02f), new Vector2(0f, -0.01f))
            });
            AssetDatabase.SaveAssets();
            return intro;
        }

        private static CutsceneSO MakeCutscene(string asset, string id, string artPrefix, int count,
                                               (Vector2 zoom, Vector2 from, Vector2 to)[] moves)
        {
            var c = GetOrCreate<CutsceneSO>(DataCutscenes, asset);
            c.Id = id;
            c.OncePerSlot = true;
            var panels = new List<CutsceneSO.Panel>();
            for (int i = 0; i < count; i++)
            {
                string art = $"Cutscenes/{artPrefix}_{i + 1}";
                Sprite sprite = File.Exists($"{ArtOverrides}/{art}.png") ? LoadAiSprite(art, 10f, new Vector2(0.5f, 0.5f)) : null;
                var m = moves[Mathf.Min(i, moves.Length - 1)];
                panels.Add(new CutsceneSO.Panel
                {
                    Image = sprite,
                    CaptionKey = $"cutscene.{id}.{i + 1}",
                    CaptionFallback = "",
                    Seconds = 4.5f,
                    Zoom = m.zoom,
                    PanFrom = m.from,
                    PanTo = m.to
                });
            }
            c.Panels = panels.ToArray();
            EditorUtility.SetDirty(c);
            return c;
        }
    }
}
