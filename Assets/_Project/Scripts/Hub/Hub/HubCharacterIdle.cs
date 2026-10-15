using DG.Tweening;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Subtle breathing bob for the people standing in the cabin.</summary>
    public sealed class HubCharacterIdle : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.05f)] private float breath = 0.012f;
        [SerializeField, Min(0.2f)] private float period = 1.6f;

        private void Start()
        {
            Vector3 rest = transform.localScale;
            transform.DOScale(new Vector3(rest.x * (1f - breath * 0.4f), rest.y * (1f + breath), rest.z), period * 0.5f)
                .SetDelay(Random.Range(0f, period))
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }
    }
}
