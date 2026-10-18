using System.Collections.Generic;
using Elevator.Core.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elevator.MiniGames
{
    /// <summary>
    /// A console spot in a room that holds every console variant (inactive). On first use it
    /// keeps one and removes the rest: the variant least used so far on this floor and in the
    /// run wins (random tie-break), so consoles rarely repeat. Pin one with <c>fixedId</c>.
    /// </summary>
    public sealed class ConsoleSlot : MonoBehaviour
    {
        [SerializeField] private WorldMiniGameBase[] variants = new WorldMiniGameBase[0];
        [Tooltip("Empty = pick from the pool. Otherwise always this console id.")]
        [SerializeField] private string fixedId = "";
        [SerializeField] private RunStateSO runState;

        private static readonly Dictionary<string, int> UsedOnFloor = new Dictionary<string, int>();
        private static int _floorSceneHandle = -1;

        private WorldMiniGameBase _chosen;

        public WorldMiniGameBase Chosen
        {
            get
            {
                if (_chosen == null) Choose();
                return _chosen;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            UsedOnFloor.Clear();
            _floorSceneHandle = -1;
        }

        private void Awake()
        {
            if (_chosen == null) Choose();
        }

        private void Choose()
        {
            int handle = gameObject.scene.handle;
            if (handle != _floorSceneHandle)
            {
                UsedOnFloor.Clear();
                _floorSceneHandle = handle;
            }

            var candidates = new List<WorldMiniGameBase>();
            foreach (WorldMiniGameBase v in variants)
            {
                if (v == null) continue;
                if (!string.IsNullOrEmpty(fixedId) && v.Id != fixedId) continue;
                candidates.Add(v);
            }
            if (candidates.Count == 0) foreach (WorldMiniGameBase v in variants) if (v != null) candidates.Add(v);
            if (candidates.Count == 0) return;

            List<string> runUsed = runState != null && runState.HasActiveRun ? runState.Data.UsedMiniGameIds : null;
            int best = int.MaxValue;
            var pool = new List<WorldMiniGameBase>();
            foreach (WorldMiniGameBase v in candidates)
            {
                UsedOnFloor.TryGetValue(v.Id, out int floorCount);
                int runCount = 0;
                if (runUsed != null) foreach (string id in runUsed) if (id == v.Id) runCount++;
                int score = floorCount * 100 + runCount; // never repeat on a floor before the pool runs out
                if (score < best) { best = score; pool.Clear(); }
                if (score == best) pool.Add(v);
            }

            _chosen = pool[Random.Range(0, pool.Count)];
            UsedOnFloor.TryGetValue(_chosen.Id, out int used);
            UsedOnFloor[_chosen.Id] = used + 1;
            if (runUsed != null) runUsed.Add(_chosen.Id);

            foreach (WorldMiniGameBase v in variants)
            {
                if (v == null || v == _chosen) continue;
                v.gameObject.SetActive(false);
                Destroy(v.gameObject);
            }
            _chosen.gameObject.SetActive(true);
        }
    }
}
