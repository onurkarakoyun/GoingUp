using System;
using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElevatorGame.MiniGame
{
    [System.Serializable]
    public class WireNode
    {
        public string id;
        public Color wireColor;
        public Transform startAnchor;
        public Transform targetSocket;
        public Transform plugHandle;
        public LineRenderer lineRenderer;

        [HideInInspector] public Vector3 initialPlugPos;
        [HideInInspector] public bool isConnected;
    }

    /// <summary>
    /// In-World Drag & Drop Fuse Box / Cable Wiring Mini-Game.
    /// Player drags 3 color-coded wire plugs to their matching sockets in real-time
    /// while dodging enemy attacks in the room.
    /// </summary>
    public class WireMiniGame : WorldMiniGameBase
    {
        [Header("Wire Configuration")]
        [SerializeField] private List<WireNode> wires = new List<WireNode>();
        [SerializeField] private float snapDistance = 0.5f;

        [Header("Juice & Effects")]
        [SerializeField] private SpriteRenderer statusLight;
        [SerializeField] private Color lockedStatusColor = Color.red;
        [SerializeField] private Color solvedStatusColor = Color.green;

        private WireNode _activeDraggedWire;
        private Camera _mainCam;

        protected override void Awake()
        {
            base.Awake();
            _mainCam = Camera.main;
        }

        protected override void Start()
        {
            if (_mainCam == null) _mainCam = Camera.main;

            // Cache initial plug positions
            foreach (var wire in wires)
            {
                if (wire.plugHandle != null)
                {
                    wire.initialPlugPos = wire.plugHandle.localPosition;
                }
            }

            base.Start();
        }

        public override void ResetMiniGame()
        {
            isCompleted = false;
            _activeDraggedWire = null;

            foreach (var wire in wires)
            {
                wire.isConnected = false;
                if (wire.plugHandle != null)
                {
                    wire.plugHandle.localPosition = wire.initialPlugPos;
                }

                if (wire.lineRenderer != null)
                {
                    wire.lineRenderer.startColor = wire.wireColor;
                    wire.lineRenderer.endColor = wire.wireColor;
                    UpdateWireLine(wire);
                }
            }

            if (statusLight != null)
            {
                statusLight.color = lockedStatusColor;
            }
        }

        private void Update()
        {
            if (isCompleted) return;

            HandleDragInput();

            // Refresh line renderers each frame
            foreach (var wire in wires)
            {
                UpdateWireLine(wire);
            }
        }

        private void HandleDragInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = GetWorldMousePosition(mouseScreenPos);

            // 1. Mouse Button Down -> Detect plug under cursor
            if (mouse.leftButton.wasPressedThisFrame)
            {
                foreach (var wire in wires)
                {
                    if (wire.isConnected || wire.plugHandle == null) continue;

                    float dist = Vector2.Distance(mouseWorldPos, wire.plugHandle.position);
                    if (dist <= 0.6f)
                    {
                        _activeDraggedWire = wire;
                        wire.plugHandle.DOKill();
                        wire.plugHandle.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), 0.15f);
                        break;
                    }
                }
            }

            // 2. Dragging -> Follow cursor
            if (_activeDraggedWire != null && mouse.leftButton.isPressed)
            {
                _activeDraggedWire.plugHandle.position = new Vector3(mouseWorldPos.x, mouseWorldPos.y, transform.position.z - 0.1f);
            }

            // 3. Mouse Button Released -> Check Snap
            if (_activeDraggedWire != null && mouse.leftButton.wasReleasedThisFrame)
            {
                CheckSocketConnection(_activeDraggedWire);
                _activeDraggedWire = null;
            }
        }

        private void CheckSocketConnection(WireNode wire)
        {
            if (wire.targetSocket == null || wire.plugHandle == null) return;

            float dist = Vector2.Distance(wire.plugHandle.position, wire.targetSocket.position);
            if (dist <= snapDistance)
            {
                // Successful snap!
                wire.isConnected = true;
                wire.plugHandle.position = wire.targetSocket.position;

                // Hit juice
                wire.plugHandle.DOPunchScale(new Vector3(0.35f, 0.35f, 0f), 0.2f);
                CombatJuice.ScreenShake(0.08f, 0.1f);

                FloatingCombatPopup.Show(wire.targetSocket.position, "BAĞLANDI! ⚡", wire.wireColor);

                CheckCompletion();
            }
            else
            {
                // Snap back to initial position with spring ease
                wire.plugHandle.DOLocalMove(wire.initialPlugPos, 0.25f).SetEase(Ease.OutBack);
            }
        }

        private void CheckCompletion()
        {
            bool allConnected = true;
            foreach (var wire in wires)
            {
                if (!wire.isConnected)
                {
                    allConnected = false;
                    break;
                }
            }

            if (allConnected)
            {
                if (statusLight != null)
                {
                    statusLight.DOColor(solvedStatusColor, 0.2f);
                }

                CombatJuice.ScreenShake(0.25f, 0.3f);
                CombatJuice.HitStop(0.05f);

                FloatingCombatPopup.Show(transform.position + Vector3.up * 1.2f, "SİGORTA ÇÖZÜLDÜ! ⚙️", Color.yellow);

                CompleteMiniGame();
            }
        }

        private void UpdateWireLine(WireNode wire)
        {
            if (wire.lineRenderer == null || wire.startAnchor == null || wire.plugHandle == null) return;

            wire.lineRenderer.positionCount = 2;
            wire.lineRenderer.SetPosition(0, wire.startAnchor.position);
            wire.lineRenderer.SetPosition(1, wire.plugHandle.position);
        }

        private Vector3 GetWorldMousePosition(Vector2 screenPos)
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return Vector3.zero;

            Vector3 screenWithZ = new Vector3(screenPos.x, screenPos.y, Mathf.Abs(_mainCam.transform.position.z - transform.position.z));
            return _mainCam.ScreenToWorldPoint(screenWithZ);
        }

        /// <summary>
        /// Editor helper to auto-populate default 3 wires if none exist.
        /// </summary>
        public void SetupDefaultWires(Transform root)
        {
            wires.Clear();

            Color[] colors = { Color.red, Color.cyan, Color.yellow };
            string[] names = { "Red", "Blue", "Yellow" };

            for (int i = 0; i < 3; i++)
            {
                var wire = new WireNode
                {
                    id = names[i],
                    wireColor = colors[i]
                };

                // Create Start Anchor
                var startGo = new GameObject($"WireStart_{names[i]}");
                startGo.transform.SetParent(root, false);
                startGo.transform.localPosition = new Vector3(-0.7f, 0.5f - i * 0.5f, 0f);
                wire.startAnchor = startGo.transform;

                // Create Plug Handle
                var plugGo = new GameObject($"Plug_{names[i]}");
                plugGo.transform.SetParent(root, false);
                plugGo.transform.localPosition = new Vector3(-0.3f, 0.5f - i * 0.5f, 0f);
                wire.plugHandle = plugGo.transform;
                wire.initialPlugPos = wire.plugHandle.localPosition;

                var plugSr = plugGo.AddComponent<SpriteRenderer>();
                plugSr.color = colors[i];
                plugSr.sortingOrder = 15;

                var col = plugGo.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.25f;

                // Create Target Socket
                var socketGo = new GameObject($"Socket_{names[i]}");
                socketGo.transform.SetParent(root, false);
                socketGo.transform.localPosition = new Vector3(0.7f, 0.5f - i * 0.5f, 0f);
                wire.targetSocket = socketGo.transform;

                var socketSr = socketGo.AddComponent<SpriteRenderer>();
                socketSr.color = new Color(colors[i].r * 0.5f, colors[i].g * 0.5f, colors[i].b * 0.5f, 0.8f);
                socketSr.sortingOrder = 12;

                // Line Renderer
                var lr = startGo.AddComponent<LineRenderer>();
                lr.startWidth = 0.08f;
                lr.endWidth = 0.08f;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startColor = colors[i];
                lr.endColor = colors[i];
                lr.sortingOrder = 14;
                wire.lineRenderer = lr;

                wires.Add(wire);
            }
        }
    }
}
