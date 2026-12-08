using Elevator.Combat;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>One cup of the shell game: E picks it once the shuffle has stopped.</summary>
    public sealed class CupChoice : MonoBehaviour, IInteractable, IDamageable
    {
        public Faction Faction => Faction.Neutral;
        public bool IsAlive => true;

        /// <summary>A hit picks the cup too (same as E).</summary>
        public bool TakeDamage(in DamageInfo info)
        {
            if (info.SourceFaction != Faction.Player || !CanInteract) return false;
            _puzzle.Choose(_index);
            return true;
        }

        private CupGamePuzzle _puzzle;
        private int _index;
        private Transform _player;

        public void Init(CupGamePuzzle puzzle, int index)
        {
            _puzzle = puzzle;
            _index = index;
        }

        public bool CanInteract => _puzzle != null && _puzzle.Choosing;
        public float FocusDistance => _player != null ? Vector2.Distance(_player.position, transform.position) : 99f;
        public string PromptTitle => Loc.Get("puzzle.cup.title", "Cup");
        public string PromptBody => Loc.Get("puzzle.cup.body", "Which one hides the bunny? E or a hit lifts the glowing cup.");
        public string PromptAction => Loc.Get("puzzle.cup.action", "Lift");
        public Vector3 PromptAnchor => transform.position + Vector3.up * 1.6f;

        public void Interact()
        {
            if (CanInteract) _puzzle.Choose(_index);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            _player = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
            InteractFocus.Enter(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayer(other)) InteractFocus.Exit(this);
        }

        private void OnDisable() => InteractFocus.Exit(this);

        private static bool IsPlayer(Collider2D other)
        {
            if (other.isTrigger) return false;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null ? body.CompareTag("Player") : other.CompareTag("Player");
        }
    }
}
