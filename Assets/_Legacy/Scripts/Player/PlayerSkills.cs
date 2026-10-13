using System;
using DG.Tweening;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElevatorGame.Player
{
    /// <summary>
    /// Controls the 3 Active Skills for the Player:
    /// Q: EMP Area Stun (2s freeze around player)
    /// E: Steel Cable Harpoon (hurls enemy into wall)
    /// Space: Mirror Dash + Holographic Decoy (attracts enemies for 2s then shatters)
    /// </summary>
    public class PlayerSkills : MonoBehaviour
    {
        [Header("Skill Q: EMP Stun")]
        [SerializeField] private float empCooldown = 8.0f;
        [SerializeField] private float empRadius = 5.5f;
        [SerializeField] private float empStunDuration = 2.0f;

        [Header("Skill E: Steel Hook")]
        [SerializeField] private float hookCooldown = 5.0f;
        [SerializeField] private GameObject hookPrefab;

        [Header("Skill Space: Mirror Dash & Decoy")]
        [SerializeField] private float dashCooldown = 4.0f;
        [SerializeField] private float dashSpeed = 16f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private GameObject decoyPrefab;

        public event Action<int, float, float> OnCooldownChanged; // slotIndex (0: Q, 1: E, 2: Space), current, max

        private float _lastEmpTime = -99f;
        private float _lastHookTime = -99f;
        private float _lastDashTime = -99f;

        private Rigidbody2D _rb;
        private PlayerController2D _playerController;
        private bool _isDashing;

        public float QCooldownPercent => Mathf.Clamp01((Time.time - _lastEmpTime) / empCooldown);
        public float ECooldownPercent => Mathf.Clamp01((Time.time - _lastHookTime) / hookCooldown);
        public float SpaceCooldownPercent => Mathf.Clamp01((Time.time - _lastDashTime) / dashCooldown);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _playerController = GetComponent<PlayerController2D>();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // Q: EMP Stun
            if (kb.qKey.wasPressedThisFrame && Time.time >= _lastEmpTime + empCooldown)
            {
                TriggerSkillQ();
            }

            // E: Steel Hook
            if (kb.eKey.wasPressedThisFrame && Time.time >= _lastHookTime + hookCooldown)
            {
                TriggerSkillE();
            }

            // Space: Dash & Decoy
            if (kb.spaceKey.wasPressedThisFrame && Time.time >= _lastDashTime + dashCooldown && !_isDashing)
            {
                TriggerSkillSpace();
            }

            // Update UI events
            OnCooldownChanged?.Invoke(0, Mathf.Clamp(Time.time - _lastEmpTime, 0f, empCooldown), empCooldown);
            OnCooldownChanged?.Invoke(1, Mathf.Clamp(Time.time - _lastHookTime, 0f, hookCooldown), hookCooldown);
            OnCooldownChanged?.Invoke(2, Mathf.Clamp(Time.time - _lastDashTime, 0f, dashCooldown), dashCooldown);
        }

        public void TriggerSkillQ()
        {
            _lastEmpTime = Time.time;
            Debug.Log("[PlayerSkills] Q: EMP Stun Activated!");

            CombatJuice.ScreenShake(0.2f, 0.25f);
            CombatJuice.HitStop(0.04f);

            // Stun all enemies in radius
            var enemies = FindObjectsByType<EnemyController2D>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
            {
                if (enemy != null && Vector2.Distance(transform.position, enemy.transform.position) <= empRadius)
                {
                    enemy.Stun(empStunDuration);
                }
            }

            // Procedural shockwave visual
            SpawnShockwaveRing(transform.position, empRadius);
        }

        public void TriggerSkillE()
        {
            _lastHookTime = Time.time;
            Debug.Log("[PlayerSkills] E: Steel Cable Hook Fired!");

            Vector2 aimDir = GetAimDirection();

            if (hookPrefab != null)
            {
                var hookObj = Instantiate(hookPrefab, transform.position + (Vector3)(aimDir * 0.4f), Quaternion.identity);
                var hook = hookObj.GetComponent<SteelHookProjectile>();
                if (hook != null) hook.Launch(aimDir);
            }
            else
            {
                // Procedural hook
                var go = new GameObject("SteelHook");
                go.transform.position = transform.position + (Vector3)(aimDir * 0.4f);
                var sr = go.AddComponent<SpriteRenderer>();
#if UNITY_EDITOR
                sr.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tear_projectile.png");
#endif
                sr.color = new Color(0.7f, 0.75f, 0.8f, 1f);
                sr.sortingOrder = 5;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.25f;
                var hook = go.AddComponent<SteelHookProjectile>();
                hook.Launch(aimDir);
            }
        }

        public void TriggerSkillSpace()
        {
            _lastDashTime = Time.time;
            Debug.Log("[PlayerSkills] Space: Mirror Dash & Decoy Triggered!");

            Vector2 dashDir = _playerController != null && _playerController.MovementInput != Vector2.zero
                ? _playerController.MovementInput.normalized
                : GetAimDirection();

            // 1. Leave behind Decoy at starting position
            SpawnMirrorDecoy(transform.position);

            // 2. Perform fast Dash
            _isDashing = true;
            _rb.linearVelocity = dashDir * dashSpeed;

            // Invulnerability during dash
            var ph = GetComponent<PlayerHealth>();

            DOVirtual.DelayedCall(dashDuration, () =>
            {
                _isDashing = false;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
            });
        }

        private Vector2 GetAimDirection()
        {
            var cam = Camera.main;
            if (cam != null && Mouse.current != null)
            {
                Vector3 mousePos = Mouse.current.position.ReadValue();
                mousePos.z = Mathf.Abs(cam.transform.position.z);
                Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);
                Vector2 diff = (Vector2)(worldPos - transform.position);
                if (diff.sqrMagnitude > 0.01f) return diff.normalized;
            }
            return Vector2.right;
        }

        private void SpawnShockwaveRing(Vector3 center, float radius)
        {
            var wave = new GameObject("EMP_Shockwave");
            wave.transform.position = center;
            var sr = wave.AddComponent<SpriteRenderer>();
#if UNITY_EDITOR
            sr.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tear_projectile.png");
#endif
            sr.color = new Color(0.3f, 0.85f, 1f, 0.85f);
            sr.sortingOrder = 10;

            wave.transform.localScale = Vector3.zero;
            wave.transform.DOScale(Vector3.one * (radius * 2.2f), 0.35f).SetEase(Ease.OutQuad);
            sr.DOFade(0f, 0.35f).OnComplete(() => Destroy(wave));
        }

        private void SpawnMirrorDecoy(Vector3 pos)
        {
            if (decoyPrefab != null)
            {
                Instantiate(decoyPrefab, pos, Quaternion.identity);
            }
            else
            {
                var decoyGo = new GameObject("MirrorDecoy");
                decoyGo.transform.position = pos;
                var sr = decoyGo.AddComponent<SpriteRenderer>();
                sr.sprite = GetComponentInChildren<SpriteRenderer>()?.sprite;
                sr.sortingOrder = 2;
                decoyGo.AddComponent<MirrorDecoy2D>();
            }
        }
    }
}
