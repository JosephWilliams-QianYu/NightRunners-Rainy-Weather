using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Ronin.Rain
{
    internal sealed class RainMeshRain
    {
        private const int MaxDrops = 4000;

        private GameObject _go;
        private Mesh _mesh;
        private MeshRenderer _mr;
        private Material _mat;
        private Vector3[] _pos;
        private float[] _lenScale;
        private Vector2[] _uvs;
        private int[] _tris;
        private Vector3[] _verts;
        private Color[] _colors;
        private bool _built;
        private bool _spawned;
        private bool _wasOn;
        private int _active;
        private System.Random _rnd = new System.Random(2024);

        internal int ActiveDrops { get { return _active; } }
        internal bool LastVisible;
        internal int LastLayer;

        internal void Ensure(Transform parent)
        {
            if (_built) return;
            var sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null)
            {
                Plugin.L.LogWarning("rain mesh: no shader");
                return;
            }
            _mat = new Material(sh);
            _mat.SetTexture("_MainTex", Procedural.RainStreak());
            _mat.SetColor("_TintColor", new Color(0.82f, 0.88f, 1f, 0.9f));

            _pos = new Vector3[MaxDrops];
            _lenScale = new float[MaxDrops];
            _uvs = new Vector2[MaxDrops * 4];
            _tris = new int[MaxDrops * 6];
            _verts = new Vector3[MaxDrops * 4];
            _colors = new Color[MaxDrops * 4];
            for (int i = 0; i < MaxDrops; i++)
            {
                int v = i * 4;
                _uvs[v + 0] = new Vector2(0f, 0f);
                _uvs[v + 1] = new Vector2(0f, 1f);
                _uvs[v + 2] = new Vector2(1f, 1f);
                _uvs[v + 3] = new Vector2(1f, 0f);
                int t = i * 6;
                _tris[t + 0] = v + 0; _tris[t + 1] = v + 1; _tris[t + 2] = v + 2;
                _tris[t + 3] = v + 0; _tris[t + 4] = v + 2; _tris[t + 5] = v + 3;
                _lenScale[i] = 0.7f + (float)_rnd.NextDouble() * 0.7f;
                _colors[v + 0] = Color.white; _colors[v + 1] = Color.white; _colors[v + 2] = Color.white; _colors[v + 3] = Color.white;
            }

            _go = new GameObject("RoninRainMesh");
            _go.transform.SetParent(parent, false);
            _mesh = new Mesh();
            _mesh.name = "RoninRainMeshData";
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = _uvs;
            _mesh.colors = _colors;
            _mesh.triangles = _tris;
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(400f, 200f, 400f));

            var mf = _go.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;
            _mr = _go.AddComponent<MeshRenderer>();
            _mr.sharedMaterial = _mat;
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _mr.receiveShadows = false;
            _mr.enabled = true;
            _built = true;
            Plugin.L.LogInfo("rain mesh built: shader=" + sh.name + " w=6.4mm l=280mm");
        }

        private float R(float a, float b) { return a + (float)_rnd.NextDouble() * (b - a); }

        internal void Update(Camera cam, float dt, float fade, float intensity, float wind, float dropScale, bool enabled, int layer, Vector3 camVel)
        {
            if (!enabled)
            {
                if (_go != null && _go.activeSelf) _go.SetActive(false);
                return;
            }
            if (!_built) Ensure(cam != null ? cam.transform : null);
            if (!_built) return;
            if (_go != null && _go.layer != layer) _go.layer = layer;

            bool on = enabled && fade > 0.02f && intensity > 0.02f;
            if (_go != null && _go.activeSelf != on) _go.SetActive(on);
            if (!on) { _wasOn = false; return; }
            if (!_wasOn) { _wasOn = true; _spawned = false; }

            Vector3 camPos = cam.transform.position;
            Vector3 windV = cam.transform.right * (wind * 6f);
            Vector3 fallVel = Vector3.down * 24f + windV;
            Vector3 vel = fallVel;
            Vector3 dir = fallVel.normalized;

            if (!_spawned)
            {
                _spawned = true;
                for (int i = 0; i < MaxDrops; i++)
                {
                    _pos[i] = camPos + new Vector3(R(-60f, 60f), R(-2f, 34f), R(-60f, 60f));
                }
            }

            int active = Mathf.Clamp(Mathf.RoundToInt(MaxDrops * Mathf.Clamp01(intensity) * Mathf.Clamp01(fade)), 0, MaxDrops);
            _active = active;
            float ds2 = Mathf.Clamp(dropScale, 0.2f, 3f);
            float halfW = 0.0032f * ds2;
            float halfL = 0.14f * ds2;
            Vector3 zero = camPos;

            for (int i = 0; i < MaxDrops; i++)
            {
                int v = i * 4;
                if (i >= active)
                {
                    _verts[v] = zero; _verts[v + 1] = zero; _verts[v + 2] = zero; _verts[v + 3] = zero;
                    continue;
                }
                Vector3 p = _pos[i];
                p += vel * dt;
                Vector3 rel = p - camPos;
                if (p.y < camPos.y - 5f || rel.sqrMagnitude > 120f * 120f || rel.sqrMagnitude < 3f * 3f)
                {
                    p = camPos + new Vector3(R(-60f, 60f), R(14f, 38f), R(-60f, 60f));
                }
                _pos[i] = p;

                Vector3 toCam = camPos - p;
                Vector3 right = Vector3.Cross(dir, toCam);
                if (right.sqrMagnitude < 1e-8f) right = Vector3.right;
                right = right.normalized * halfW;
                Vector3 up = dir * (halfL * _lenScale[i]);

                _verts[v + 0] = p - up - right;
                _verts[v + 1] = p + up - right;
                _verts[v + 2] = p + up + right;
                _verts[v + 3] = p - up + right;
            }

            try
            {
                _mesh.vertices = _verts;
                _mesh.bounds = new Bounds(camPos, new Vector3(180f, 90f, 180f));
                var c = _mat.GetColor("_TintColor");
                c.a = Mathf.Clamp01(Plugin.DropOpacity.Value * 1.3f * fade);
                _mat.SetColor("_TintColor", c);
                LastVisible = _mr.isVisible;
                LastLayer = _go.layer;
                if (Time.frameCount % 90 == 0)
                {
                    string v0 = "?";
                    try { var mv = _mesh.vertices; if (mv != null && mv.Length > 0) v0 = mv[0].ToString() + " len=" + mv.Length; } catch { }
                    bool inFrustum = false;
                    string camName = "?";
                    try
                    {
                        camName = cam.name;
                        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                        if (planes != null) inFrustum = GeometryUtility.TestPlanesAABB(planes, _mesh.bounds);
                    }
                    catch { }
                    Plugin.L.LogInfo("mesh diag: active=" + _active + " go=" + _go.activeSelf + " vis=" + _mr.isVisible +
                        " frustum=" + inFrustum + " camName=" + camName + " layer=" + _go.layer + " v0=" + v0 +
                        " cam=" + camPos);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("rain mesh update: " + e.Message); }
        }

        internal void Stop()
        {
            if (_go != null && _go.activeSelf) _go.SetActive(false);
        }
    }
}
