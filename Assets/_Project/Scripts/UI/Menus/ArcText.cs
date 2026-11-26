using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>
    /// Bends a TMP label along a circle (the banner's "GOING UP"): each letter moves down and turns
    /// with the arc. Positive radius = the text bows upward.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(TMP_Text))]
    public sealed class ArcText : MonoBehaviour
    {
        [SerializeField, Min(10f)] private float radius = 600f;

        private TMP_Text _text;
        private bool _dirty = true;

        private void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            _dirty = true;
        }

        private void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            if (_text != null) _text.ForceMeshUpdate();
        }

        private void OnValidate() => _dirty = true;

        private void OnTextChanged(Object obj)
        {
            if (obj == _text) _dirty = true;
        }

        private void LateUpdate()
        {
            if (!_dirty || _text == null) return;
            _dirty = false;
            // Our own mesh rebuild raises the change event too: listen again only afterwards, or the
            // arc would be redone every frame.
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            _text.ForceMeshUpdate();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            TMP_TextInfo info = _text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (!c.isVisible) continue;
                Vector3[] v = info.meshInfo[c.materialReferenceIndex].vertices;
                int k = c.vertexIndex;
                var pivot = new Vector3((v[k].x + v[k + 2].x) * 0.5f, c.baseLine, 0f);
                float angle = pivot.x / radius;
                var target = new Vector3(Mathf.Sin(angle) * radius, pivot.y + (Mathf.Cos(angle) - 1f) * radius, 0f);
                Quaternion turn = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
                for (int j = 0; j < 4; j++) v[k + j] = target + turn * (v[k + j] - pivot);
            }
            // Keep the arc from re-triggering itself through the change event.
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        }
    }
}
