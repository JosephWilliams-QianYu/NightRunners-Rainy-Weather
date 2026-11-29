using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AzureSky;

namespace Ronin.Rain
{
    internal static class Native
    {
        internal static AzureSkyEffects FindEffects()
        {
            try
            {
                var arr = Resources.FindObjectsOfTypeAll(Il2CppType.Of<AzureSkyEffects>());
                AzureSkyEffects best = null;
                for (int i = 0; i < arr.Length; i++)
                {
                    var fx = arr[i].TryCast<AzureSkyEffects>();
                    if (fx == null) continue;
                    if (!fx.gameObject.activeInHierarchy) continue;
                    if (fx.azureSky == null) continue;
                    if (fx.rainMediumParticle != null) return fx;
                    if (best == null) best = fx;
                }
                return best;
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("FindEffects: " + e.Message);
                return null;
            }
        }

        internal static AudioSource MakeAudioSource(GameObject go, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(go.transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.dopplerLevel = 0f;
            src.ignoreListenerPause = true;
            src.ignoreListenerVolume = false;
            return src;
        }
    }

    internal sealed class RainParticles
    {
        private GameObject _root;
        private ParticleSystem _near;
        private ParticleSystem _far;
        private ParticleSystem _splash;
        private ParticleSystem _spray;
        private ParticleSystem _mist;
        private ParticleSystem _billboard;
        private Material _bbMat;
        private int _splashTry, _splashHit, _splashEmit;
        private int _rejRig, _rejCaps, _rejNormal, _rejHeight;
        private float _nextSplashLog;
        private Material _rainMat;
        private Material _splashMat;
        private Material _sprayMat;
        private Material _mistMat;
        private Texture2D _streakTex;
        private Texture2D _rippleTex;
        private bool _built;
        private bool _matDirty;
        private bool _rainBuilt;
        private bool _splashBuilt;
        private bool _sprayBuilt;
        private float _nextAcquire;
        private float _nextDiag;

        internal int LiveParticles
        {
            get
            {
                int n = 0;
                if (_near != null) n += _near.particleCount;
                if (_far != null) n += _far.particleCount;
                if (_splash != null) n += _splash.particleCount;
            if (_spray != null) n += _spray.particleCount;
                return n;
            }
        }

        internal void Update(Transform parent, Camera cam, float fade, float intensity, float wind, bool splashes, float groundY, float dropScale, bool mistOn, int layer, float splashScale, float nearMin)
        {
            AcquireMaterials();
            if (!_built) Build(parent);
            if (!_built) return;
            if (_matDirty) ApplyMaterials();
            if (_root != null && _root.layer != layer) _root.layer = layer;
            if (_near != null && _near.gameObject.layer != layer) _near.gameObject.layer = layer;
            if (_far != null && _far.gameObject.layer != layer) _far.gameObject.layer = layer;
            if (_splash != null && _splash.gameObject.layer != layer) _splash.gameObject.layer = layer;
            if (_mist != null && _mist.gameObject.layer != layer) _mist.gameObject.layer = layer;

            Vector3 p = cam.transform.position;
            _near.transform.position = p + new Vector3(0f, 13f, 0f);
            _far.transform.position = p + new Vector3(0f, 24f, 0f);

            float k = fade * intensity;
            _near.emissionRate = 0f;
            _far.emissionRate = 0f;
            float ds = Mathf.Clamp(dropScale, 0.4f, 2.5f);
            _near.startSize = 0.02f * ds;
            _far.startSize = 0.03f * ds;
            if (_billboard != null)
            {
                bool wantBb = !Plugin.UseMeshRain.Value && fade > 0.02f;
                if (_billboard.gameObject.activeSelf != wantBb) _billboard.gameObject.SetActive(wantBb);
                if (wantBb)
                {
                    _billboard.transform.position = p + new Vector3(0f, 12f, 0f);
                    _billboard.emissionRate = 2600f * k;
                    _billboard.startSize = 0.025f * Mathf.Min(ds, 1.5f);
                    Toggle(_billboard, true);
                    if (_bbMat != null)
                    {
                        float a = Mathf.Clamp01(Plugin.DropOpacity.Value * fade);
                        _bbMat.SetColor("_TintColor", new Color(0.55f, 0.60f, 0.72f, a));
                    }
                }
            }
            if (_mist != null)
            {
                bool wantMist = mistOn && fade > 0.02f;
                _mist.gameObject.SetActive(wantMist);
                if (wantMist)
                {
                    _mist.transform.position = p + new Vector3(0f, 2.5f, 0f);
                    _mist.emissionRate = 1.1f * fade;
                    Toggle(_mist, true);
                }
            }

            float lateral = wind * 7.5f;
            var v1 = _near.velocityOverLifetime;
            v1.enabled = true;
            v1.space = ParticleSystemSimulationSpace.World;
            v1.x = new ParticleSystem.MinMaxCurve(-lateral, lateral);
            v1.y = new ParticleSystem.MinMaxCurve(-23f);
            v1.z = new ParticleSystem.MinMaxCurve(-lateral * 0.35f, lateral * 0.35f);
            var v2 = _far.velocityOverLifetime;
            v2.enabled = true;
            v2.space = ParticleSystemSimulationSpace.World;
            v2.x = new ParticleSystem.MinMaxCurve(-lateral, lateral);
            v2.y = new ParticleSystem.MinMaxCurve(-27f);
            v2.z = new ParticleSystem.MinMaxCurve(-lateral * 0.35f, lateral * 0.35f);

            bool wantSplash = splashes && fade > 0.02f && intensity > 0.005f;
            if (_splash != null)
            {
                _splash.gameObject.SetActive(wantSplash);
                if (_spray != null) _spray.gameObject.SetActive(wantSplash);
                if (wantSplash)
                {
                    _splash.emissionRate = 0f;
                    SpawnSplashes(cam, fade * intensity, splashScale, groundY, nearMin);
                }
            }

            bool play = fade > 0.02f;
            Toggle(_near, play);
            Toggle(_far, play);

            if (Time.time >= _nextDiag)
            {
                _nextDiag = Time.time + 20f;
                try
                {
                    var nr = _near.GetComponent<ParticleSystemRenderer>();
                    Plugin.L.LogInfo("rain diag: near=" + _near.particleCount + " far=" + (_far == null ? 0 : _far.particleCount) +
                        " rate=" + _near.emissionRate.ToString("0") + " size=" + _near.startSize.ToString("0.000") +
                        " renderer=" + (nr == null ? "-" : nr.enabled.ToString()) +
                        " mat=" + (nr == null || nr.sharedMaterial == null ? "-" : nr.sharedMaterial.name) +
                        " shader=" + (nr == null || nr.sharedMaterial == null ? "-" : nr.sharedMaterial.shader.name));
                }
                catch (Exception e) { Plugin.L.LogWarning("diag: " + e.Message); }
            }
        }

        internal void Stop()
        {
            Toggle(_near, false);
            Toggle(_far, false);
            if (_splash != null) _splash.gameObject.SetActive(false);
        }

        private void SpawnSplashes(Camera cam, float amount, float splashScale, float groundY, float nearMin)
        {
            float ss = Mathf.Clamp(splashScale, 0.5f, 2f);
            int count = Mathf.Clamp(Mathf.RoundToInt((2 + 9f * amount) * ss), 1, 20);
            Vector3 eye = cam.transform.position;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            for (int i = 0; i < count; i++)
            {
                float along;
                float lo = Mathf.Max(0.3f, nearMin);
                if (UnityEngine.Random.value < 0.62f)
                    along = UnityEngine.Random.Range(lo, Mathf.Max(lo + 0.5f, 9.0f));
                else
                    along = Mathf.Sqrt(Mathf.Lerp(9f * 9f, 38f * 38f, UnityEngine.Random.value));
                float side = UnityEngine.Random.Range(-15f, 15f);
                Vector3 origin = eye + fwd * along + right * side;
                origin.y = eye.y + 7f;
                RaycastHit hit = default(RaycastHit);
                bool found = false;
                _splashTry++;
                var all = Physics.RaycastAll(origin, Vector3.down, 22f);
                if (all != null)
                {
                    for (int h = 0; h < all.Length; h++)
                    {
                        var hh = all[h];
                        if (hh.collider == null) continue;
                        try { if (hh.collider.attachedRigidbody != null) { _rejRig++; continue; } } catch { }
                        try { if (hh.collider.TryCast<CapsuleCollider>() != null) { _rejCaps++; continue; } } catch { }
                        if (hh.normal.y < 0.62f) { _rejNormal++; continue; }
                        if (!found || hh.point.y > hit.point.y) { hit = hh; found = true; }
                    }
                }
                if (!found) continue;
                float maxDy = 1.5f + along * 0.40f;
                if (Mathf.Abs(hit.point.y - groundY) > maxDy) { _rejHeight++; continue; }
                _splashHit++;
                float size = UnityEngine.Random.Range(0.08f, 0.14f) * (0.8f + 0.6f * Mathf.Clamp01(amount)) * ss;
                float life = UnityEngine.Random.Range(0.35f, 0.55f);
                _splash.Emit(hit.point + Vector3.up * 0.02f, new Vector3(0f, 0.15f, 0f), size, life,
                    new Color32(210, 216, 228, 220));
                if (_spray != null)
                {
                    int drops = UnityEngine.Random.Range(1, 3);
                    for (int sp = 0; sp < drops; sp++)
                    {
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        float spread = UnityEngine.Random.Range(0.25f, 0.85f);
                        Vector3 vel = new Vector3(Mathf.Cos(ang) * spread, UnityEngine.Random.Range(0.9f, 1.9f), Mathf.Sin(ang) * spread);
                        float ssize = UnityEngine.Random.Range(0.010f, 0.026f);
                        float slife = UnityEngine.Random.Range(0.20f, 0.36f);
                        _spray.Emit(hit.point + Vector3.up * 0.015f, vel, ssize, slife, new Color32(205, 212, 226, 200));
                    }
                }
                _splashEmit++;
            }
            if (Time.time >= _nextSplashLog)
            {
                _nextSplashLog = Time.time + 10f;
                if (_splashTry > 0)
                    Plugin.L.LogInfo("splash diag: tries=" + _splashTry + " hits=" + _splashHit + " emit=" + _splashEmit + " alive=" + (_splash == null ? 0 : _splash.particleCount) + " rej[rig=" + _rejRig + " caps=" + _rejCaps + " norm=" + _rejNormal + " hgt=" + _rejHeight + "]");
                _splashTry = 0; _splashHit = 0; _splashEmit = 0;
                _rejRig = 0; _rejCaps = 0; _rejNormal = 0; _rejHeight = 0;
            }
        }

        private static void Toggle(ParticleSystem ps, bool play)
        {
            if (ps == null) return;
            if (play && !ps.isPlaying) ps.Play();
            else if (!play && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void AcquireMaterials()
        {
            if (Time.time < _nextAcquire) return;
            _nextAcquire = Time.time + 4f;
            try
            {
                var fx = Native.FindEffects();
                if (fx != null)
                {
                    BuildRainMaterial(fx.particleRainMaterial);
                    BuildSplashMaterial(fx.particleRippleMaterial);
                }
            }
            catch { }

            if (_rainMat == null)
            {
                if (_streakTex == null) _streakTex = Procedural.RainStreak();
                var sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Additive");
                if (sh != null)
                {
                    var m = new Material(sh);
                    m.SetTexture("_MainTex", _streakTex);
                    m.SetColor("_TintColor", new Color(0.72f, 0.80f, 0.95f, 0.75f));
                    _rainMat = m;
                    _matDirty = true;
                }
            }
            if (_splashMat == null)
            {
                if (_rippleTex == null) _rippleTex = Procedural.Shatter(96);
                var sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Additive");
                if (sh != null)
                {
                    var m = new Material(sh);
                    m.SetTexture("_MainTex", _rippleTex);
                    m.SetColor("_TintColor", new Color(0.7f, 0.78f, 1f, 0.5f));
                    _splashMat = m;
                    _matDirty = true;
                }
            }
        }

        private void BuildRainMaterial(Material source)
        {
            if (_rainMat != null && _rainBuilt) return;
            if (_streakTex == null) _streakTex = Procedural.RainStreak();
            Texture tex = _streakTex;
            var sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (sh == null) return;
            var m = new Material(sh);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_TintColor", new Color(0.82f, 0.88f, 1f, 1f));
            _rainMat = m;
            _rainBuilt = true;
            _matDirty = true;
            Plugin.L.LogInfo("rain material built: shader=" + sh.name + " tex=" + (tex == null ? "-" : tex.name));
        }
        private void BuildSplashMaterial(Material source)
        {
            if (_splashMat != null && _splashBuilt) return;
            if (_rippleTex == null) _rippleTex = Procedural.Shatter(96);
            Texture tex = _rippleTex;
            var sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (sh == null) return;
            var m = new Material(sh);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_TintColor", new Color(0.70f, 0.73f, 0.78f, 0.15f));
            _splashMat = m;
            _splashBuilt = true;
            _matDirty = true;
            if (!_sprayBuilt)
            {
                try
                {
                    var sm = new Material(sh);
                    sm.SetTexture("_MainTex", Procedural.DropSprite(64));
                    sm.SetColor("_TintColor", new Color(0.76f, 0.80f, 0.88f, 0.42f));
                    _sprayMat = sm;
                    _sprayBuilt = true;
                }
                catch (Exception e) { Plugin.L.LogWarning("spray material: " + e.Message); }
            }
            Plugin.L.LogInfo("splash material built: tex=" + (tex == null ? "-" : tex.name));
        }
        private void ApplyMaterials()
        {
            _matDirty = false;
            try
            {
                if (_near != null && _rainMat != null) _near.GetComponent<ParticleSystemRenderer>().material = _rainMat;
                if (_far != null && _rainMat != null) _far.GetComponent<ParticleSystemRenderer>().material = _rainMat;
                if (_splash != null && _splashMat != null) _splash.GetComponent<ParticleSystemRenderer>().material = _splashMat;
                if (_spray != null && _sprayMat != null) _spray.GetComponent<ParticleSystemRenderer>().material = _sprayMat;
                Plugin.L.LogInfo("rain material rebound: " + (_rainMat == null ? "-" : _rainMat.name));
            }
            catch (Exception e) { Plugin.L.LogWarning("rebind material: " + e.Message); }
        }

        private void Build(Transform parent)
        {
            if (_rainMat == null) return;
            _root = new GameObject("RoninRainParticles");
            _root.transform.SetParent(parent, false);

            _near = MakeSystem(_root.transform, "rain_near", _rainMat, new Vector3(46f, 0.4f, 46f), 24f, 1.2f, 0.02f, 1f, 3200, 2.0f);
            _far = MakeSystem(_root.transform, "rain_far", _rainMat, new Vector3(150f, 0.6f, 150f), 30f, 1.6f, 0.03f, 1f, 3800, 2.4f);
            _near.transform.position = new Vector3(0f, 13f, 0f);
            _far.transform.position = new Vector3(0f, 24f, 0f);

            if (_splashMat != null)
            {
                _splash = MakeSystem(_root.transform, "rain_splash", _splashMat, new Vector3(46f, 0.05f, 46f), 0.5f, 0.5f, 0.09f, 0f, 1400, 1f);
                var rs = _splash.GetComponent<ParticleSystemRenderer>();
                rs.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                rs.alignment = ParticleSystemRenderSpace.World;
                rs.lengthScale = 1f;
                rs.velocityScale = 0f;
                _splash.startSpeed = 0f;
                _splash.gravityModifier = 0f;
                var sv = _splash.velocityOverLifetime;
                sv.enabled = true;
                sv.space = ParticleSystemSimulationSpace.World;
                sv.x = new ParticleSystem.MinMaxCurve(0f);
                sv.y = new ParticleSystem.MinMaxCurve(0.12f);
                sv.z = new ParticleSystem.MinMaxCurve(0f);
                try
                {
                    var grow = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(1f, 2.1f));
                    var sol = _splash.sizeOverLifetime;
                    sol.enabled = true;
                    sol.size = new ParticleSystem.MinMaxCurve(1f, grow);
                    var alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0f, 1f) };
                    var colorKeys = new GradientColorKey[] { new GradientColorKey(new Color(0.62f, 0.66f, 0.74f), 0f), new GradientColorKey(new Color(0.62f, 0.66f, 0.74f), 1f) };
                    var grad = new Gradient();
                    grad.SetKeys(colorKeys, alphaKeys);
                    var col = _splash.colorOverLifetime;
                    col.enabled = true;
                    col.color = new ParticleSystem.MinMaxGradient(grad);
                }
                catch (Exception e) { Plugin.L.LogWarning("splash curves: " + e.Message); }
                _splash.gameObject.SetActive(false);

                if (_sprayMat != null)
                {
                    _spray = MakeSystem(_root.transform, "rain_spray", _sprayMat, new Vector3(46f, 0.05f, 46f), 0f, 0.42f, 0.025f, 0f, 900, 1f);
                    var rs2 = _spray.GetComponent<ParticleSystemRenderer>();
                    rs2.renderMode = ParticleSystemRenderMode.Billboard;
                    rs2.velocityScale = 0f;
                    _spray.startSpeed = 0f;
                    _spray.gravityModifier = 1.25f;
                    try
                    {
                        var shrink = new AnimationCurve(new Keyframe(0f, 1.1f), new Keyframe(0.5f, 0.75f), new Keyframe(1f, 0.15f));
                        var sol2 = _spray.sizeOverLifetime;
                        sol2.enabled = true;
                        sol2.size = new ParticleSystem.MinMaxCurve(1f, shrink);
                        var a2 = new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.70f, 0.12f), new GradientAlphaKey(0f, 1f) };
                        var c2 = new GradientColorKey[] { new GradientColorKey(new Color(0.72f, 0.76f, 0.84f), 0f), new GradientColorKey(new Color(0.72f, 0.76f, 0.84f), 1f) };
                        var g2 = new Gradient();
                        g2.SetKeys(c2, a2);
                        var col2 = _spray.colorOverLifetime;
                        col2.enabled = true;
                        col2.color = new ParticleSystem.MinMaxGradient(g2);
                    }
                    catch (Exception e) { Plugin.L.LogWarning("spray curves: " + e.Message); }
                    _spray.gameObject.SetActive(false);
                }
            }

            BuildMist();
            BuildBillboardRain();

            _built = true;
            Plugin.L.LogInfo("particles built (rain mat=" + _rainMat.name + ")");
        }

        private void BuildBillboardRain()
        {
            try
            {
                var sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (sh == null) return;
                var mat = new Material(sh);
                mat.SetTexture("_MainTex", Procedural.RainLine());
                mat.SetColor("_TintColor", new Color(0.45f, 0.47f, 0.52f, 0.12f));
                _bbMat = mat;

                var go = new GameObject("rain_billboard");
                go.transform.SetParent(_root.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop();
                ps.startSpeed = 0f;
                ps.startLifetime = 1.0f;
                ps.startSize = 0.025f;
                ps.startRotation = 0f;
                ps.gravityModifier = 0f;
                ps.maxParticles = 6000;
                ps.emissionRate = 0f;
                ps.simulationSpace = ParticleSystemSimulationSpace.World;
                ps.startColor = new Color(1f, 1f, 1f, 1f);

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(130f, 0.4f, 130f);

                var vo = ps.velocityOverLifetime;
                vo.enabled = true;
                vo.space = ParticleSystemSimulationSpace.World;
                vo.x = new ParticleSystem.MinMaxCurve(0f);
                vo.y = new ParticleSystem.MinMaxCurve(-22f);
                vo.z = new ParticleSystem.MinMaxCurve(0f);

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.alignment = ParticleSystemRenderSpace.View;
                r.material = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.sortMode = ParticleSystemSortMode.Distance;
                r.minParticleSize = 0.5f;
                r.maxParticleSize = 2.5f;
                ps.Play();
                _billboard = ps;
                Plugin.L.LogInfo("billboard rain built");
            }
            catch (Exception e) { Plugin.L.LogWarning("billboard build: " + e.Message); }
        }

        private void BuildMist()        {
            try
            {
                var sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (sh == null) return;
                if (_mistMat == null)
                {
                    _mistMat = new Material(sh);
                    _mistMat.SetTexture("_MainTex", Procedural.Mist());
                    _mistMat.SetColor("_TintColor", new Color(0.52f, 0.58f, 0.68f, 0.022f));
                }
                var go = new GameObject("rain_mist");
                go.transform.SetParent(_root.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop();
                ps.startSpeed = 0f;
                ps.startLifetime = 11f;
                ps.startSize = 9f;
                ps.gravityModifier = 0f;
                ps.maxParticles = 40;
                ps.emissionRate = 0f;
                ps.simulationSpace = ParticleSystemSimulationSpace.World;
                ps.startColor = new Color(1f, 1f, 1f, 1f);

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(60f, 2f, 60f);

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

                var vo = ps.velocityOverLifetime;
                vo.enabled = true;
                vo.space = ParticleSystemSimulationSpace.World;
                vo.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
                vo.y = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
                vo.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.alignment = ParticleSystemRenderSpace.View;
                r.material = _mistMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.minParticleSize = 0.5f;
                r.maxParticleSize = 26f;
                ps.Play();
                _mist = ps;
                go.SetActive(false);
                Plugin.L.LogInfo("ground mist built");
            }
            catch (Exception e) { Plugin.L.LogWarning("mist build: " + e.Message); }
        }

        private static ParticleSystem MakeSystem(Transform parent, string name, Material mat, Vector3 box, float speed, float life, float size, float gravity, int max, float stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 13f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            ps.startSpeed = 0f;
            ps.startLifetime = life;
            ps.startSize = size;
            ps.startRotation = 0f;
            ps.gravityModifier = 0f;
            ps.maxParticles = max;
            ps.emissionRate = 0f;
            ps.simulationSpace = ParticleSystemSimulationSpace.World;
            ps.startColor = new Color(1f, 1f, 1f, 1f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            var vo = ps.velocityOverLifetime;
            vo.enabled = true;
            vo.space = ParticleSystemSimulationSpace.World;
            vo.x = new ParticleSystem.MinMaxCurve(0f);
            vo.y = new ParticleSystem.MinMaxCurve(-speed);
            vo.z = new ParticleSystem.MinMaxCurve(0f);

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.alignment = ParticleSystemRenderSpace.View;
            r.lengthScale = stretch;
            r.velocityScale = 1.0f;
            r.minParticleSize = 0.002f;
            r.maxParticleSize = 0.4f;
            r.material = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
            return ps;
        }
    }

    internal sealed class Atmosphere
    {
        private bool _captured;
        private bool _active;
        private bool _fog;
        private FogMode _fogMode;
        private Color _fogColor;
        private float _fogStart;
        private float _fogEnd;
        private float _fogDensity;
        private float _ambientIntensity;
        private float _reflectionIntensity;
        private Color _ambientLight;
        private Light _sun;
        private float _sunIntensity = 1f;
        private bool _sunCaptured;

        private GameObject _dome;
        private MeshRenderer _domeRenderer;
        private float _nextDomeDiag;
        private Material _domeMat;
        private Texture2D _cloudTex;
        private float _cloudScroll;

        internal void Apply(Camera cam, float fade, float fogDensity, bool overcast, Transform parent, float intensity, float wind)
        {
            if (!_captured)
            {
                _fog = RenderSettings.fog;
                _fogMode = RenderSettings.fogMode;
                _fogColor = RenderSettings.fogColor;
                _fogStart = RenderSettings.fogStartDistance;
                _fogEnd = RenderSettings.fogEndDistance;
                _fogDensity = RenderSettings.fogDensity;
                _ambientIntensity = RenderSettings.ambientIntensity;
                _reflectionIntensity = RenderSettings.reflectionIntensity;
                _ambientLight = RenderSettings.ambientLight;
                _captured = true;
            }
            _active = true;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = fogDensity * fade;
            var rainFog = new Color(0.045f, 0.055f, 0.075f, 1f);
            RenderSettings.fogColor = Color.Lerp(_fogColor, rainFog, Mathf.Clamp01(fade));
            RenderSettings.fogStartDistance = 0f;
            RenderSettings.fogEndDistance = Mathf.Lerp(300f, 900f, 1f - fade);

            if (!_sunCaptured)
            {
                _sunCaptured = true;
                try
                {
                    _sun = RenderSettings.sun;
                    if (_sun != null) _sunIntensity = _sun.intensity;
                }
                catch { }
            }

            float heavy = Mathf.Clamp01(intensity) * (overcast ? 0.80f : 0.55f);
            float darkAmt = heavy * Mathf.Clamp01(fade) * Mathf.Clamp01(Plugin.LightDarkening.Value);
            RenderSettings.ambientIntensity = _ambientIntensity * Mathf.Lerp(1f, 0.38f, darkAmt);
            RenderSettings.ambientLight = Color.Lerp(_ambientLight, new Color(0.16f, 0.19f, 0.25f), darkAmt * 0.85f);
            if (_sun != null && _sunIntensity > 0f)
            {
                try { _sun.intensity = _sunIntensity * Mathf.Lerp(1f, 0.30f, darkAmt); } catch { }
            }
            RenderSettings.reflectionIntensity = Mathf.Lerp(_reflectionIntensity, 1.15f, fade);

            if (overcast) EnsureDome(cam, fade, parent, intensity, wind);
            else if (_dome != null) _dome.SetActive(false);
        }

        private void EnsureDome(Camera cam, float fade, Transform parent, float intensity, float wind)
        {
            if (_dome == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (sh == null) return;
                _cloudTex = Procedural.Clouds(512, 256);
                _domeMat = new Material(sh);
                _domeMat.SetTexture("_MainTex", _cloudTex);
                _domeMat.SetColor("_Color", new Color(0.5f, 0.52f, 0.56f, 0.6f));
                _domeMat.renderQueue = 2999;

                _dome = new GameObject("RoninRainCloudDome");
                _dome.transform.SetParent(parent, true);
                _dome.layer = RainDriver.RenderLayer;
                var mf = _dome.AddComponent<MeshFilter>();
                mf.sharedMesh = Procedural.CloudPlane(12000f);
                var mr = _dome.AddComponent<MeshRenderer>();
                _domeRenderer = mr;
                mr.sharedMaterial = _domeMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.enabled = true;
                Plugin.L.LogInfo("cloud plane created (12km @250m queue=2999)");
            }
            if (!_dome.activeSelf) _dome.SetActive(true);
            if (_dome.layer != RainDriver.RenderLayer) _dome.layer = RainDriver.RenderLayer;
            _dome.transform.position = cam.transform.position + new Vector3(0f, 250f, 0f);
            _dome.transform.rotation = Quaternion.identity;
            float w = Mathf.Clamp01(wind);
            _cloudScroll += Time.deltaTime * (0.0008f + w * 0.0075f);
            if (_cloudScroll > 1000f) _cloudScroll -= 1000f;
            _domeMat.mainTextureScale = new Vector2(10f, 10f);
            _domeMat.mainTextureOffset = new Vector2(_cloudScroll, _cloudScroll * (0.20f + w * 0.55f));

            float dens = Mathf.Clamp01(intensity);
            float a = Mathf.Lerp(0.40f, 0.80f, dens) * Mathf.Clamp01(fade);
            var tint = Color.Lerp(new Color(0.55f, 0.57f, 0.62f), new Color(0.30f, 0.31f, 0.35f), dens);
            tint.a = a;
            _domeMat.SetColor("_Color", tint);
            if (Time.time >= _nextDomeDiag)
            {
                _nextDomeDiag = Time.time + 6f;
                Plugin.L.LogInfo("dome diag: active=" + _dome.activeSelf + " layer=" + _dome.layer + " vis=" + (_domeRenderer == null ? false : _domeRenderer.isVisible) + " color=" + tint + " cam=" + cam.transform.position.ToString("0"));
            }
        }

        internal void Restore()
        {
            if (!_active) return;
            _active = false;
            if (!_captured) return;
            RenderSettings.fog = _fog;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.ambientIntensity = _ambientIntensity;
            RenderSettings.reflectionIntensity = _reflectionIntensity;
            RenderSettings.ambientLight = _ambientLight;
            if (_sun != null) { try { _sun.intensity = _sunIntensity; } catch { } }
            if (_dome != null) _dome.SetActive(false);
        }
    }

    internal sealed class WetWorld
    {
        private sealed class WetMat
        {
            internal Material Mat;
            internal bool UseSmoothness;
            internal float Original;
        }

        private readonly Dictionary<int, WetMat> _map = new Dictionary<int, WetMat>();
        private float _nextScan;
        private bool _applied;

        internal void Update(Camera cam, float wetness, bool enabled)
        {
            if (!enabled)
            {
                Restore();
                return;
            }
            _applied = true;
            if (Time.time < _nextScan) return;
            _nextScan = Time.time + 2.5f;
            try { Scan(cam, wetness); }
            catch (Exception e) { Plugin.L.LogWarning("wet scan: " + e.Message); }
        }

        private void Scan(Camera cam, float wetness)
        {
            var arr = Resources.FindObjectsOfTypeAll(Il2CppType.Of<Renderer>());
            Vector3 p = cam.transform.position;
            float target = Mathf.Lerp(0.55f, 0.96f, wetness);
            int touched = 0;
            for (int i = 0; i < arr.Length; i++)
            {
                var r = arr[i].TryCast<Renderer>();
                if (r == null) continue;
                if (!r.enabled) continue;
                var go = r.gameObject;
                if (!go.activeInHierarchy) continue;
                var b = r.bounds;
                Vector3 c = b.center;
                float dx = c.x - p.x, dz = c.z - p.z;
                if (dx * dx + dz * dz > 95f * 95f) continue;
                string rn = "";
                try { rn = r.name.ToLowerInvariant(); } catch { }
                if (FoliageName(rn)) continue;
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null) continue;
                    string mn = "";
                    try { mn = mat.name.ToLowerInvariant(); } catch { }
                    if (FoliageName(mn)) continue;
                    var sh = mat.shader;
                    if (sh == null) continue;
                    string sn = sh.name;
                    if (Skip(sn)) continue;
                    int id;
                    try { id = mat.GetInstanceID(); } catch { continue; }
                    bool hasS = mat.HasProperty("_Smoothness");
                    bool hasG = !hasS && mat.HasProperty("_Glossiness");
                    if (!hasS && !hasG) continue;
                    WetMat entry;
                    if (!_map.TryGetValue(id, out entry))
                    {
                        entry = new WetMat();
                        entry.Mat = mat;
                        entry.UseSmoothness = hasS;
                        entry.Original = hasS ? mat.GetFloat("_Smoothness") : mat.GetFloat("_Glossiness");
                        _map[id] = entry;
                    }
                    float v = Mathf.Lerp(entry.Original, target, wetness);
                    if (hasS) mat.SetFloat("_Smoothness", v);
                    else mat.SetFloat("_Glossiness", v);
                    touched++;
                }
            }
            if (touched > 0) Plugin.L.LogInfo("wet scan: materials touched=" + touched + " totalCached=" + _map.Count);
        }

        private static bool FoliageName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            if (n.Contains("tree") || n.Contains("leaf") || n.Contains("foliage")) return true;
            if (n.Contains("bush") || n.Contains("grass") || n.Contains("branch")) return true;
            if (n.Contains("flower") || n.Contains("plant") || n.Contains("bark")) return true;
            if (n.Contains("canopy") || n.Contains("shrub") || n.Contains("pine")) return true;
            return false;
        }

        private static bool Skip(string sn)
        {
            if (sn.IndexOf("Car Paint", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("Sky", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("UI/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("TextMeshPro", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("VolumetricLight", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("Azure", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("PostProcessing", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (sn.IndexOf("Occluded Light", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        internal void Restore()
        {
            if (!_applied) return;
            _applied = false;
            foreach (var kv in _map)
            {
                try
                {
                    var e = kv.Value;
                    if (e.Mat == null) continue;
                    if (e.UseSmoothness) e.Mat.SetFloat("_Smoothness", e.Original);
                    else e.Mat.SetFloat("_Glossiness", e.Original);
                }
                catch { }
            }
            _map.Clear();
            Plugin.L.LogInfo("wet materials restored");
        }
    }

    internal sealed class WetReflection
    {
        private Cubemap _cube;
        private Texture _origCustom;
        private float _origIntensity;
        private int _origBounces;
        private UnityEngine.Rendering.DefaultReflectionMode _origMode;
        private bool _modeCaptured;
        private bool _captured;
        private bool _active;
        private float _next;
        private int _frames;
        private bool _logged;
        private Camera _capCam;

        private void EnsureCaptureCamera()
        {
            if (_capCam != null && _capCam.gameObject != null) return;
            var go = new GameObject("RoninReflectionCam");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var c = go.AddComponent<Camera>();
            c.enabled = false;
            c.cameraType = CameraType.Preview;
            c.clearFlags = CameraClearFlags.Skybox;
            c.allowHDR = false;
            c.allowMSAA = false;
            c.useOcclusionCulling = false;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 2500f;
            c.depthTextureMode = UnityEngine.DepthTextureMode.None;
            _capCam = c;
        }

        internal void Update(Camera cam, float fade, bool enabled, float reflectionBoost)
        {
            if (!enabled || fade < 0.15f)
            {
                Restore();
                return;
            }
            if (!_captured)
            {
                _origCustom = RenderSettings.customReflectionTexture;
                _origIntensity = RenderSettings.reflectionIntensity;
                _origBounces = RenderSettings.reflectionBounces;
                _captured = true;
            }
            _active = true;
            RenderSettings.reflectionIntensity = Mathf.Lerp(_origIntensity, 1.10f * Mathf.Max(0.1f, reflectionBoost), fade);
            if (!_modeCaptured)
            {
                _modeCaptured = true;
                try
                {
                    _origMode = RenderSettings.defaultReflectionMode;
                    RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                    Plugin.L.LogInfo("reflection mode: " + _origMode + " -> Custom");
                }
                catch (Exception e) { Plugin.L.LogWarning("reflection mode: " + e.Message); }
            }

            if (Time.time < _next) return;
            _next = Time.time + 3.5f;
            try
            {
                int mask = 0;
                try { mask = cam.cullingMask; } catch { }
                if (mask == 0) return;
                EnsureCaptureCamera();
                if (_cube == null) _cube = new Cubemap(128, TextureFormat.RGBAHalf, true);
                _capCam.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
                _capCam.fieldOfView = cam.fieldOfView;
                _capCam.cullingMask = mask;
                _capCam.RenderToCubemap(_cube);
                if (!CubeUsable(_cube)) return;
                RenderSettings.customReflection = _cube;
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                _frames++;
                if (!_logged)
                {
                    _logged = true;
                    int probes = 0;
                    try { probes = Resources.FindObjectsOfTypeAll(Il2CppType.Of<ReflectionProbe>()).Length; } catch { }
                    Plugin.L.LogInfo("wet reflection: path=" + cam.actualRenderingPath + " probes=" + probes + " customReflection=" + (_cube != null));
                }
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("cubemap capture: " + e.Message);
            }
        }

        private static bool CubeUsable(Cubemap cube)
        {
            try
            {
                var px = cube.GetPixels(CubemapFace.PositiveX);
                if (px == null || px.Length == 0) return false;
                float sum = 0f;
                int n = px.Length;
                int step = 0;
                for (int i = 0; i < n; i += 7)
                {
                    sum += (px[i].r + px[i].g + px[i].b) / 3f;
                    step++;
                }
                float avg = sum / Mathf.Max(1, step);
                if (avg > 0.88f)
                {
                    Plugin.L.LogWarning("cubemap too bright (avg=" + avg.ToString("0.00") + "), skipped");
                    return false;
                }
                return true;
            }
            catch { return true; }
        }

        internal void Restore()
        {
            if (!_active) return;
            _active = false;
            if (!_captured) return;
            try
            {
                RenderSettings.customReflectionTexture = _origCustom;
                RenderSettings.reflectionIntensity = _origIntensity;
                RenderSettings.reflectionBounces = _origBounces;
                if (_modeCaptured)
                {
                    RenderSettings.defaultReflectionMode = _origMode;
                    _modeCaptured = false;
                }
            }
            catch { }
            if (_cube != null) { try { UnityEngine.Object.Destroy(_cube); } catch { } _cube = null; }
        }
    }

    internal sealed class RainAudio
    {
        private GameObject _root;
        private AudioSource _light;
        private AudioSource _medium;
        private AudioSource _heavy;
        private AudioSource _own;
        private AudioClip _lightClip;
        private AudioClip _mediumClip;
        private AudioClip _heavyClip;
        private AudioClip _thunderClip;
        private AudioSource _thunderSource;
        private float _nextAcquire;
        private AzureSkyEffects _fx;
        private bool _acquired;
        private readonly System.Collections.Generic.List<AudioLowPassFilter> _filters = new System.Collections.Generic.List<AudioLowPassFilter>();

        private void EnsureRoot()
        {
            if (_root != null && _root.gameObject != null) return;
            _root = new GameObject("RoninRainAudio");
            UnityEngine.Object.DontDestroyOnLoad(_root);
        }

        private AudioSource NewSource(string name, AudioClip clip, float volume)
        {
            EnsureRoot();
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.ignoreListenerPause = true;
            src.volume = volume;
            src.clip = clip;
            var lp = child.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
            lp.lowpassResonanceQ = 1f;
            _filters.Add(lp);
            src.Play();
            return src;
        }

        internal void Update(float fade, float volume, float intensity, float shelter)
        {
            if (!_acquired || Time.time >= _nextAcquire)
            {
                _nextAcquire = Time.time + 8f;
                Acquire();
            }

            float s = Mathf.Clamp01(shelter);
            float indoor = 0.55f + 0.45f * s;
            float cutoff = 900f * Mathf.Pow(24f, s);
            for (int i = 0; i < _filters.Count; i++)
            {
                try
                {
                    if (_filters[i] == null) continue;
                    _filters[i].cutoffFrequency = cutoff;
                }
                catch { }
            }

            float master = fade * volume * indoor;
            if (_light != null) _light.volume = master * 0.32f;
            if (_medium != null) _medium.volume = master * 0.62f;
            if (_heavy != null) _heavy.volume = master * 0.80f * Mathf.Clamp01((intensity - 0.45f) * 2.2f);
            if (_own != null) _own.volume = master * 0.60f;
        }

        private static AudioClip TryClip(AudioSource src)
        {
            if (src == null) return null;
            try
            {
                var clip = src.clip;
                if (clip == null) return null;
                if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
                return clip.loadState == AudioDataLoadState.Loaded ? clip : null;
            }
            catch { return null; }
        }

        private void Acquire()
        {
            _acquired = true;
            try
            {
                if (_fx != null)
                {
                    try { if (_fx.gameObject == null) _fx = null; }
                    catch { _fx = null; }
                }
                if (_fx == null) _fx = Native.FindEffects();
            }
            catch { _fx = null; }

            if (_fx != null)
            {
                if (_lightClip == null) _lightClip = TryClip(_fx.rainLight);
                if (_mediumClip == null) _mediumClip = TryClip(_fx.rainMedium);
                if (_heavyClip == null) _heavyClip = TryClip(_fx.rainHeavy);
            }

            if (_light == null && _lightClip != null)
            {
                _light = NewSource("rain_light_loop", _lightClip, 0f);
                Plugin.L.LogInfo("rain loop started (light)");
            }
            if (_medium == null && _mediumClip != null)
            {
                _medium = NewSource("rain_medium_loop", _mediumClip, 0f);
                Plugin.L.LogInfo("rain loop started (medium)");
            }
            if (_heavy == null && _heavyClip != null)
            {
                _heavy = NewSource("rain_heavy_loop", _heavyClip, 0f);
                Plugin.L.LogInfo("rain loop started (heavy)");
            }

            if (_light == null && _medium == null && _heavy == null)
            {
                EnsureOwn();
            }
        }

        private void EnsureOwn()
        {
            if (_own != null) return;
            var clip = Procedural.RainLoop(6f);
            _own = NewSource("rain_generated_loop", clip, 0f);
            Plugin.L.LogInfo("rain loop started (generated)");
        }

        internal void Thunder(Vector3 pos, float fade, bool enabled)
        {
            if (!enabled || fade < 0.2f) return;
            try
            {
                if (_fx != null)
                {
                    var list = _fx.thunderSettingsList;
                    if (list != null && list.Count > 0)
                    {
                        int idx = UnityEngine.Random.Range(0, list.Count);
                        _fx.InstantiateThunderEffect(idx, pos);
                        Plugin.L.LogInfo("thunder (native) idx=" + idx);
                        return;
                    }
                }
                if (_thunderClip == null)
                {
                    _thunderClip = Procedural.ThunderClip(4.5f);
                    var go = new GameObject("RoninThunderAudio");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _thunderSource = go.AddComponent<AudioSource>();
                    _thunderSource.playOnAwake = false;
                    _thunderSource.spatialBlend = 0f;
                    _thunderSource.volume = 0.8f;
                }
                if (_thunderSource != null)
                {
                    _thunderSource.transform.position = pos;
                    _thunderSource.PlayOneShot(_thunderClip, 0.85f * fade);
                    Plugin.L.LogInfo("thunder (procedural)");
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("thunder: " + e.Message); }
        }
    }
}