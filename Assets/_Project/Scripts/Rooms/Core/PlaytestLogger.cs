using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Elevator.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elevator.Rooms
{
    /// <summary>
    /// Balance data without a designer watching: one CSV row per cleared room (time to clear,
    /// damage taken, HP left) and one per death. Attaches itself to every scene that has rooms.
    /// File: Application.persistentDataPath/playtest_log.csv
    /// </summary>
    public sealed class PlaytestLogger : MonoBehaviour
    {
        private const string Header = "timestamp,session,scene,room,type,event,seconds,damage_taken,hp_after,hp_max";
        private static readonly string Session = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        private readonly Dictionary<RoomController, (float start, float damage)> _open = new Dictionary<RoomController, (float, float)>();
        private RoomController[] _rooms = Array.Empty<RoomController>();
        private Health _player;
        private RoomController _current;
        private float _sceneStart;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "playtest_log.csv");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded; // survives play sessions without a domain reload
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachTo(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode _) => AttachTo(scene);

        private static void AttachTo(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<PlaytestLogger>() != null) return;
            }
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<RoomController>(true) == null) continue;
                var go = new GameObject("PlaytestLogger");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<PlaytestLogger>();
                return;
            }
        }

        private void Start()
        {
            _sceneStart = Time.time;
            _rooms = FindObjectsByType<RoomController>(FindObjectsSortMode.None);
            foreach (RoomController r in _rooms)
            {
                r.Activated += OnActivated;
                r.Cleared += OnCleared;
            }
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            _player = p != null ? p.GetComponent<Health>() : null;
            if (_player != null)
            {
                _player.Damaged += OnPlayerDamaged;
                _player.Died += OnPlayerDied;
            }
            Write(null, "scene_start", 0f, 0f);
        }

        private void OnDestroy()
        {
            foreach (RoomController r in _rooms)
            {
                if (r == null) continue;
                r.Activated -= OnActivated;
                r.Cleared -= OnCleared;
            }
            if (_player != null)
            {
                _player.Damaged -= OnPlayerDamaged;
                _player.Died -= OnPlayerDied;
            }
        }

        private void OnActivated(RoomController room)
        {
            _current = room;
            _open[room] = (Time.time, 0f);
        }

        private void OnCleared(RoomController room)
        {
            if (!_open.TryGetValue(room, out var o)) return;
            _open.Remove(room);
            Write(room, "clear", Time.time - o.start, o.damage);
        }

        private void OnPlayerDamaged(DamageInfo info, float amount)
        {
            if (_current != null && _open.TryGetValue(_current, out var o)) _open[_current] = (o.start, o.damage + amount);
        }

        private void OnPlayerDied()
        {
            bool inRoom = _current != null && _open.TryGetValue(_current, out _);
            var o = inRoom ? _open[_current] : (start: _sceneStart, damage: 0f);
            Write(inRoom ? _current : null, "death", Time.time - o.start, o.damage);
        }

        private void Write(RoomController room, string evt, float seconds, float damage)
        {
            try
            {
                bool fresh = !File.Exists(FilePath);
                var c = CultureInfo.InvariantCulture;
                string line = string.Join(",",
                    DateTime.Now.ToString("s", c), Session, gameObject.scene.name,
                    room != null ? room.RoomId : "", room != null ? room.Type.ToString() : "", evt,
                    seconds.ToString("0.0", c), damage.ToString("0", c),
                    _player != null ? _player.Current.ToString("0", c) : "",
                    _player != null ? _player.Max.ToString("0", c) : "");
                File.AppendAllText(FilePath, (fresh ? Header + "\n" : "") + line + "\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"PlaytestLogger: {e.Message}");
            }
        }
    }
}
