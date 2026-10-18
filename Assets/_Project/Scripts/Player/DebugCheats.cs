using Elevator.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Elevator.Player
{
    /// <summary>
    /// Editor / development-build test helpers. F1 = god mode (no damage), F2 = ×5 damage.
    /// Does nothing in release builds.
    /// </summary>
    public sealed class DebugCheats : MonoBehaviour, IDamageGate
    {
        [SerializeField] private PlayerWeapon weapon;
        [SerializeField, Min(1f)] private float damageScale = 5f;

        public bool GodMode { get; set; }
        public bool DamageBoost { get; private set; }

        public bool CanReceiveDamage(in DamageInfo info) => !GodMode;

        public void SetDamageBoost(bool on)
        {
            DamageBoost = on;
            if (weapon != null) weapon.ExtraDamageScale = on ? damageScale : 1f;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Awake()
        {
            if (weapon == null) weapon = GetComponent<PlayerWeapon>();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.f1Key.wasPressedThisFrame) GodMode = !GodMode;
            if (k.f2Key.wasPressedThisFrame) SetDamageBoost(!DamageBoost);
        }

        private void OnGUI()
        {
            if (!GodMode && !DamageBoost) return;
            string text = (GodMode ? "GOD " : "") + (DamageBoost ? $"x{damageScale:0} DMG" : "");
            GUI.color = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(10f, Screen.height - 28f, 300f, 24f), "[DEBUG] " + text);
        }
#else
        private void Awake() => enabled = false;
#endif
    }
}
