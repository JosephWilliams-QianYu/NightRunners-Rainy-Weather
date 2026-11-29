using System;
using UnityEngine;

namespace Ronin.Rain
{
    internal sealed class LensRain
    {
        private const int MaxDrops = 16;

        private readonly float[] _x = new float[MaxDrops];
        private readonly float[] _y = new float[MaxDrops];
        private readonly float[] _r = new float[MaxDrops];
        private readonly float[] _fall = new float[MaxDrops];
        private readonly float[] _drift = new float[MaxDrops];
        private readonly float[] _life = new float[MaxDrops];
        private readonly float[] _maxLife = new float[MaxDrops];
        private readonly float[] _alpha = new float[MaxDrops];

        private Texture2D _tex;
        private bool _built;
        private float _spawnAcc;
        private float _speed;
        private float _intensity;
        private float _fade;
        private readonly System.Random _rnd = new System.Random(2024);

        private float Rnd(float a, float b) { return a + (float)_rnd.NextDouble() * (b - a); }

        private bool _fp;

        private void Spawn(int i, bool initial)
        {
            if (_fp)
            {
                _x[i] = Rnd(0.06f, 0.94f);
                _r[i] = Rnd(0.0030f, 0.0070f);
                _fall[i] = Rnd(0.010f, 0.026f);
                _maxLife[i] = Rnd(1.4f, 3.0f);
                _y[i] = initial ? Rnd(0.30f, 0.98f) : Rnd(0.45f, 0.95f);
                _drift[i] = Rnd(-0.004f, 0.004f);
                _life[i] = initial ? Rnd(0f, _maxLife[i]) : 0f;
                _alpha[i] = 1f;
                return;
            }
            bool side = _rnd.NextDouble() < 0.55;
            if (side)
            {
                _x[i] = _rnd.NextDouble() < 0.5 ? Rnd(0.02f, 0.28f) : Rnd(0.72f, 0.98f);
                _r[i] = Rnd(0.005f, 0.010f);
                _fall[i] = Rnd(0.020f, 0.045f);
                _maxLife[i] = Rnd(3.0f, 7.0f);
            }
            else
            {
                for (int t = 0; t < 8; t++)
                {
                    _x[i] = Rnd(0.02f, 0.98f);
                    if (_x[i] < 0.28f || _x[i] > 0.72f) break;
                }
                _r[i] = Rnd(0.0025f, 0.006f);
                _fall[i] = Rnd(0.006f, 0.018f);
                _maxLife[i] = Rnd(1.5f, 3.5f);
            }
            _y[i] = initial ? Rnd(0.10f, 0.95f) : Rnd(0.15f, 0.85f);
            _drift[i] = Rnd(-0.006f, 0.006f);
            _life[i] = initial ? Rnd(0f, _maxLife[i]) : 0f;
            _alpha[i] = 1f;
        }

        internal void Ensure()
        {
            if (_built) return;
            try
            {
                _tex = Procedural.DropSprite(64);
                for (int i = 0; i < MaxDrops; i++) Spawn(i, true);
                _built = true;
                Plugin.L.LogInfo("lens rain ready (gui, max=16)");
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("lens rain init failed: " + e.Message);
            }
        }

        internal void Update(float speedKmh, float intensity, float fade, bool firstPerson)
        {
            if (!_built) Ensure();
            if (!_built) return;

            _speed = Mathf.Clamp01(speedKmh / 140f);
            _intensity = Mathf.Clamp01(intensity);
            _fp = firstPerson;
            _fade = firstPerson ? 0f : Mathf.Clamp01(fade);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt <= 0f) return;

            bool on = _fade > 0.05f && _intensity > 0.05f;
            if (!on) return;

            int spawnRate = Mathf.RoundToInt((0.5f + 2.0f * _intensity + 7.0f * _speed) * (_fp ? 0.55f : 1f));
            _spawnAcc += spawnRate * dt;
            while (_spawnAcc >= 1f)
            {
                _spawnAcc -= 1f;
                int slot = OldestSlot();
                if (slot >= 0) Spawn(slot, false);
            }

            float gravity = _fp ? 0.014f : 0.026f;
            float upFlow = _fp ? 0f : _speed * 0.052f;
            float net = gravity - upFlow;

            for (int i = 0; i < MaxDrops; i++)
            {
                _life[i] += dt;
                if (_life[i] >= _maxLife[i]) { Spawn(i, false); continue; }

                float age = _life[i] / Mathf.Max(0.01f, _maxLife[i]);
                float a = Mathf.Sin(Mathf.Clamp01(age) * Mathf.PI);
                _alpha[i] = Mathf.Pow(Mathf.Clamp01(a), 0.6f);

                _y[i] += (net + _fall[i] * 0.25f * Mathf.Sign(net)) * dt * 3.0f;
                if (_y[i] < -0.1f || _y[i] > 1.1f) { Spawn(i, false); continue; }
                _x[i] += (_drift[i] - _speed * 0.02f) * dt;
                if (_x[i] < -0.05f) _x[i] += 1.1f;
                if (_x[i] > 1.05f) _x[i] -= 1.1f;
            }
        }

        private int OldestSlot()
        {
            int best = -1;
            float bestAge = -1f;
            for (int i = 0; i < MaxDrops; i++)
            {
                float age = _life[i] / Mathf.Max(0.01f, _maxLife[i]);
                if (age > bestAge) { bestAge = age; best = i; }
            }
            return best;
        }

        internal void DrawGui()
        {
            if (!_built) return;
            try
            {
                if (_tex == null) _tex = Procedural.DropSprite(64);
                if (_tex == null) return;
            }
            catch { return; }
            if (_fade <= 0.05f || _intensity <= 0.05f) return;
            float sw = Screen.width;
            float sh = Screen.height;
            for (int i = 0; i < MaxDrops; i++)
            {
                float a = _alpha[i] * (0.16f + 0.22f * _intensity) * _fade;
                if (a <= 0.01f) continue;
                float s = _r[i] * sh * 2.8f;
                bool sliding = _fall[i] > 0.018f;
                float w = sliding ? s * 0.88f : s;
                float h = sliding ? s * 1.45f : s;
                float cx = _x[i] * sw;
                float cy = _y[i] * sh;
                var rect = new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(rect, _tex, ScaleMode.StretchToFill, true);
            }
            GUI.color = Color.white;
        }

        internal void Stop()
        {
            _fade = 0f;
        }
    }
}
