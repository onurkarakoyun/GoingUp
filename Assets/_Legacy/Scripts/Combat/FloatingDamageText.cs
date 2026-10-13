using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ElevatorGame.Combat
{
    /// <summary>
    /// Displays drifting floating combat text (e.g. "-10", "-25 CRIT!") using TextMeshPro
    /// with punch scale pop, upward float, and fade out.
    /// </summary>
    public class FloatingDamageText : MonoBehaviour
    {
        [SerializeField] private TextMeshPro textMesh;

        private void Awake()
        {
            if (textMesh == null) textMesh = GetComponent<TextMeshPro>();
        }

        public void Initialize(int damage, bool isCrit = false)
        {
            if (textMesh == null) textMesh = GetComponent<TextMeshPro>();

            textMesh.text = "-" + damage + (isCrit ? "!" : "");
            textMesh.color = isCrit ? new Color(1f, 0.85f, 0.15f, 1f) : new Color(0.95f, 0.22f, 0.25f, 1f);
            textMesh.fontSize = isCrit ? 6.5f : 5.0f;
            textMesh.alignment = TextAlignmentOptions.Center;
            textMesh.fontStyle = FontStyles.Bold;
            textMesh.sortingOrder = 50; // Always visible in front of sprites

            transform.localScale = Vector3.zero;

            // 1. Pop In
            transform.DOScale(isCrit ? Vector3.one * 1.3f : Vector3.one, 0.15f)
                .SetEase(Ease.OutBack);

            // 2. Float Upward with slight random X drift
            float driftX = Random.Range(-0.35f, 0.35f);
            float targetY = transform.position.y + Random.Range(0.8f, 1.2f);

            transform.DOMove(new Vector3(transform.position.x + driftX, targetY, transform.position.z), 0.65f)
                .SetEase(Ease.OutCubic);

            // 3. Fade Out and Destroy
            DOVirtual.DelayedCall(0.35f, () =>
            {
                if (textMesh != null)
                {
                    textMesh.DOFade(0f, 0.3f)
                        .OnComplete(() => Destroy(gameObject));
                }
                else
                {
                    Destroy(gameObject);
                }
            });
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
            if (textMesh != null) DOTween.Kill(textMesh);
        }
    }
}
