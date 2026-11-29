using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ronin.Rain
{
    internal sealed class CarWet
    {
        internal string Bound = "-";
        internal int PaintMats;
        internal int GlassMats;
        internal int ReflMats;
        internal int SurfCount;

        private sealed class MatState
        {
            public Material mat;
            public string glossProp;
            public float gloss;
            public string metalProp;
            public float metal;
            public string reflProp;
            public float refl;
            public bool glass;
        }

        private readonly List<MatState> _mats = new List<MatState>();
        private readonly List<Renderer> _rends = new List<Renderer>();
        private readonly List<Bounds> _tops = new List<Bounds>();
        private float _nextScan;
        private float _nextEmit;
        private float _nextDiag;
        private bool _bodyWasActive;
        private int _diagTries, _diagHits, _diagInside, _diagEmit;
        private Vector3 _scanPos = new Vector3(9999f, 9999f, 9999f);

        private ParticleSystem _ps;
        private ParticleSystem _gps;
        private Material _gmat;
        private bool _gbuilt;
        private float _nextGlassEmit;
        private sealed class GlassPart { public Transform t; public Bounds local; public int id; }
        private readonly List<GlassPart> _glass = new List<GlassPart>();
        private Material _psMat;
        private bool _built;

        private Transform _carT;
        private Rigidbody _carRB;
        private readonly List<int> _carRBIds = new List<int>();
        private Vector3 _carCentre;
        private Vector3 _carSize;
        private readonly System.Random _rnd = new System.Random(4242);

        private static bool IsOnCar(Renderer r)
        {
            try
            {
                var t = r.transform;
                for (int i = 0; i < 6 && t != null; i++)
                {
                    var go = t.gameObject;
                    if (go == null) return false;
                    try { if (go.GetComponent<Rigidbody>() != null) return true; } catch { }
                    t = t.parent;
                }
            }
            catch { }
            return false;
        }

        private void BuildSpray(Transform parent)
        {
            if (_built) return;
            try
            {
                var go = new GameObject("RoninCarSpray");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _ps = go.AddComponent<ParticleSystem>();
                _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = _ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.duration = 1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.030f);
                main.startColor = new Color(0.78f, 0.82f, 0.90f, 0.55f);
                main.gravityModifier = 1.35f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 480;

                var em = _ps.emission;
                em.enabled = true;
                em.rateOverTime = 0f;

                var shape = _ps.shape;
                shape.enabled = false;

                var sz = _ps.sizeOverLifetime;
                sz.enabled = true;
                var curve = new AnimationCurve();
                curve.AddKey(0f, 1.0f);
                curve.AddKey(0.45f, 0.7f);
                curve.AddKey(1f, 0.15f);
                sz.size = new ParticleSystem.MinMaxCurve(1f, curve);

                var col = _ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(new Color(0.76f, 0.80f, 0.88f), 0f), new GradientColorKey(new Color(0.76f, 0.80f, 0.88f), 1f) },
                    new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.10f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(grad);

                var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                _psMat = new Material(shader);
                _psMat.mainTexture = Procedural.Shatter(96);
                _psMat.SetColor("_TintColor", new Color(0.70f, 0.74f, 0.82f, 0.38f));
                _psMat.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var psr = go.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = _psMat;
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;

                _ps.Play();
                _built = true;
                Plugin.L.LogInfo("car spray built");
            }
            catch (Exception e) { Plugin.L.LogWarning("car spray build: " + e.Message); }
        }

        private void RefreshBounds()
        {
            _tops.Clear();
            Vector3 min = new Vector3(9999f, 9999f, 9999f);
            Vector3 max = new Vector3(-9999f, -9999f, -9999f);
            int n = 0;
            for (int i = 0; i < _rends.Count; i++)
            {
                var r = _rends[i];
                if (r == null) continue;
                Bounds b;
                try
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    b = r.bounds;
                }
                catch { continue; }
                min = Vector3.Min(min, b.min);
                max = Vector3.Max(max, b.max);
                n++;
            }
            SurfCount = 0;
            if (n > 0)
            {
                _carCentre = (min + max) * 0.5f;
                _carSize = max - min;
                Bound = "(" + _carSize.x.ToString("0.0") + "," + _carSize.y.ToString("0.0") + "," + _carSize.z.ToString("0.0") + ")";
            }
            else
            {
                _carSize = Vector3.zero;
                Bound = "-";
            }
            for (int i = 0; i < _rends.Count; i++)
            {
                var r = _rends[i];
                if (r == null) continue;
                Bounds b;
                try
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    b = r.bounds;
                }
                catch { continue; }
                if (b.size.x < 0.20f || b.size.z < 0.20f) continue;
                if (b.size.y > 3.5f) continue;
                if (_tops.Count < 160) _tops.Add(b);
            }
            SurfCount = _tops.Count;
        }

        private void Scan(Camera cam)
        {
            PaintMats = 0;
            GlassMats = 0;
            ReflMats = 0;
            _rends.Clear();
            _carRBIds.Clear();
            Vector3 camPos = cam.transform.position;
            _scanPos = camPos;
            var fresh = new List<MatState>();
            try
            {
                var arr = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>());
                for (int i = 0; i < arr.Length; i++)
                {
                    var r = arr[i].TryCast<Renderer>();
                    if (r == null) continue;
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var b = r.bounds;
                    if ((b.center - camPos).sqrMagnitude > 12f * 12f) continue;
                    if (b.size.x > 10f || b.size.y > 6f || b.size.z > 12f) continue;
                    if (!IsOnCar(r)) continue;

                    if (_rends.Count < 200) _rends.Add(r);
                    try
                    {
                        var tt = r.transform;
                        for (int k = 0; k < 8 && tt != null; k++)
                        {
                            var go = tt.gameObject;
                            if (go != null)
                            {
                                var rb = go.GetComponent<Rigidbody>();
                                if (rb != null)
                                {
                                    int id = rb.GetInstanceID();
                                    if (!_carRBIds.Contains(id)) _carRBIds.Add(id);
                                    if (_carT == null) { _carT = rb.transform; _carRB = rb; }
                                }
                            }
                            tt = tt.parent;
                        }
                    }
                    catch { }

                    Material[] mats = null;
                    try { mats = r.materials; } catch { }
                    if (mats == null) continue;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        var mat = mats[m];
                        if (mat == null) continue;
                        string gp = null, mp = null, rp = null;
                        float gv = 0f, mv = 0f, rv = 1f;
                        string mn = "";
                        try { mn = mat.name.ToLowerInvariant(); } catch { }
                        try
                        {
                            if (mat.HasProperty("_Glossiness")) { gp = "_Glossiness"; gv = mat.GetFloat("_Glossiness"); }
                            else if (mat.HasProperty("_Smoothness")) { gp = "_Smoothness"; gv = mat.GetFloat("_Smoothness"); }
                            if (mat.HasProperty("_Metallic")) { mp = "_Metallic"; mv = mat.GetFloat("_Metallic"); }
                            if (mat.HasProperty("_ReflectionIntensity")) { rp = "_ReflectionIntensity"; rv = mat.GetFloat("_ReflectionIntensity"); ReflMats++; }
                        }
                        catch { }
                        if (gp == null) continue;
                        bool glass = mn.Contains("glass") || mn.Contains("window") || mn.Contains("windscreen")
                            || mn.Contains("windshield") || mn.Contains("visor");
                        var st = new MatState();
                        st.mat = mat;
                        st.glossProp = gp; st.gloss = gv;
                        st.metalProp = mp; st.metal = mv;
                        st.reflProp = rp; st.refl = rv;
                        st.glass = glass;
                        fresh.Add(st);
                        if (glass) GlassMats++; else PaintMats++;
                    }
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("car scan: " + e.Message); }

            if (fresh.Count > 0 || _mats.Count == 0)
            {
                _mats.Clear();
                _mats.AddRange(fresh);
            }
            RefreshBounds();
        }

        private void AttachToCar()
        {
            try
            {
                if (_carT == null || _ps == null) return;
                var pt = _ps.transform;
                if (pt.parent == _carT) return;
                pt.SetParent(_carT, false);
                pt.localPosition = Vector3.zero;
                pt.localRotation = Quaternion.identity;
                pt.localScale = Vector3.one;
            }
            catch { }
        }

        private bool IsOurCar(RaycastHit hit)
        {
            try
            {
                var rb = hit.collider.attachedRigidbody;
                if (rb == null) return IsInsideCar(hit.point, 0.9f);
                int id = rb.GetInstanceID();
                if (_carRBIds.Count > 0) return _carRBIds.Contains(id);
                return IsInsideCar(hit.point, 0.9f);
            }
            catch { return false; }
        }

        private bool IsInsideCar(Vector3 p, float pad)
        {
            if (_carSize.sqrMagnitude < 0.01f) return false;
            float dx = Mathf.Abs(p.x - _carCentre.x);
            float dz = Mathf.Abs(p.z - _carCentre.z);
            if (dx > _carSize.x * 0.5f + pad) return false;
            if (dz > _carSize.z * 0.5f + pad) return false;
            if (p.y > _carCentre.y + _carSize.y * 0.5f + 0.35f) return false;
            if (p.y < _carCentre.y - _carSize.y * 0.5f - 0.35f) return false;
            return true;
        }

        private void SnapDown(ref Vector3 p)
        {
            float best = float.MinValue;
            for (int i = 0; i < _tops.Count; i++)
            {
                var b = _tops[i];
                if (p.x < b.min.x - 0.12f || p.x > b.max.x + 0.12f) continue;
                if (p.z < b.min.z - 0.12f || p.z > b.max.z + 0.12f) continue;
                float top = b.max.y;
                if (top > p.y - 0.015f) continue;
                if (top < p.y - 0.85f) continue;
                if (top > best) best = top;
            }
            if (best > float.MinValue) p.y = best - 0.008f;
            else p.y -= 0.06f;
        }

        internal void Update(Camera cam, float fade, bool thirdPerson, float speedKmh, float strength, float intensity, Transform parent, int layer, bool camChanged)
        {
            try
            {
                if (!_built) BuildSpray(parent);

                Vector3 camPos = cam.transform.position;
                bool moved = _rends.Count == 0 || (camPos - _scanPos).sqrMagnitude > 144f;
                if (camChanged || Time.time >= _nextScan || moved)
                {
                    _nextScan = Time.time + 1.2f;
                    Scan(cam);
                }
                else
                {
                    RefreshBounds();
                }

                float s = Mathf.Clamp01(strength);
                bool active = thirdPerson && fade > 0.05f && s > 0.02f;
                if (!thirdPerson && _ps != null && _bodyWasActive) { _bodyWasActive = false; _ps.Clear(); }
                if (thirdPerson) _bodyWasActive = true;
                float k = active ? Mathf.Clamp01(fade) * s : 0f;

                for (int i = 0; i < _mats.Count; i++)
                {
                    var st = _mats[i];
                    if (st.mat == null) continue;
                    try
                    {
                        if (st.glossProp != null)
                        {
                            float target = st.glass ? Mathf.Max(st.gloss, 0.97f) : Mathf.Max(st.gloss, 0.93f);
                            st.mat.SetFloat(st.glossProp, Mathf.Lerp(st.gloss, target, k));
                        }
                        if (st.metalProp != null)
                        {
                            float target = st.glass ? st.metal : Mathf.Max(st.metal, 0.55f);
                            st.mat.SetFloat(st.metalProp, Mathf.Lerp(st.metal, target, k * 0.8f));
                        }
                        if (st.reflProp != null)
                            st.mat.SetFloat(st.reflProp, Mathf.Lerp(st.refl, Mathf.Max(st.refl, 1.8f), k));
                        if (st.mat.HasProperty("_SpecularHighlights")) st.mat.SetFloat("_SpecularHighlights", 1f);
                    }
                    catch { }
                }

                if (_ps == null) return;
                if (_ps.gameObject.layer != layer) _ps.gameObject.layer = layer;

                if (!active || _carSize.sqrMagnitude < 0.01f) return;
                if (Time.time < _nextEmit) return;

                float spd = Mathf.Clamp01(speedKmh / 130f);
                _nextEmit = Time.time + Mathf.Lerp(0.022f, 0.010f, spd);

                float hx = _carSize.x * 0.5f;
                float hz = _carSize.z * 0.5f;
                Vector3 fwd = Vector3.forward;
                if (_carT != null)
                {
                    try
                    {
                        fwd = _carT.forward; fwd.y = 0f;
                        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                        fwd.Normalize();
                    }
                    catch { fwd = Vector3.forward; }
                }

                float frontBias = Mathf.Clamp01(0.15f + 0.65f * spd);
                int want = Mathf.RoundToInt(8f + 16f * Mathf.Clamp01(intensity) + 8f * spd);
                int emitted = 0;
                for (int t = 0; t < 20; t++)
                {
                    if (_tops.Count == 0) break;
                    var b = _tops[(int)(UnityEngine.Random.value * _tops.Count) % _tops.Count];
                    Vector3 bc = b.center;
                    float frontOff = Vector3.Dot(bc - _carCentre, fwd);
                    if (frontOff < -hz * 0.25f && UnityEngine.Random.value < frontBias) continue;
                    float sx = Mathf.Max(0.05f, b.size.x * 0.40f);
                    float sz = Mathf.Max(0.05f, b.size.z * 0.40f);
                    Vector3 wp = new Vector3(
                        UnityEngine.Random.Range(bc.x - sx, bc.x + sx),
                        b.max.y - 0.012f,
                        UnityEngine.Random.Range(bc.z - sz, bc.z + sz));
                    Vector3 vel = Vector3.up * UnityEngine.Random.Range(0.35f, 1.05f)
                        + new Vector3(UnityEngine.Random.Range(-0.30f, 0.30f), 0f, UnityEngine.Random.Range(-0.30f, 0.30f))
                        - fwd * (0.10f + 0.35f * spd) * UnityEngine.Random.Range(0.3f, 0.8f);
                    float size = UnityEngine.Random.Range(0.020f, 0.050f) * (1f + 0.30f * spd);
                    float life = UnityEngine.Random.Range(0.16f, 0.30f);
                    _ps.Emit(wp + Vector3.up * 0.004f, vel, size, life, new Color32(200, 208, 224, 215));
                    _diagEmit++;
                    emitted++;
                    if (emitted >= want) break;
                }
                _diagTries += emitted;

                if (Time.time >= _nextDiag)
                {
                    _nextDiag = Time.time + 8f;
                    Plugin.L.LogInfo("car diag: emit=" + _diagEmit + " surf=" + _tops.Count +
                        " psAlive=" + (_ps == null ? 0 : _ps.particleCount) +
                        " centre=" + _carCentre.ToString("0.0") + " size=" + _carSize.ToString("0.0"));
                    _diagTries = 0; _diagEmit = 0;
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("car wet: " + e.Message); }
        }

        internal void Restore()
        {
            for (int i = 0; i < _mats.Count; i++)
            {
                var st = _mats[i];
                if (st.mat == null) continue;
                try
                {
                    if (st.glossProp != null) st.mat.SetFloat(st.glossProp, st.gloss);
                    if (st.metalProp != null) st.mat.SetFloat(st.metalProp, st.metal);
                    if (st.reflProp != null) st.mat.SetFloat(st.reflProp, st.refl);
                }
                catch { }
            }
            _mats.Clear();
            _rends.Clear();
            _tops.Clear();
            PaintMats = 0;
            GlassMats = 0;
            ReflMats = 0;
            Bound = "-";
            if (_ps != null) _ps.Clear();
        }
    }
}
