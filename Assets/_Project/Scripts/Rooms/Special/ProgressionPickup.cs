using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// The floor's progression item (elevator repair part) dropped by the end boss.
    /// Taking it stores the part in the run and starts the escape.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ProgressionPickup : MonoBehaviour
    {
        [SerializeField] private string repairItemId = "repair_button_floor2";
        [SerializeField] private RunStateSO runState;
        [SerializeField] private VoidEventChannelSO escapeTriggered;
        [SerializeField] private Transform visual;
        [SerializeField] private SoundCue pickupSound;

        private bool _taken;

        private void OnEnable()
        {
            if (visual == null) return;
            visual.DOKill();
            Vector3 rest = visual.localPosition;
            visual.localScale = Vector3.zero;
            DOTween.Sequence()
                .Append(visual.DOScale(1f, 0.4f).SetEase(Ease.OutBack))
                .Append(visual.DOLocalMoveY(rest.y + 0.15f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo))
                .SetLink(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_taken) return;
            Rigidbody2D body = other.attachedRigidbody;
            bool player = body != null ? body.CompareTag("Player") : other.CompareTag("Player");
            if (!player || other.isTrigger) return;

            _taken = true;
            if (runState != null && runState.HasActiveRun && !runState.Data.RepairItemIds.Contains(repairItemId))
            {
                runState.Data.RepairItemIds.Add(repairItemId);
            }
            pickupSound.Play();
            GetComponent<Collider2D>().enabled = false;
            Transform v = visual != null ? visual : transform;
            v.DOKill();
            v.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(() => gameObject.SetActive(false));
            if (escapeTriggered != null) escapeTriggered.Raise();
        }
    }
}
