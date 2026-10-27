using Elevator.UI;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    public static partial class ProjectSetup
    {
        /// <summary>Hold Caps Lock: the minimap grows to the screen centre over a dim backdrop.</summary>
        private static void AddMinimapExpander(MinimapHUD minimap, Assets a)
        {
            var panel = (RectTransform)minimap.transform;
            Transform canvas = panel.parent;
            Image backdrop = CreateImage(canvas, "MapBackdrop", null, new Color(0f, 0f, 0f, 0.75f), false);
            Stretch(backdrop.rectTransform, 0f);
            backdrop.raycastTarget = false;
            backdrop.transform.SetSiblingIndex(panel.GetSiblingIndex()); // right under the map
            var group = backdrop.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var expander = canvas.gameObject.AddComponent<MinimapExpander>();
            Set(expander, "input", a.InputReader);
            Set(expander, "mapPanel", panel);
            Set(expander, "backdrop", group);
        }
    }
}
