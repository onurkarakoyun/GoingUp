using System.Collections.Generic;
using System.Reflection;
using DG.Tweening;
using Elevator.Core.Feel;
using Elevator.Core.Settings;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Elevator.Hub
{
    /// <summary>
    /// Brings the painted cabin to life without touching the painting:
    ///  - every painted candle gets a real flickering 2D light (warming the walls, the conductor
    ///    and the player), a soft halo and a flame core, and now and then an ember drifting up;
    ///  - the window looks into the shaft: dark depth, two swaying cables and the lit landings of
    ///    other floors sliding past (slowly while waiting), each throwing a little light into the
    ///    cabin as it passes, often with the floor's enemies standing on it, lit from below;
    ///  - picking a floor is the transition: the landings speed up until they streak, the light
    ///    from the shaft floods the cabin, the view pushes into the window and the screen goes
    ///    to warm white, where the floor's own white fade takes over.
    /// Points are given in pixels of the cabin painting, so they follow it wherever it sits.
    /// Everything is parented to the cabin and so shakes with it.
    /// </summary>
    public sealed class HubAmbience : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer cabin;
        [Tooltip("Unlit sprite material for the glows (Mat_FxGlow).")]
        [SerializeField] private Material glowMaterial;

        [Header("Candles (flame centres, painting pixels from the top-left)")]
        [SerializeField] private Vector2[] candles =
        {
            new Vector2(492f, 266f), new Vector2(636f, 268f), new Vector2(1372f, 278f), new Vector2(1515f, 272f)
        };
        [SerializeField] private Color candleColor = new Color(1f, 0.68f, 0.36f);
        [SerializeField] private float candleIntensity = 1.1f;
        [SerializeField] private float candleRadius = 3f;

        [Header("Window (painting pixels, top-left and bottom-right of the hole)")]
        [SerializeField] private Vector2 windowMin = new Vector2(657f, 290f);
        [SerializeField] private Vector2 windowMax = new Vector2(1362f, 565f);
        [SerializeField] private Color shaftColor = new Color(0.03f, 0.04f, 0.08f);
        [SerializeField] private Color landingColor = new Color(1f, 0.74f, 0.42f);
        [SerializeField] private float idleSpeed = 0.35f;
        [SerializeField] private float rideSpeed = 9f;

        [Header("Passengers (enemies standing on passing landings)")]
        [SerializeField] private Sprite[] passengers = new Sprite[0];
        [SerializeField, Range(0f, 1f)] private float passengerChance = 1f;
        [SerializeField] private float passengerHeight = 0.6f;

        private sealed class Candle
        {
            public Light2D Light;
            public SpriteRenderer Halo, Core;
            public Vector2 At;
            public float Seed, NextEmber;
        }

        private sealed class Landing
        {
            public Transform Root;
            public SpriteRenderer Bar;
            public List<SpriteRenderer> Riders;
            public List<float> RiderY;
            public List<Vector3> RiderScale;
            public List<SpriteRenderer[]> Ghosts;
            public float Seed;
        }

        private readonly List<Candle> _candles = new List<Candle>();
        private readonly List<Landing> _landings = new List<Landing>();
        private readonly List<SpriteRenderer> _streaks = new List<SpriteRenderer>();
        private const int GhostCount = 3;
        private AudioSource _wind;
        private Transform _root, _cableA, _cableB;
        private Light2D _windowLight;
        private Rect _window;
        private float _speed, _rideUntil, _rideStart, _nextLanding;
        private int _layer, _order;

        // Departure (the transition into a floor).
        private Camera _camera;
        private Vector3 _cameraRest;
        private float _orthoRest, _departEnd;
        private bool _departing;

        /// <summary>True while the departure plays (hub hints keep quiet).</summary>
        public static bool Departing { get; private set; }
        private Image _flood;
        private const float DepartTail = 0.4f; // the hub waits this long after the ride before loading

        private void OnEnable() => ElevatorHubController.RideStarted += OnRide;
        private void OnDisable()
        {
            ElevatorHubController.RideStarted -= OnRide;
            Departing = false;
        }

        private void OnRide(float seconds)
        {
            _rideStart = Time.time;
            _rideUntil = Time.time + seconds;
            _departEnd = _rideUntil + DepartTail;
            _departing = true;
            Departing = true;
            _nextLanding = Time.time; // the next landing comes right away, not at the idle pace
            _camera = Camera.main;
            if (_camera != null)
            {
                _cameraRest = _camera.transform.position;
                _orthoRest = _camera.orthographicSize;
            }
            EnsureFlood();
        }

        private void EnsureFlood()
        {
            if (_flood != null) return;
            var go = new GameObject("Kalkış_Işığı");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000; // over the hub UI, under the game cursor
            var img = new GameObject("Işık", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            img.color = FxKit.Alpha(FxKit.Cream, 0f);
            _flood = img;
        }

        /// <summary>Speed, push-in and light flood for the departure; undone if no floor loads.</summary>
        private void UpdateDeparture()
        {
            if (!_departing) return;
            float t = Time.time;
            float total = Mathf.Max(0.1f, _departEnd - _rideStart);
            float k = Mathf.Clamp01((t - _rideStart) / total);
            float e = k * k * k; // eases in: slow start, rushing end

            if (_camera != null)
            {
                Vector3 to = new Vector3(_window.center.x, _window.center.y, _cameraRest.z);
                _camera.transform.position = Vector3.Lerp(_cameraRest, to, e * 0.7f);
                _camera.orthographicSize = _orthoRest * (1f - 0.42f * e);
            }
            if (_flood != null) _flood.color = FxKit.Alpha(Color.Lerp(FxKit.Cream, Color.white, k), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, k)));
            if (_windowLight != null) _windowLight.intensity = Mathf.Max(_windowLight.intensity, 0.4f + 3f * e);

            // Nothing loaded us away (hub opened without Bootstrap): put everything back.
            if (t > _departEnd + 1.2f)
            {
                _departing = false;
                Departing = false;
                if (_camera != null) { _camera.transform.position = _cameraRest; _camera.orthographicSize = _orthoRest; }
                if (_flood != null)
                    DOTween.To(() => _flood.color.a, a => _flood.color = FxKit.Alpha(_flood.color, a), 0f, 0.4f).SetLink(_flood.gameObject);
            }
        }

        private Vector2 World(Vector2 px)
        {
            Sprite s = cabin.sprite;
            Vector2 local = new Vector2((px.x - s.pivot.x) / s.pixelsPerUnit, (s.rect.height - px.y - s.pivot.y) / s.pixelsPerUnit);
            return cabin.transform.TransformPoint(local);
        }

        private void Start()
        {
            if (cabin == null) { enabled = false; return; }
            _root = new GameObject("Kabin_Ambiyans").transform;
            _root.SetParent(cabin.transform, true);
            _layer = cabin.sortingLayerID;
            _order = cabin.sortingOrder;

            foreach (Vector2 px in candles) _candles.Add(MakeCandle(World(px)));
            BuildShaft();
            _speed = idleSpeed;
            // One crowd already in view when the hub opens.
            SpawnLanding();
            Landing first = _landings[_landings.Count - 1];
            first.Root.position = new Vector3(first.Root.position.x, _window.center.y - _window.height * 0.25f, 0f);
            _nextLanding = Time.time + 2f;
        }

        // ------------------------------------------------------------------ candles

        private SpriteRenderer Glow(string name, Sprite sprite, Vector2 at, Color color, float size, int order)
        {
            SpriteRenderer sr = FxKit.Spawn(name, sprite, at, color, _layer, order, size);
            if (glowMaterial != null) sr.sharedMaterial = glowMaterial;
            sr.transform.SetParent(_root, true);
            return sr;
        }

        private Candle MakeCandle(Vector2 at)
        {
            var c = new Candle { At = at, Seed = Random.value * 100f, NextEmber = Time.time + Random.Range(0.5f, 3f) };
            var go = new GameObject("Mum_Işığı");
            go.transform.SetParent(_root, false);
            go.transform.position = at;
            c.Light = go.AddComponent<Light2D>();
            c.Light.lightType = Light2D.LightType.Point;
            c.Light.color = candleColor;
            c.Light.intensity = candleIntensity;
            c.Light.pointLightInnerRadius = 0.15f;
            c.Light.pointLightOuterRadius = candleRadius;
            c.Light.falloffIntensity = 0.75f;
            LightAllLayers(c.Light);

            // Halo just over the painting, flame core over it (both under the characters).
            c.Halo = Glow("Mum_Hale", FxKit.Glow, at, FxKit.Alpha(candleColor, 0.32f), 1.5f, _order + 2);
            c.Core = Glow("Mum_Alev", FxKit.Disc, at, FxKit.Alpha(FxKit.Cream, 0.85f), 0.16f, _order + 3);
            return c;
        }

        private static FieldInfo _layersField;

        /// <summary>A light made in code lights no sorting layer until told to: light them all.</summary>
        private static void LightAllLayers(Light2D light)
        {
            if (_layersField == null)
                _layersField = typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.NonPublic | BindingFlags.Instance);
            if (_layersField == null) return;
            SortingLayer[] layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++) ids[i] = layers[i].id;
            _layersField.SetValue(light, ids);
        }

        private void UpdateCandles()
        {
            float t = Time.time;
            foreach (Candle c in _candles)
            {
                // Two noise speeds: slow breathing plus quick flutter, now and then a gutter.
                float slow = Mathf.PerlinNoise(c.Seed, t * 0.9f);
                float fast = Mathf.PerlinNoise(c.Seed + 7.3f, t * 7f);
                float f = Mathf.Clamp01(0.55f + (slow - 0.5f) * 0.6f + (fast - 0.5f) * 0.45f);
                c.Light.intensity = candleIntensity * Mathf.Lerp(0.7f, 1.15f, f);
                c.Light.pointLightOuterRadius = candleRadius * Mathf.Lerp(0.92f, 1.05f, f);
                c.Halo.color = FxKit.Alpha(candleColor, Mathf.Lerp(0.22f, 0.38f, f));
                c.Halo.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1.6f, slow);
                float sway = (Mathf.PerlinNoise(c.Seed + 3.1f, t * 2.2f) - 0.5f) * 0.03f;
                c.Core.transform.position = c.At + new Vector2(sway, 0f);
                c.Core.transform.localScale = new Vector3(0.15f, Mathf.Lerp(0.17f, 0.24f, fast), 1f);

                if (t >= c.NextEmber)
                {
                    c.NextEmber = t + Random.Range(1.5f, 4f);
                    FxKit.Twinkle(c.At + new Vector2(Random.Range(-0.05f, 0.05f), 0.08f), FxKit.Gold, Random.Range(0.06f, 0.1f),
                        _layer, _order + 4, new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(0.25f, 0.45f)));
                }
            }
        }

        // ------------------------------------------------------------------ shaft

        private void BuildShaft()
        {
            Vector2 a = World(windowMin), b = World(windowMax);
            _window = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            Vector2 centre = _window.center;

            // Depth: dark back wall, lighter towards the middle like light falling down the shaft.
            SpriteRenderer back = Glow("Kuyu_Fon", FxKit.Square, centre, shaftColor, 1f, _order - 9);
            back.transform.localScale = new Vector3(_window.width + 0.4f, _window.height + 0.4f, 1f);
            SpriteRenderer depth = Glow("Kuyu_Derinlik", FxKit.Glow, centre, new Color(0.25f, 0.35f, 0.6f, 0.35f), 1f, _order - 8);
            depth.transform.localScale = new Vector3(_window.width * 1.2f, _window.height * 1.6f, 1f);

            // Speed lines: thin pale streaks rushing down the shaft, invisible while waiting.
            for (int i = 0; i < 26; i++)
            {
                SpriteRenderer st = Glow("Kuyu_Hız_Çizgisi", FxKit.Square, centre, new Color(0.8f, 0.85f, 1f, 0f), 1f, _order - 4);
                st.transform.position = new Vector3(Random.Range(_window.xMin, _window.xMax), Random.Range(_window.yMin, _window.yMax), 0f);
                st.transform.localScale = new Vector3(Random.Range(0.008f, 0.022f), 0.4f, 1f);
                st.enabled = false;
                _streaks.Add(st);
            }

            _cableA = Cable(centre.x - _window.width * 0.18f);
            _cableB = Cable(centre.x + _window.width * 0.14f);

            var lightGo = new GameObject("Kuyu_Işığı");
            lightGo.transform.SetParent(_root, false);
            lightGo.transform.position = centre;
            _windowLight = lightGo.AddComponent<Light2D>();
            _windowLight.lightType = Light2D.LightType.Point;
            _windowLight.color = landingColor;
            _windowLight.intensity = 0f;
            _windowLight.pointLightInnerRadius = 0.5f;
            _windowLight.pointLightOuterRadius = 4.5f;
            _windowLight.falloffIntensity = 0.8f;
            LightAllLayers(_windowLight);
        }

        private Transform Cable(float x)
        {
            SpriteRenderer sr = Glow("Kuyu_Halat", FxKit.Square, new Vector2(x, _window.center.y), new Color(0.12f, 0.12f, 0.17f, 1f), 1f, _order - 3);
            sr.transform.localScale = new Vector3(0.035f, _window.height + 0.5f, 1f);
            return sr.transform;
        }

        private void SpawnLanding()
        {
            var l = new Landing { Root = new GameObject("Kat_Işığı").transform };
            l.Root.SetParent(_root, false);
            // Going up: landings appear at the top of the window and slide down past it.
            l.Root.position = new Vector3(_window.center.x, _window.yMax + 0.5f, 0f);
            l.Bar = Glow("Kat_Şerit", FxKit.Square, l.Root.position, FxKit.Alpha(FxKit.Lighten(landingColor, 0.2f), 0.9f), 1f, _order - 5);
            l.Bar.transform.SetParent(l.Root, true);
            l.Bar.transform.localScale = new Vector3(_window.width * Random.Range(0.35f, 0.6f), 0.07f, 1f);
            l.Bar.transform.localPosition = new Vector3(Random.Range(-0.12f, 0.12f) * _window.width, 0f, 0f);
            l.Bar.enabled = false; // only marks where they stand: the floor itself is the soft light under them
            l.Seed = Random.value * 10f;

            // The floor's crowd: one or two enemies standing on the landing, warm light from below.
            l.Riders = new List<SpriteRenderer>();
            l.RiderY = new List<float>();
            l.RiderScale = new List<Vector3>();
            l.Ghosts = new List<SpriteRenderer[]>();
            if (passengers != null && passengers.Length > 0 && Random.value < passengerChance)
            {
                // A small crowd: two to four, spread along the landing, no two alike when possible.
                // At full speed fewer per landing, so the rush reads as figures, not a smear.
                int count = _speed > rideSpeed ? Random.Range(1, 3) : Random.Range(2, 5);
                float barX = l.Bar.transform.localPosition.x, half = _window.width * 0.4f;
                int first = Random.Range(0, passengers.Length);
                for (int i = 0; i < count; i++)
                {
                    Sprite sprite = passengers[(first + i) % passengers.Length];
                    if (sprite == null) continue;
                    float slot = count == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (count - 1f));
                    float x = barX + (slot + Random.Range(-0.12f, 0.12f)) * half;
                    SpriteRenderer sr = Glow("Kat_Düşman", sprite, l.Root.position, new Color(0.62f, 0.45f, 0.42f, 1f), 1f, _order - 6);
                    sr.transform.SetParent(l.Root, true);
                    float scale = passengerHeight / Mathf.Max(0.01f, sprite.bounds.size.y);
                    sr.transform.localScale = new Vector3(Random.value < 0.5f ? -scale : scale, scale, 1f);
                    // Pivot-independent: stand the sprite's feet on the bar.
                    float feet = sprite.bounds.min.y * scale;
                    sr.transform.localPosition = new Vector3(x, 0.035f - feet, 0f);
                    l.Riders.Add(sr);
                    l.RiderY.Add(sr.transform.localPosition.y);
                    l.RiderScale.Add(sr.transform.localScale);
                    // Afterimages trailing above the figure, shown only at speed.
                    var ghosts = new SpriteRenderer[GhostCount];
                    for (int g = 0; g < GhostCount; g++)
                    {
                        SpriteRenderer gh = Glow("Kat_Düşman_İz", sprite, l.Root.position, new Color(1f, 1f, 1f, 0f), 1f, _order - 7);
                        gh.transform.SetParent(sr.transform, false);
                        gh.transform.localPosition = Vector3.zero;
                        gh.transform.localScale = Vector3.one;
                        gh.enabled = false;
                        ghosts[g] = gh;
                    }
                    l.Ghosts.Add(ghosts);
                }
            }
            _landings.Add(l);
        }

        private void UpdateShaft()
        {
            float t = Time.time;
            bool riding = t < _rideUntil;
            // Ride: speed up for a moment, hold, ease out to the stop.
            float target = idleSpeed;
            if (_departing)
            {
                float k = Mathf.Clamp01((t - _rideStart) / Mathf.Max(0.1f, _departEnd - _rideStart));
                target = Mathf.Lerp(idleSpeed, rideSpeed * 1.6f, k * k);
                riding = true;
            }
            _speed = Mathf.MoveTowards(_speed, target, Time.deltaTime * rideSpeed * 2f);

            float floorGap = _window.height * 1.15f; // a landing every few seconds while waiting
            _nextLanding = Mathf.Min(_nextLanding, t + floorGap / Mathf.Max(0.05f, _speed)); // catch up when speeding up
            if (t >= _nextLanding)
            {
                SpawnLanding();
                // One landing per floor-height of travel, so faster = more often.
                _nextLanding = t + Mathf.Max(0.08f, floorGap / Mathf.Max(0.05f, _speed));
            }

            float lit = 0f;
            // 0 while waiting, 1 at full departure speed.
            float fast = Mathf.Clamp01((_speed - idleSpeed * 2f) / rideSpeed);
            UpdateStreaks(fast);
            UpdateWind(fast);
            for (int i = _landings.Count - 1; i >= 0; i--)
            {
                Landing l = _landings[i];
                l.Root.position += Vector3.down * (_speed * Time.deltaTime);
                float y = l.Root.position.y;
                float inside = 1f - Mathf.Clamp01(Mathf.Abs(y - _window.center.y) / (_window.height * 0.5f + 0.6f));
                // Riders shuffle a little; brightest when their landing is level with the window.
                for (int r = 0; r < l.Riders.Count; r++)
                {
                    SpriteRenderer sr = l.Riders[r];
                    Vector3 lp = sr.transform.localPosition;
                    float hop = Mathf.Abs(Mathf.Sin((t + l.Seed + r) * 3f)) * 0.025f;
                    sr.transform.localPosition = new Vector3(lp.x, l.RiderY[r] + hop * (1f - fast), 0f);
                    // Motion blur: stretched along the travel, a touch thinner.
                    Vector3 bs = l.RiderScale[r];
                    sr.transform.localScale = new Vector3(bs.x * (1f - 0.18f * fast), bs.y * (1f + 0.55f * fast), 1f);
                    Color body = Color.Lerp(new Color(0.3f, 0.25f, 0.3f, 1f), new Color(0.85f, 0.68f, 0.6f, 1f), inside);
                    sr.color = body;
                    SpriteRenderer[] ghosts = l.Ghosts[r];
                    for (int g = 0; g < ghosts.Length; g++)
                    {
                        SpriteRenderer gh = ghosts[g];
                        bool on = fast > 0.05f;
                        if (gh.enabled != on) gh.enabled = on;
                        if (!on) continue;
                        // Trail upward (they fall past us), each copy further and fainter.
                        float step = (g + 1) * 0.16f * fast / Mathf.Max(0.01f, Mathf.Abs(bs.y));
                        gh.transform.localPosition = new Vector3(0f, step, 0f);
                        gh.color = FxKit.Alpha(body, 0.42f * fast / (g + 1.4f));
                    }
                }
                lit = Mathf.Max(lit, inside);
                if (y < _window.yMin - 1.2f)
                {
                    Destroy(l.Root.gameObject);
                    _landings.RemoveAt(i);
                }
            }
            // The passing floors no longer light the cabin; only the departure flood does.
            if (!_departing) _windowLight.intensity = Mathf.Lerp(_windowLight.intensity, 0f, 1f - Mathf.Exp(-Time.deltaTime * 10f));

            // Cables sway a little (more during a ride).
            float swing = riding ? 0.04f : 0.012f;
            _cableA.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.8f) * swing * 20f);
            _cableB.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.67f + 1.3f) * swing * 20f);
        }

        /// <summary>Air rushing past the cabin: silent while waiting, rising in pitch and volume with the speed.</summary>
        private void UpdateWind(float fast)
        {
            if (_wind == null)
            {
                if (fast <= 0.01f) return;
                _wind = gameObject.AddComponent<AudioSource>();
                _wind.clip = WindClip();
                _wind.loop = true;
                _wind.playOnAwake = false;
                _wind.spatialBlend = 0f;
                _wind.volume = 0f;
            }
            float target = Mathf.SmoothStep(0f, 1f, fast) * 0.55f * GameSettings.SfxVolume;
            _wind.volume = Mathf.MoveTowards(_wind.volume, target, Time.deltaTime * 1.5f);
            _wind.pitch = Mathf.Lerp(0.6f, 1.35f, fast);
            if (_wind.volume > 0.001f) { if (!_wind.isPlaying) _wind.Play(); }
            else if (_wind.isPlaying) _wind.Stop();
        }

        private static AudioClip _windClip;

        /// <summary>Two seconds of soft rushing noise (low-passed, slowly swelling), seamless when looped.</summary>
        private static AudioClip WindClip()
        {
            if (_windClip != null) return _windClip;
            const int rate = 22050, len = rate * 2, fade = rate / 4;
            var data = new float[len + fade];
            var rng = new System.Random(7);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float t = i / (float)rate;
                // Cut-off sways so the rush breathes instead of hissing flat.
                float k = 0.06f + 0.05f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * 1.5f));
                lp += (n - lp) * k;
                lp2 += (lp - lp2) * k;
                data[i] = lp2 * 3.2f;
            }
            // Crossfade the tail into the head for a seamless loop.
            var clip = new float[len];
            for (int i = 0; i < len; i++) clip[i] = data[i];
            for (int i = 0; i < fade; i++)
            {
                float w = i / (float)fade;
                clip[i] = data[i] * w + data[len + i] * (1f - w);
            }
            _windClip = AudioClip.Create("Kuyu_Rüzgarı", len, 1, rate, false);
            _windClip.SetData(clip, 0);
            return _windClip;
        }

        private void UpdateStreaks(float fast)
        {
            for (int i = 0; i < _streaks.Count; i++)
            {
                SpriteRenderer st = _streaks[i];
                // More lines join in as the speed builds.
                bool on = fast > (i / (float)_streaks.Count) * 0.85f + 0.03f;
                if (st.enabled != on) st.enabled = on;
                if (!on) continue;
                Transform tr = st.transform;
                float len = Mathf.Lerp(0.3f, 2.4f, fast) * (0.6f + (i % 5) * 0.12f);
                tr.localScale = new Vector3(tr.localScale.x, len, 1f);
                Vector3 p = tr.position + Vector3.down * (_speed * (1.1f + (i % 3) * 0.25f) * Time.deltaTime);
                if (p.y < _window.yMin - len * 0.5f)
                    p = new Vector3(Random.Range(_window.xMin, _window.xMax), _window.yMax + len * 0.5f + Random.Range(0f, 1.5f), 0f);
                tr.position = p;
                st.color = new Color(0.8f, 0.85f, 1f, Mathf.Lerp(0.05f, 0.28f, fast) * (0.5f + (i % 4) * 0.17f));
            }
        }

        private void Update()
        {
            if (_root == null) return;
            UpdateCandles();
            UpdateShaft();
            UpdateDeparture();
        }
    }
}
