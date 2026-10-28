using System.Collections.Generic;
using Elevator.Input;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Click a colored terminal, then the socket of the same color. A live wire follows the
    /// cursor while one is selected. Sockets are shuffled every activation.
    /// Parts 0..N-1 = terminals, N..2N-1 = sockets (same color order before shuffling).
    /// </summary>
    public sealed class WireMatchMiniGame : WorldMiniGameBase
    {
        [SerializeField] private Color[] wireColors = { Color.red, Color.yellow, new Color(0.3f, 0.6f, 1f), new Color(0.35f, 0.95f, 0.4f) };
        [SerializeField] private InputReaderSO input;
        [SerializeField] private Material wireMaterial;
        [SerializeField] private float wireWidth = 0.07f;

        private readonly Dictionary<int, LineRenderer> _connected = new Dictionary<int, LineRenderer>();
        private int[] _socketColor;
        private int _selectedTerminal = -1;
        private LineRenderer _liveWire;
        private Camera _cam;

        private int Pairs => wireColors.Length;

        protected override void OnActivated()
        {
            // Shuffle which color each socket expects, and repaint sockets.
            _socketColor = new int[Pairs];
            for (int i = 0; i < Pairs; i++) _socketColor[i] = i;
            for (int i = Pairs - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_socketColor[i], _socketColor[j]) = (_socketColor[j], _socketColor[i]);
            }

            for (int i = 0; i < Pairs; i++)
            {
                if (parts[i] != null && parts[i].Visual != null) parts[i].Visual.color = wireColors[i];
                MiniGamePart socket = parts[Pairs + i];
                if (socket != null && socket.Visual != null) socket.Visual.color = wireColors[_socketColor[i]] * 0.6f + Color.black * 0.4f;
            }
        }

        protected override void OnPartClicked(MiniGamePart part)
        {
            int index = part.Index;
            bool isTerminal = index < Pairs;

            if (isTerminal)
            {
                if (_connected.ContainsKey(index)) return;
                _selectedTerminal = index;
                ShowLiveWire(part.transform.position, wireColors[index]);
                return;
            }

            if (_selectedTerminal < 0) return;
            int socketSlot = index - Pairs;
            if (_socketColor[socketSlot] != _selectedTerminal)
            {
                Mistake();
                ClearSelection();
                return;
            }

            LineRenderer wire = CreateWire(wireColors[_selectedTerminal]);
            wire.SetPosition(0, Local(parts[_selectedTerminal].transform.position));
            wire.SetPosition(1, Local(part.transform.position));
            _connected[_selectedTerminal] = wire;
            ClearSelection();

            if (_connected.Count == Pairs) Complete();
        }

        private void Update()
        {
            if (_liveWire == null || _selectedTerminal < 0 || input == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 p = _cam.ScreenToWorldPoint(input.PointerScreenPosition);
            p.z = 0f;
            _liveWire.SetPosition(0, Local(parts[_selectedTerminal].transform.position));
            _liveWire.SetPosition(1, Local(p));
        }

        private void ShowLiveWire(Vector3 from, Color color)
        {
            if (_liveWire == null) _liveWire = CreateWire(color);
            _liveWire.startColor = _liveWire.endColor = new Color(color.r, color.g, color.b, 0.6f);
            _liveWire.SetPosition(0, Local(from));
            _liveWire.SetPosition(1, Local(from));
            _liveWire.enabled = true;
        }

        private void ClearSelection()
        {
            _selectedTerminal = -1;
            if (_liveWire != null) _liveWire.enabled = false;
        }

        // Wires live in the console's local space, so they fold away with the close-up panel.
        private Vector3 Local(Vector3 world)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            l.z = 0f;
            return l;
        }

        protected override void OnOpenChanged(bool open)
        {
            foreach (LineRenderer w in _connected.Values) if (w != null) w.enabled = open;
            if (!open) ClearSelection();
        }

        private LineRenderer CreateWire(Color color)
        {
            var go = new GameObject("Wire");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = false;
            line.startWidth = line.endWidth = wireWidth * transform.lossyScale.x; // width is in world units
            line.sharedMaterial = wireMaterial;
            line.startColor = line.endColor = color;
            line.sortingOrder = 14;
            return line;
        }
    }
}
