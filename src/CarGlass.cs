using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ronin.Rain
{
    internal sealed class CarGlass
    {
        private const int MaxDrops = 90;

        private sealed class Part
        {
            public Transform t;
            public Vector3 localCenter;
            public float halfW;
            public float halfH;
            public int id;
        }

        private readonly List<Part> _parts = new List<Part>();
        private float _nextScan;
        private float _nextEmit;
        private Vector3 _scanPos = new Vector3(9999f, 9999f, 9999f);
        private int _layer = -1;
        private bool _wasActive;
        private float _nextDiag;
        private Vector3 _lastWP;
        private float _lastDist;
        private bool _lastVis;
        private readonly System.Random _rnd = new System.Random(777);

        private readonly int[] _part = new int[MaxDrops];
        private readonly float[] _lx = new float[MaxDrops];
        private readonly float[] _ly = new float[MaxDrops];
        private readonly float[] _lz = new float[MaxDrops];
        private readonly float[] _size = new float[MaxDrops];
        private readonly float[] _life = new float[MaxDrops];
        private readonly float[] _maxLife = new float[MaxDrops];
        private readonly float[] _slide = new float[MaxDrops];
        private int _nextSlot;
        private Transform _carT;

        private GameObject _go;
        private MeshRenderer _mr;
        private Mesh _mesh;
        private Material _mat;
        private Vector3[] _verts;
        private Vector2[] _uvs;
        private Color[] _cols;
        private int[] _tris;
        private bool _built;

        private static bool LooksGlass(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("glass") || n.Contains("window") || n.Contains("windscreen")
                || n.Contains("windshield") || n.Contains("visor");
        }

        private void Build(Transform parent)
        {
            if (_built) return;
            try
            {
                _mesh = new Mesh();
                _mesh.name = "RoninGlassDropMesh";
                _mesh.MarkDynamic();
                _verts = new Vector3[MaxDrops * 4];
                _uvs = new Vector2[MaxDrops * 4];
                _cols = new Color[MaxDrops * 4];
                _tris = new int[MaxDrops * 6];
                for (int i = 0; i < MaxDrops; i++)
                {
                    int v = i * 4, t = i * 6;
                    _tris[t + 0] = v + 0; _tris[t + 1] = v + 1; _tris[t + 2] = v + 2;
                    _tris[t + 3] = v + 0; _tris[t + 4] = v + 2; _tris[t + 5] = v + 3;
                    _uvs[v + 0] = new Vector2(0f, 0f);
                    _uvs[v + 1] = new Vector2(0f, 1f);
                    _uvs[v + 2] = new Vector2(1f, 1f);
                    _uvs[v + 3] = new Vector2(1f, 0f);
                }
                _mesh.vertices = _verts;
                _mesh.uv = _uvs;
                _mesh.colors = _cols;
                _mesh.triangles = _tris;
                _mesh.bounds = new Bounds(Vector3.zero, new Vector3(80f, 80f, 80f));

                var shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                _mat = new Material(shader);
                _mat.mainTexture = Procedural.DropSprite(64);
                _mat.SetColor("_Color", new Color(0.80f, 0.84f, 0.92f, 0.55f));
                _mat.renderQueue = 3600;
                _mat.hideFlags = HideFlags.DontUnloadUnusedAsset;

                _go = new GameObject("RoninGlassDrops");
                if (parent != null) _go.transform.SetParent(parent, false);
                var mf = _go.AddComponent<MeshFilter>();
                mf.sharedMesh = _mesh;
                var mr = _go.AddComponent<MeshRenderer>();
                _mr = mr;
                mr.sharedMaterial = _mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                _go.SetActive(false);

                _built = true;
                Plugin.L.LogInfo("glass drop mesh built");
            }
            catch (Exception e) { Plugin.L.LogWarning("glass mesh build: " + e.Message); }
        }

        private void Scan(Camera cam)
        {
            _parts.Clear();
            Vector3 camPos = cam.transform.position;
            _scanPos = camPos;
            try
            {
                var arr = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>());
                for (int i = 0; i < arr.Length; i++)
                {
                    var r = arr[i].TryCast<Renderer>();
                    if (r == null) continue;
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var b = r.bounds;
                    if ((b.center - camPos).sqrMagnitude > 8f * 8f) continue;
                    if (b.size.x > 4.5f || b.size.y > 3.5f || b.size.z > 5.5f) continue;

                    bool glass = false;
                    Material[] mats = null;
                    try { mats = r.materials; } catch { }
                    if (mats != null)
                    {
                        for (int m = 0; m < mats.Length; m++)
                        {
                            if (mats[m] != null && LooksGlass(mats[m].name)) { glass = true; break; }
                        }
                    }
                    if (!glass)
                    {
                        string rn = "";
                        try { rn = r.name; } catch { }
                        if (!LooksGlass(rn)) continue;
                    }

                    try
                    {
                        int id = r.transform.GetInstanceID();
                        bool dup = false;
                        for (int k = 0; k < _parts.Count; k++) if (_parts[k].id == id) { dup = true; break; }
                        if (dup) continue;

                        Vector3 localCenter;
                        float halfW, halfH;
                        try
                        {
                            localCenter = r.transform.InverseTransformPoint(b.center);
                        }
                        catch { localCenter = Vector3.zero; }
                        halfW = Mathf.Max(0.25f, Mathf.Max(b.extents.x, b.extents.z));
                        halfH = Mathf.Max(0.15f, b.extents.y);

                        var p = new Part();
                        p.t = r.transform;
                        p.localCenter = localCenter;
                        p.halfW = halfW;
                        p.halfH = halfH;
                        p.id = id;
                        if (_parts.Count < 8) _parts.Add(p);
                        if (_carT == null)
                        {
                            try
                            {
                                var tt = r.transform;
                                for (int k = 0; k < 8 && tt != null; k++)
                                {
                                    var rb = tt.gameObject.GetComponent<Rigidbody>();
                                    if (rb != null) { _carT = rb.transform; break; }
                                    tt = tt.parent;
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("glass scan: " + e.Message); }
        }

        private bool Spawn(int i, Camera cam)
        {
            if (_parts.Count == 0) { _life[i] = 0f; _maxLife[i] = 1f; return false; }
            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int pi = (int)(_rnd.NextDouble() * _parts.Count) % _parts.Count;
                if (_parts.Count > 1 && _rnd.NextDouble() < 0.7)
                {
                    float bestArea = -1f; int bestIdx = pi;
                    for (int q2 = 0; q2 < _parts.Count; q2++)
                    {
                        var pp2 = _parts[q2];
                        if (pp2 == null || pp2.t == null) continue;
                        Vector3 cc;
                        try { cc = pp2.t.TransformPoint(pp2.localCenter); } catch { continue; }
                        if (Vector3.Dot(cc - camPos, camFwd) < 0f) continue;
                        float ar = pp2.halfW * pp2.halfH;
                        if (ar > bestArea) { bestArea = ar; bestIdx = q2; }
                    }
                    pi = bestIdx;
                }
                var p = _parts[pi];
                if (p == null || p.t == null) continue;

                Vector3 nrm = p.t.forward.normalized;
                Vector3 up = Vector3.up - nrm * Vector3.Dot(Vector3.up, nrm);
                if (up.sqrMagnitude < 0.01f) up = p.t.up - nrm * Vector3.Dot(p.t.up, nrm);
                if (up.sqrMagnitude < 0.01f) up = Vector3.up;
                up.Normalize();
                Vector3 right = Vector3.Cross(up, nrm).normalized;

                Vector3 center;
                try { center = p.t.TransformPoint(p.localCenter); } catch { continue; }
                float ox = UnityEngine.Random.Range(-1f, 1f) * p.halfW * 0.95f;
                float oy = UnityEngine.Random.Range(-1f, 1f) * p.halfH * 0.95f;
                Vector3 pw = center + right * ox + up * oy;
                Vector3 toCam = camPos - pw;
                if (toCam.sqrMagnitude > 0.0001f) pw += toCam.normalized * 0.025f;

                Vector3 rel = pw - camPos;
                float dist = rel.magnitude;
                if (dist < 0.50f || dist > 3.4f) continue;
                if (Vector3.Dot(rel, camFwd) < dist * 0.50f) continue;

                _part[i] = pi;
                Vector3 pc = _carT != null ? _carT.InverseTransformPoint(pw) : pw;
                _lx[i] = pc.x; _ly[i] = pc.y; _lz[i] = pc.z;
                _size[i] = UnityEngine.Random.Range(0.011f, 0.022f);
                _maxLife[i] = UnityEngine.Random.Range(0.55f, 1.20f);
                _life[i] = 0f;
                _slide[i] = UnityEngine.Random.Range(0.008f, 0.035f);
                return true;
            }
            _size[i] = 0f;
            return false;
        }

        internal void Update(Camera cam, bool firstPerson, float fade, float strength, Transform parent, int layer)
        {
            try
            {
                if (!_built) Build(parent);
                if (!_built || _go == null) return;

                if (!firstPerson || fade <= 0.05f || strength <= 0.02f)
                {
                    if (_wasActive) { _wasActive = false; _go.SetActive(false); }
                    return;
                }
                _wasActive = true;
                if (_go.layer != layer) _go.layer = layer;

                Vector3 camPos = cam.transform.position;
                if (_parts.Count == 0 || Time.time >= _nextScan || (camPos - _scanPos).sqrMagnitude > 36f)
                {
                    _nextScan = Time.time + 2f;
                    Scan(cam);
                }

                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (Time.time >= _nextEmit && _parts.Count > 0)
                {
                    _nextEmit = Time.time + 0.030f;
                    int spawn = 4;
                    for (int s = 0; s < spawn; s++)
                    {
                        int slot = _nextSlot;
                        _nextSlot = (_nextSlot + 1) % MaxDrops;
                        Spawn(slot, cam);
                    }
                }

                for (int i = 0; i < MaxDrops; i++)
                {
                    if (_life[i] < _maxLife[i]) _life[i] += dt;
                    if (_life[i] >= _maxLife[i]) { _size[i] = 0f; continue; }
                    int pi2 = _part[i];
                    if (pi2 < 0 || pi2 >= _parts.Count) continue;
                    var pp = _parts[pi2];
                    if (pp == null || pp.t == null) continue;

                    Vector3 l = new Vector3(_lx[i], _ly[i], _lz[i]);
                    Vector3 world = _carT != null ? _carT.TransformPoint(l) : pp.t.TransformPoint(l);
                    Vector3 nrm = pp.t.forward.normalized;
                    Vector3 slideDir = Vector3.down - nrm * Vector3.Dot(Vector3.down, nrm);
                    if (slideDir.sqrMagnitude < 0.0001f) slideDir = Vector3.down;
                    slideDir.Normalize();
                    world += slideDir * _slide[i] * dt;
                    Vector3 back = _carT != null ? _carT.InverseTransformPoint(world) : world;
                    _lx[i] = back.x; _ly[i] = back.y; _lz[i] = back.z;
                }

                int count = 0;
                for (int i = 0; i < MaxDrops; i++)
                {
                    int v = i * 4;
                    if (_size[i] <= 0f || _parts.Count == 0)
                    {
                        for (int q = 0; q < 4; q++) _cols[v + q] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }
                    int pi = _part[i];
                    if (pi < 0 || pi >= _parts.Count) { _size[i] = 0f; continue; }
                    var p = _parts[pi];
                    if (p == null || p.t == null) { _size[i] = 0f; continue; }

                    Vector3 local = new Vector3(_lx[i], _ly[i], _lz[i]);
                    Vector3 wp = _carT != null ? _carT.TransformPoint(local) : p.t.TransformPoint(local);
                    Vector3 toCam = camPos - wp;
                    if (toCam.sqrMagnitude < 0.0001f) toCam = Vector3.forward;
                    toCam.Normalize();
                    Vector3 up = Vector3.up - toCam * Vector3.Dot(Vector3.up, toCam);
                    if (up.sqrMagnitude < 0.01f) up = Vector3.right;
                    up.Normalize();
                    Vector3 right = Vector3.Cross(up, toCam).normalized;
                    float r = _size[i];

                    _verts[v + 0] = wp - right * r - up * r;
                    _verts[v + 1] = wp - right * r + up * r;
                    _verts[v + 2] = wp + right * r + up * r;
                    _verts[v + 3] = wp + right * r - up * r;

                    float age = _life[i] / Mathf.Max(0.01f, _maxLife[i]);
                    float a = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(age) * Mathf.PI), 0.6f) * 0.75f * Mathf.Clamp01(fade);
                    var col = new Color(1f, 1f, 1f, a);
                    for (int q = 0; q < 4; q++) _cols[v + q] = col;
                    if (count == 0) { _lastWP = wp; _lastDist = Vector3.Distance(wp, camPos); }
                    count++;
                }

                _mesh.vertices = _verts;
                _mesh.uv = _uvs;
                _mesh.colors = _cols;
                _mesh.bounds = new Bounds(camPos, new Vector3(30f, 20f, 30f));
                if (!_go.activeSelf) _go.SetActive(true);
                _lastVis = _mr != null && _mr.isVisible;
                if (Time.time >= _nextDiag)
                {
                    _nextDiag = Time.time + 6f;
                    Plugin.L.LogInfo("glass diag: parts=" + _parts.Count + " active=" + count + " carT=" + (_carT != null) + " firstWP=" + _lastWP.ToString("0.0") + " cam=" + camPos.ToString("0.0") + " dist=" + _lastDist.ToString("0.00") + " vis=" + _lastVis);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("glass drops: " + e.Message); }
        }
    }
}
