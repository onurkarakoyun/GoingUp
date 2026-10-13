using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ElevatorGame.UI
{
    /// <summary>
    /// Controls the 3-heart Isaac-style Health HUD with punch scale feedback and empty heart sprites.
    /// </summary>
    public class HealthHUD : MonoBehaviour
    {
        [Header("Heart Elements")]
        [SerializeField] private List<Image> heartImages = new List<Image>();
        [SerializeField] private Sprite fullHeartSprite;
        [SerializeField] private Sprite emptyHeartSprite;

        [Header("Animation Settings")]
        [SerializeField] private float punchScaleAmount = 0.35f;
        [SerializeField] private float punchDuration = 0.25f;
        [SerializeField] private Color emptyHeartColor = new Color(0.4f, 0.4f, 0.4f, 0.7f);
        [SerializeField] private Color fullHeartColor = Color.white;

        private void Awake()
        {
            // Auto find child hearts if not assigned
            if (heartImages.Count == 0)
            {
                var images = GetComponentsInChildren<Image>();
                foreach (var img in images)
                {
                    if (img.gameObject != this.gameObject)
                    {
                        heartImages.Add(img);
                    }
                }
            }
        }

        /// <summary>
        /// Updates the HUD display according to current health (0 to maxHearts).
        /// </summary>
        public void UpdateHearts(int currentHealth, int maxHealth)
        {
            for (int i = 0; i < heartImages.Count; i++)
            {
                if (i >= maxHealth)
                {
                    heartImages[i].gameObject.SetActive(false);
                    continue;
                }

                heartImages[i].gameObject.SetActive(true);

                if (i < currentHealth)
                {
                    // Full Heart
                    if (fullHeartSprite != null) heartImages[i].sprite = fullHeartSprite;
                    heartImages[i].color = fullHeartColor;
                }
                else
                {
                    // Empty Heart
                    if (emptyHeartSprite != null) heartImages[i].sprite = emptyHeartSprite;
                    heartImages[i].color = emptyHeartColor;
                }
            }
        }

        /// <summary>
        /// Plays hit feedback specifically on the heart that was just lost.
        /// </summary>
        public void OnDamageTaken(int newHealth, int maxHealth)
        {
            int lostIndex = newHealth; // The heart index that just became empty
            if (lostIndex >= 0 && lostIndex < heartImages.Count)
            {
                var heartImg = heartImages[lostIndex];
                DOTween.Kill(heartImg.transform);

                // Punch scale with slight rotation & shrink
                heartImg.transform.DOPunchScale(new Vector3(punchScaleAmount, punchScaleAmount, 0f), punchDuration, 10, 1f);

                // Switch sprite to empty
                if (emptyHeartSprite != null)
                {
                    heartImg.sprite = emptyHeartSprite;
                }
                heartImg.DOColor(emptyHeartColor, 0.15f);
            }
        }

        public void ResetHearts(int maxHealth = 3)
        {
            for (int i = 0; i < heartImages.Count; i++)
            {
                DOTween.Kill(heartImages[i].transform);
                heartImages[i].transform.localScale = Vector3.one;
                if (i < maxHealth)
                {
                    heartImages[i].gameObject.SetActive(true);
                    if (fullHeartSprite != null) heartImages[i].sprite = fullHeartSprite;
                    heartImages[i].color = fullHeartColor;
                }
                else
                {
                    heartImages[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var img in heartImages)
            {
                if (img != null) DOTween.Kill(img.transform);
            }
        }
    }
}
