using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ElevatorGame.MiniGame
{
    /// <summary>
    /// Base class for in-world clickable/draggable mini-games.
    /// Strict rule: NOT a fullscreen UI panel! Exists as an interactive 2D world object.
    /// Player moves with WASD to dodge enemies while interacting with the mouse.
    /// </summary>
    public abstract class WorldMiniGameBase : MonoBehaviour, IMiniGame
    {
        [Header("Mini-Game State")]
        [SerializeField] protected bool isCompleted;

        [Header("Interaction & Prompt")]
        [SerializeField] protected Transform interactPromptRoot;
        [SerializeField] protected TextMeshPro promptText;
        [SerializeField] protected SpriteRenderer consoleRenderer;
        [SerializeField] protected Color normalColor = Color.white;
        [SerializeField] protected Color hoverColor = new Color(1f, 0.95f, 0.6f, 1f);

        [Header("Rewards & Drops")]
        [SerializeField] protected GameObject dropPrefab;
        [SerializeField] protected Transform dropSpawnPoint;

        public bool IsCompleted => isCompleted;
        public event Action OnMiniGameCompleted;

        protected bool isHovered;

        protected virtual void Awake()
        {
            if (consoleRenderer == null) consoleRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        protected virtual void Start()
        {
            ResetMiniGame();
            UpdateVisuals();
        }

        public abstract void ResetMiniGame();

        protected virtual void OnMouseEnter()
        {
            if (isCompleted) return;
            isHovered = true;
            OnHoverEnter();
        }

        protected virtual void OnMouseExit()
        {
            if (isCompleted) return;
            isHovered = false;
            OnHoverExit();
        }

        protected virtual void OnHoverEnter()
        {
            if (consoleRenderer != null)
            {
                consoleRenderer.DOColor(hoverColor, 0.15f);
            }

            if (interactPromptRoot != null)
            {
                interactPromptRoot.gameObject.SetActive(true);
                interactPromptRoot.localScale = Vector3.zero;
                interactPromptRoot.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack);
            }
        }

        protected virtual void OnHoverExit()
        {
            if (consoleRenderer != null)
            {
                consoleRenderer.DOColor(normalColor, 0.15f);
            }

            if (interactPromptRoot != null)
            {
                interactPromptRoot.DOScale(Vector3.zero, 0.15f)
                    .OnComplete(() => interactPromptRoot.gameObject.SetActive(false));
            }
        }

        protected virtual void CompleteMiniGame()
        {
            if (isCompleted) return;
            isCompleted = true;

            Debug.Log($"[WorldMiniGame] {gameObject.name} tamamlandı!");

            // Feedback: Juice pop
            transform.DOPunchScale(new Vector3(0.18f, 0.18f, 0f), 0.35f, 10, 1f);

            if (interactPromptRoot != null)
            {
                interactPromptRoot.gameObject.SetActive(false);
            }

            // Spawn Drops: Mandatory Floor Key + Random Passive Item
            SpawnCompletionDrops();

            OnMiniGameCompleted?.Invoke();
        }

        protected virtual void SpawnCompletionDrops()
        {
            Vector3 origin = dropSpawnPoint != null ? dropSpawnPoint.position : transform.position;

            // 1. Mandatory Elevator Floor Key
            SpawnSingleDrop(DropType.ElevatorKey, "Asansör Tuşu", origin + Vector3.down * 0.8f + Vector3.left * 0.7f);

            // 2. Random Passive Item
            DropType[] buffs = { DropType.HeartPickup, DropType.SpeedBoots, DropType.EnergyBattery };
            DropType randomBuff = buffs[UnityEngine.Random.Range(0, buffs.Length)];
            string buffName = randomBuff switch
            {
                DropType.HeartPickup => "Kutsal Kalp",
                DropType.SpeedBoots => "Yaylı Çizme (+Hız)",
                DropType.EnergyBattery => "Nükleer Pil (+Enerji)",
                _ => "Güçlendirici"
            };

            SpawnSingleDrop(randomBuff, buffName, origin + Vector3.down * 0.8f + Vector3.right * 0.7f);
        }

        protected virtual void SpawnSingleDrop(DropType type, string itemName, Vector3 targetPos)
        {
            Vector3 spawnOrigin = dropSpawnPoint != null ? dropSpawnPoint.position : transform.position;

            GameObject dropObj;
            if (dropPrefab != null)
            {
                dropObj = Instantiate(dropPrefab, spawnOrigin, Quaternion.identity);
            }
            else
            {
                dropObj = new GameObject($"Drop_{type}");
                dropObj.transform.position = spawnOrigin;
                var sr = dropObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 8;
                var col = dropObj.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.35f;
                dropObj.AddComponent<ItemDropPickup>();
            }

            var pickup = dropObj.GetComponent<ItemDropPickup>();
            if (pickup != null)
            {
                pickup.Initialize(type, itemName, null);
                pickup.PopLaunch(targetPos);
            }
        }

        protected virtual void UpdateVisuals() { }
    }
}
