using System.Collections.Generic;
using Elevator.Core.Feel;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Elevator.Menu
{
    /// <summary>
    /// Main menu backdrop: the hotel tower on its stormy night (Intro_1), alive. A slow upward
    /// Ken Burns drift, mouse parallax, two layers of slanted rain, drifting fog, lightning
    /// that lights the tower, and a vignette that keeps the plate in front readable.
    /// Sits on a parent of the backdrop sprite; builds its effects at start.
    /// </summary>
    public sealed class MenuStormBackdrop : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backdrop;
        [SerializeField] private Color tint = new Color(0.9f, 0.97f, 0.93f);
        [SerializeField] private float zoomFrom = 1.04f, zoomTo = 1.12f, zoomCycle = 44f;
        [SerializeField] private Vector2 parallax = new Vector2(0.28f, 0.18f);
        [SerializeField] private int rainDrops = 140;
        [SerializeField] private Vector2 lightningEvery = new Vector2(6f, 13f);

        private sealed class Drop { public Transform T; public float Speed; public bool Near; }

        private readonly List<Drop> _drops = new List<Drop>();
        private readonly List<SpriteRenderer> _fog = new List<SpriteRenderer>();
        private SpriteRenderer _flash;
        private Vector3 _basePos;
        private Vector2 _par;
        private float _nextBolt, _boltT = -1f;
        private Camera _cam;
        private int _layer, _order;

        private void Start()
        {
            _cam = Camera.main;
            _basePos = transform.position;
            if (backdrop == null) backdrop = GetComponentInChildren<SpriteRenderer>();
            if (backdrop == null) return;
            _layer = backdrop.sortingLayerID;
            _order = backdrop.sortingOrder;
            backdrop.color = tint;
            BuildFog();
            BuildRain();
            BuildVignette();
            _flash = Overlay("Şimşek", FxKit.Square, new Color(0.85f, 0.95f, 1f, 0f), _order + 40);
            _nextBolt = Time.unscaledTime + Random.Range(2.5f, 5f);
        }

        // ------------------------------------------------------------------ build

        private float ViewH => _cam != null ? _cam.orthographicSize * 2f : 10f;
        private float ViewW => ViewH * (_cam != null ? _cam.aspect : 16f / 9f);
        private Vector3 Center => _cam != null ? new Vector3(_cam.transform.position.x, _cam.transform.position.y, 0f) : Vector3.zero;

        private SpriteRenderer Overlay(string name, Sprite sprite, Color color, int order)
        {
            SpriteRenderer sr = FxKit.Spawn(name, sprite, Center, color, _layer, order);
            sr.transform.SetParent(transform.parent, true);
            Vector2 s = sprite.bounds.size;
            sr.transform.localScale = new Vector3(ViewW * 1.2f / s.x, ViewH * 1.2f / s.y, 1f);
            return sr;
        }

        private void BuildVignette()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(u * u * 0.8f + v * v);
                float a = Mathf.Lerp(0.05f, 0.5f, Mathf.SmoothStep(0.35f, 1.25f, d));
                px[y * n + x] = new Color32(5, 8, 7, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            Overlay("Karartma", s, Color.white, _order + 30);
        }

        private void BuildFog()
        {
            for (int i = 0; i < 4; i++)
            {
                SpriteRenderer f = FxKit.Spawn("Sis", FxKit.Glow, Center, new Color(0.62f, 0.75f, 0.7f, 0.045f), _layer, _order + 5);
                f.transform.SetParent(transform.parent, true);
                float w = ViewW * Random.Range(0.7f, 1.1f);
                f.transform.localScale = new Vector3(w, w * 0.32f, 1f);
                f.transform.position = Center + new Vector3(Random.Range(-ViewW, ViewW) * 0.5f, -ViewH * Random.Range(0.15f, 0.42f), 0f);
                _fog.Add(f);
            }
        }

        private void BuildRain()
        {
            for (int i = 0; i < rainDrops; i++)
            {
                bool near = i % 3 == 0;
                SpriteRenderer r = FxKit.Spawn("Yağmur", FxKit.Square, Center,
                    new Color(0.75f, 0.85f, 0.9f, near ? 0.32f : 0.16f), _layer, _order + (near ? 25 : 10));
                r.transform.SetParent(transform.parent, true);
                float len = near ? Random.Range(0.55f, 0.85f) : Random.Range(0.3f, 0.5f);
                r.transform.localScale = new Vector3(near ? 0.028f : 0.016f, len, 1f);
                r.transform.rotation = Quaternion.Euler(0f, 0f, 14f);
                r.transform.position = Center + new Vector3(Random.Range(-0.6f, 0.6f) * ViewW, Random.Range(-0.6f, 0.6f) * ViewH, 0f);
                _drops.Add(new Drop { T = r.transform, Speed = near ? Random.Range(17f, 22f) : Random.Range(10f, 13f), Near = near });
            }
        }

        // ------------------------------------------------------------------ run

        private void Update()
        {
            if (backdrop == null) return;
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;

            // Slow upward look at the tower.
            float k = 0.5f - 0.5f * Mathf.Cos(t / zoomCycle * Mathf.PI * 2f);
            float zoom = Mathf.Lerp(zoomFrom, zoomTo, k);
            transform.localScale = Vector3.one * zoom;

            Vector2 m = Vector2.zero;
            if (Mouse.current != null && Screen.width > 0)
            {
                Vector2 mp = Mouse.current.position.ReadValue();
                m = new Vector2(mp.x / Screen.width * 2f - 1f, mp.y / Screen.height * 2f - 1f);
                m = Vector2.ClampMagnitude(m, 1f);
            }
            _par = Vector2.Lerp(_par, -m, 1f - Mathf.Exp(-3.5f * dt));
            transform.position = _basePos + new Vector3(_par.x * parallax.x, _par.y * parallax.y + Mathf.Lerp(0.18f, -0.26f, k), 0f);

            // Rain falls on a slant and wraps round the view.
            Vector3 c = Center;
            Vector3 fall = Quaternion.Euler(0f, 0f, 14f) * Vector3.down;
            float hw = ViewW * 0.6f, hh = ViewH * 0.6f;
            foreach (Drop d in _drops)
            {
                Vector3 p = d.T.position + fall * d.Speed * dt;
                if (p.y < c.y - hh) { p.y += hh * 2f; p.x = c.x + Random.Range(-hw, hw); }
                if (p.x < c.x - hw) p.x += hw * 2f;
                d.T.position = p;
            }

            for (int i = 0; i < _fog.Count; i++)
            {
                Transform f = _fog[i].transform;
                Vector3 p = f.position + Vector3.right * (0.18f + 0.07f * i) * dt * (i % 2 == 0 ? 1f : -1f);
                float lim = ViewW * 0.9f;
                if (p.x > c.x + lim) p.x -= lim * 2f;
                if (p.x < c.x - lim) p.x += lim * 2f;
                f.position = p;
            }

            Lightning(t);
        }

        private void Lightning(float t)
        {
            if (_boltT < 0f && t >= _nextBolt)
            {
                _boltT = 0f;
                _nextBolt = t + Random.Range(lightningEvery.x, lightningEvery.y);
            }
            if (_boltT < 0f) { backdrop.color = tint; return; }

            _boltT += Time.unscaledDeltaTime;
            // Two quick strikes, then a fading afterglow on the tower.
            float a = _boltT < 0.07f ? 1f : _boltT < 0.14f ? 0.15f : _boltT < 0.22f ? 0.8f : Mathf.Max(0f, 1f - (_boltT - 0.22f) / 0.6f) * 0.5f;
            _flash.color = new Color(0.85f, 0.95f, 1f, a * 0.32f);
            backdrop.color = Color.Lerp(tint, new Color(1.25f, 1.3f, 1.35f), a * 0.7f);
            if (_boltT > 0.85f) { _boltT = -1f; _flash.color = new Color(1f, 1f, 1f, 0f); }
        }
    }
}
