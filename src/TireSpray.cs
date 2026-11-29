using System;
using UnityEngine;

namespace Ronin.Rain
{
    internal sealed class TireSpray
    {
        // particle puffs (v2.44 style overlay)
        private ParticleSystem _ps;
        private Material _pmat;
        private bool _pbuilt;

        // continuous ground mist strip
        private const int MaxWheels = 6;
        private GameObject _stripGo;
        private Mesh _stripMesh;
        private Material _smat;
        private Vector3[] _sverts;
        private Vector2[] _suvs;
        private Color[] _scols;
        private int[] _stris;
        private bool _sbuilt;

        private Rigidbody _car;
        private WheelCollider[] _wheels;
        private float _nextFind;
        private float _nextEmit;
        private int _layer = -1;
        private readonly System.Random _rnd = new System.Random(31337);

        private void BuildPuffs()
        {
            if (_pbuilt) return;
            try
            {
                var go = new GameObject("RoninTirePuffs");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _ps = go.AddComponent<ParticleSystem>();
                _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.duration = 1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.35f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.40f);
                main.startColor = new Color(0.72f, 0.76f, 0.84f, 0.5f);
                main.gravityModifier = 0.50f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 500;

                var em = _ps.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                var shape = _ps.shape;
                shape.enabled = false;

                var sz = _ps.sizeOverLifetime;
                sz.enabled = true;
                var curve = new AnimationCurve();
                curve.AddKey(0f, 0.9f);
                curve.AddKey(1f, 1.7f);
                sz.size = new ParticleSystem.MinMaxCurve(1f, curve);

                var col = _ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(new Color(0.62f, 0.66f, 0.74f), 0f), new GradientColorKey(new Color(0.62f, 0.66f, 0.74f), 1f) },
                    new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.28f, 0.12f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                _pmat = new Material(shader);
                _pmat.mainTexture = Procedural.Shatter(96);
                _pmat.SetColor("_TintColor", new Color(0.60f, 0.64f, 0.72f, 0.20f));
                _pmat.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var psr = go.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = _pmat;
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;

                _ps.Play();
                _pbuilt = true;
                Plugin.L.LogInfo("tire puffs built");
            }
            catch (Exception e) { Plugin.L.LogWarning("tire puffs build: " + e.Message); }
        }

        private void BuildStrip(Transform parent)
        {
            if (_sbuilt) return;
            try
            {
                _stripMesh = new Mesh();
                _stripMesh.name = "RoninTireStrip";
                _stripMesh.MarkDynamic();
                _sverts = new Vector3[MaxWheels * 4];
                _suvs = new Vector2[MaxWheels * 4];
                _scols = new Color[MaxWheels * 4];
                _stris = new int[MaxWheels * 6];
                for (int i = 0; i < MaxWheels; i++)
                {
                    int v = i * 4, t = i * 6;
                    _stris[t + 0] = v + 0; _stris[t + 1] = v + 1; _stris[t + 2] = v + 2;
                    _stris[t + 3] = v + 0; _stris[t + 4] = v + 2; _stris[t + 5] = v + 3;
                }
                _stripMesh.vertices = _sverts;
                _stripMesh.uv = _suvs;
                _stripMesh.colors = _scols;
                _stripMesh.triangles = _stris;
                _stripMesh.bounds = new Bounds(Vector3.zero, new Vector3(120f, 20f, 120f));

                var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                _smat = new Material(shader);
                _smat.mainTexture = Procedural.Mist(128);
                _smat.SetColor("_TintColor", new Color(0.55f, 0.58f, 0.66f, 0.30f));
                _smat.hideFlags = HideFlags.DontUnloadUnusedAsset;

                _stripGo = new GameObject("RoninTireStrip");
                if (parent != null) _stripGo.transform.SetParent(parent, false);
                var mf = _stripGo.AddComponent<MeshFilter>();
                mf.sharedMesh = _stripMesh;
                var mr = _stripGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _smat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                _stripGo.SetActive(false);

                _sbuilt = true;
                Plugin.L.LogInfo("tire strip built");
            }
            catch (Exception e) { Plugin.L.LogWarning("tire strip build: " + e.Message); }
        }

        private void FindCar(Camera cam)
        {
            try
            {
                if (_car != null && _wheels != null)
                {
                    bool alive = true;
                    try { alive = _car.gameObject.activeInHierarchy; } catch { alive = false; }
                    if (alive) return;
                    _car = null; _wheels = null;
                }
                Vector3 camPos = cam.transform.position;
                var rbs = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Rigidbody>());
                float best = 9999f;
                for (int i = 0; i < rbs.Length; i++)
                {
                    var rb = rbs[i].TryCast<Rigidbody>();
                    if (rb == null) continue;
                    if (!rb.gameObject.activeInHierarchy) continue;
                    float d = (rb.transform.position - camPos).sqrMagnitude;
                    if (d > 2500f) continue;
                    WheelCollider[] wc = null;
                    try { wc = rb.gameObject.GetComponentsInChildren<WheelCollider>(); } catch { }
                    if (wc == null || wc.Length < 2) continue;
                    if (d < best) { best = d; _car = rb; _wheels = wc; }
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("tire find: " + e.Message); }
        }

        internal void Update(Camera cam, float speedKmh, float intensity, float fade, bool openAir, Transform parent, int layer)
        {
            try
            {
                if (!_pbuilt) BuildPuffs();
                if (!_sbuilt) BuildStrip(parent);

                if (Time.time >= _nextFind)
                {
                    _nextFind = Time.time + 2f;
                    FindCar(cam);
                }

                float effSpeed = speedKmh;
                if (_car != null)
                {
                    try { effSpeed = _car.velocity.magnitude * 3.6f; } catch { }
                }
                bool on = fade > 0.05f && openAir && intensity > 0.08f && effSpeed > 8f && _wheels != null && _wheels.Length > 0;
                if (_stripGo != null)
                {
                    if (_stripGo.layer != layer) _stripGo.layer = layer;
                    if (_stripGo.activeSelf != on) _stripGo.SetActive(on);
                }
                if (_ps != null)
                {
                    if (_ps.gameObject.layer != layer) _ps.gameObject.layer = layer;
                    if (!on && _ps.particleCount > 0) _ps.Clear();
                }
                if (!on) return;

                float mps = effSpeed / 3.6f;
                float amount = Mathf.Clamp01(intensity);
                Vector3 fwd = Vector3.forward;
                try
                {
                    fwd = _car.transform.forward;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    fwd.Normalize();
                }
                catch { }
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                // --- puffs overlay (v2.44 style, capped) ---
                if (_ps != null && Time.time >= _nextEmit)
                {
                    _nextEmit = Time.time + 0.008f;
                    for (int w = 0; w < _wheels.Length; w++)
                    {
                        var wc = _wheels[w];
                        if (wc == null) continue;
                        Vector3 pos;
                        Quaternion rot;
                        try { wc.GetWorldPose(out pos, out rot); } catch { continue; }
                        bool grounded = false;
                        try { grounded = wc.isGrounded; } catch { }
                        if (!grounded) continue;

                        float isRear = Vector3.Dot(pos - _car.transform.position, fwd) < 0f ? 1.4f : 0.8f;
                        int drops = Mathf.RoundToInt((0.6f + 1.2f * amount) * isRear);
                        if (drops > 2) drops = 2;
                        if (drops < 1) drops = 1;
                        for (int d = 0; d < drops; d++)
                        {
                            Vector3 vel = -fwd * UnityEngine.Random.Range(0.3f, 0.7f) * Mathf.Clamp01(effSpeed / 110f)
                                + Vector3.up * UnityEngine.Random.Range(0.3f, 0.7f)
                                + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f));
                            float size = UnityEngine.Random.Range(0.18f, 0.40f) * (0.7f + 0.5f * amount);
                            float life = UnityEngine.Random.Range(0.20f, 0.35f);
                            _ps.Emit(pos + Vector3.up * 0.04f, vel, size, life, new Color32(195, 205, 222, 200));
                        }
                    }
                }

                // --- continuous strip ---
                if (_stripMesh == null) return;
                float stripLen = Mathf.Clamp(1.2f + mps * 0.06f, 1.2f, 4.0f);
                float stripHalfW = 0.30f + 0.08f * amount;
                int idx = 0;
                for (int w = 0; w < _wheels.Length && idx < MaxWheels; w++)
                {
                    var wc = _wheels[w];
                    if (wc == null) continue;
                    Vector3 pos;
                    Quaternion rot;
                    try { wc.GetWorldPose(out pos, out rot); } catch { continue; }
                    bool grounded = false;
                    try { grounded = wc.isGrounded; } catch { }
                    if (!grounded) continue;
                    bool rear = Vector3.Dot(pos - _car.transform.position, fwd) < 0f;
                    if (!rear) continue;

                    Vector3 g = pos + Vector3.up * 0.02f;
                    Vector3 tail = g - fwd * stripLen;
                    int v = idx * 4;
                    _sverts[v + 0] = g - right * stripHalfW;
                    _sverts[v + 1] = g + right * stripHalfW;
                    _sverts[v + 2] = tail + right * stripHalfW * 0.6f;
                    _sverts[v + 3] = tail - right * stripHalfW * 0.6f;
                    _suvs[v + 0] = new Vector2(0f, 0f);
                    _suvs[v + 1] = new Vector2(0f, 1f);
                    _suvs[v + 2] = new Vector2(1f, 1f);
                    _suvs[v + 3] = new Vector2(1f, 0f);
                    float nearA = 0.34f * amount;
                    _scols[v + 0] = new Color(1f, 1f, 1f, nearA);
                    _scols[v + 1] = new Color(1f, 1f, 1f, nearA);
                    _scols[v + 2] = new Color(1f, 1f, 1f, 0f);
                    _scols[v + 3] = new Color(1f, 1f, 1f, 0f);
                    idx++;
                }
                for (int w = idx; w < MaxWheels; w++)
                {
                    int v = w * 4;
                    for (int q = 0; q < 4; q++) _scols[v + q] = new Color(1f, 1f, 1f, 0f);
                }
                _stripMesh.vertices = _sverts;
                _stripMesh.uv = _suvs;
                _stripMesh.colors = _scols;
                _stripMesh.bounds = new Bounds(cam.transform.position, new Vector3(60f, 10f, 60f));
            }
            catch (Exception e) { Plugin.L.LogWarning("tire spray: " + e.Message); }
        }
    }
}
