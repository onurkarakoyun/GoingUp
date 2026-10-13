using System;
using DG.Tweening;
using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// One clickable piece of a console (terminal, socket, button). Forwards clicks to its owner.
    /// Must sit on the Interactable layer so mouse fire is suppressed over it.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class MiniGamePart : MonoBehaviour, IWorldClickable
    {
        [SerializeField] private int index;
        [SerializeField] private SpriteRenderer visual;

        private Func<bool> _isInteractable;
        private Action<MiniGamePart> _onClick;
        private Vector3 _baseScale;

        public int Index => index;
        public SpriteRenderer Visual => visual;

        public bool IsInteractable => _isInteractable != null && _isInteractable();

        private void Awake()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
        }

        public void Bind(Func<bool> isInteractable, Action<MiniGamePart> onClick)
        {
            _isInteractable = isInteractable;
            _onClick = onClick;
        }

        public void OnPointerEnter()
        {
            transform.DOKill();
            transform.DOScale(_baseScale * 1.12f, 0.08f).SetLink(gameObject);
        }

        public void OnPointerExit()
        {
            transform.DOKill();
            transform.DOScale(_baseScale, 0.08f).SetLink(gameObject);
        }

        public void OnPointerClick()
        {
            transform.DOKill(complete: true);
            transform.localScale = _baseScale;
            transform.DOPunchScale(Vector3.one * -0.15f, 0.15f, 6, 0.5f).SetLink(gameObject);
            _onClick?.Invoke(this);
        }
    }
}
