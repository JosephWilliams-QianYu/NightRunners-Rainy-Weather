using System;
using UnityEngine;

namespace Ronin.Rain
{
    public class RainDriver : MonoBehaviour
    {
        public RainDriver(IntPtr ptr) : base(ptr) { }

        private float _fade;
        private float _target;
        private bool _panel;
        private bool _panelCursorSaved;
        private CursorLockMode _savedLock;
        private bool _savedVisible;

        private Vector3 _lastCamPos;
        private Vector3 _camVel;

        private readonly RainParticles _particles = new RainParticles();
        private readonly RainMeshRain _meshRain = new RainMeshRain();
        private readonly Atmosphere _atmos = new Atmosphere();
        private readonly WetWorld _wet = new WetWorld();
        private readonly CarWet _carWet = new CarWet();
        private readonly CarGlass _carGlass = new CarGlass();
        private readonly TireSpray _tireSpray = new TireSpray();
        private readonly WetReflection _refl = new WetReflection();
        private readonly RainAudio _audio = new RainAudio();
        private readonly LensRain _lensRain = new LensRain();
        private readonly WetGrip _grip = new WetGrip();

        private float _nextGround;
        private float _nextShelterCheck;
        private float _shelter = 1f;
        private float _shelterTarget = 1f;
        private float _groundY;
        private float _thunderTimer = 18f;
        private bool _wasActive;
        private string _status = "";
        private float _keyGuard;
        private int _panelIndex;
        private float _panelKeyGuard;
        private int _holdKind;
        private float _holdNext;
        private bool _fastStep;

        internal static int RenderLayer = 0;
        private static int _layerDiag;
        private float _nextLayerProbe;
        private Camera _pickCam;
        private float _nextCamPick;
        private string _lastCamName = "";
        private int _lastShelterKind = -1;
        private int _canopyStreak;
        private bool _onFoot;
        private float _splashScale = 1f;
        private string _sceneName = "";
        private float _nextSceneCheck;
        private bool _sceneLogged;
        private bool _terrainLogged;
        private float _nextTerrainScan = 20f;
        private bool _debugHud;
        private float _lastSpeed;
        private float _yawRate;
        private string _carCamName = "";
        private Vector3 _lastCamFwd;

        private const int RowCount = 8;

        private void Awake()
        {
            _target = Plugin.Enabled.Value ? 1f : 0f;
            _fade = _target;
            Plugin.L.LogInfo("driver awake, target=" + _target);
        }

        private void Update()
        {
            try
            {
                if (_panel) HandlePanelInput();
                if (Time.unscaledTime < _keyGuard) return;

                if (Input.GetKeyDown(ParseKey(Plugin.ToggleKey.Value, KeyCode.F8)))
                {
                    _keyGuard = Time.unscaledTime + 0.4f;
                    _target = _target > 0.5f ? 0f : 1f;
                    Plugin.L.LogInfo("rain toggled -> " + _target);
                    return;
                }
                if (Input.GetKeyDown(ParseKey(Plugin.PanelKey.Value, KeyCode.F6)))
                {
                    _keyGuard = Time.unscaledTime + 0.4f;
                    _panel = !_panel;
                    Plugin.L.LogInfo("panel " + (_panel ? "open" : "close") + " rows=" + RowCount);
                    if (_panel)
                    {
                        _savedLock = Cursor.lockState;
                        _savedVisible = Cursor.visible;
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                        _panelCursorSaved = true;
                    }
                    else if (_panelCursorSaved)
                    {
                        Cursor.lockState = _savedLock;
                        Cursor.visible = _savedVisible;
                        _panelCursorSaved = false;
                    }
                    return;
                }
                if (Input.GetKeyDown(ParseKey(Plugin.ThunderKey.Value, KeyCode.F9)))
                {
                    _keyGuard = Time.unscaledTime + 0.4f;
                    Plugin.Thunder.Value = !Plugin.Thunder.Value;
                    Plugin.L.LogInfo("thunder -> " + Plugin.Thunder.Value);
                    return;
                }
                if (Input.GetKeyDown(ParseKey(Plugin.IntensityKey.Value, KeyCode.F10)))
                {
                    _keyGuard = Time.unscaledTime + 0.4f;
                    CycleIntensity();
                    return;
                }
                if (Input.GetKeyDown(KeyCode.BackQuote))
                {
                    _keyGuard = Time.unscaledTime + 0.4f;
                    _debugHud = !_debugHud;
                    Plugin.L.LogInfo("debug hud -> " + _debugHud);
                    return;
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("input: " + e.Message); }
        }

        private static readonly float[] IntensityPresets = new float[] { 0.3f, 0.55f, 0.8f, 1f };

        private static int IntensityLevel(float v)
        {
            if (v < 0.425f) return 0;
            if (v < 0.675f) return 1;
            if (v < 0.9f) return 2;
            return 3;
        }

        private static string IntensityLabel(float v)
        {
            switch (IntensityLevel(v))
            {
                case 0: return "小雨";
                case 1: return "中雨";
                case 2: return "大雨";
                default: return "暴雨";
            }
        }

        private static void CycleIntensityDirection(int dir)
        {
            float cur = Plugin.Intensity.Value;
            int best = 0;
            float bestDiff = 999f;
            for (int i = 0; i < IntensityPresets.Length; i++)
            {
                float d = Mathf.Abs(IntensityPresets[i] - cur);
                if (d < bestDiff) { bestDiff = d; best = i; }
            }
            int next = (best + dir + IntensityPresets.Length) % IntensityPresets.Length;
            Plugin.Intensity.Value = IntensityPresets[next];
            Plugin.L.LogInfo("rain intensity -> " + IntensityPresets[next]);
        }

        private static void CycleIntensity()
        {
            CycleIntensityDirection(1);
        }

        private static int SafeMask(Camera c) { try { return c.cullingMask; } catch { return -1; } }

        private static bool InLoadedScene(Camera c)
        {
            try
            {
                var sc = c.gameObject.scene;
                return sc.IsValid() && sc.isLoaded;
            }
            catch { return false; }
        }

        private Camera PickCamera()
        {
            if (_pickCam != null && Time.time < _nextCamPick) return _pickCam;
            _nextCamPick = Time.time + 2f;

            try
            {
                var live = Camera.allCameras;
                Camera best = null;
                int bestScore = int.MinValue;
                for (int i = 0; i < live.Length; i++)
                {
                    var c = live[i];
                    if (c == null) continue;
                    int mask = SafeMask(c);
                    if (mask == 0) continue;
                    int bits = 0;
                    for (int b = 0; b < 32; b++) if ((mask & (1 << b)) != 0) bits++;
                    string nm = "";
                    try { nm = c.name.ToLowerInvariant(); } catch { }
                    int score = bits * 1000;
                    if (nm.Contains("fps_world") || nm.Contains("fpsworld")) score += 8000000;
                    else if (nm.Contains("tps_player") || nm.Contains("playercam") || nm.Contains("maincamera")) score += 4000000;
                    if (nm.Contains("ui") || nm.Contains("top camera") || nm.Contains("3d_ui")
                        || nm.Contains("vhs") || nm.Contains("loading") || nm.Contains("overlay")
                        || nm.Contains("preview") || nm.Contains("reflection"))
                        score -= 5000000;
                    try { score += (int)c.depth * 10; } catch { }
                    if (score > bestScore) { bestScore = score; best = c; }
                }
                if (best != null && bestScore > 0)
                {
                    ChooseCamera(best);
                    return best;
                }
            }
            catch { }

            try
            {
                var cams = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Camera>());
                for (int i = 0; i < cams.Length; i++)
                {
                    var c = cams[i].TryCast<Camera>();
                    if (c == null) continue;
                    if (!InLoadedScene(c)) continue;
                    string nm = "";
                    try { nm = c.name.ToLowerInvariant(); } catch { }
                    if (!(nm.Contains("photo"))) continue;
                    if (!c.isActiveAndEnabled) continue;
                    if (SafeMask(c) == 0) continue;
                    ChooseCamera(c);
                    return c;
                }
            }
            catch { }

            try
            {
                var main = Camera.main;
                if (main != null && InLoadedScene(main))
                {
                    string mn = "";
                    try { mn = main.name.ToLowerInvariant(); } catch { }
                    if ((mn.Contains("main") || mn.Contains("game") || mn.Contains("play") || mn.Contains("tps"))
                        && SafeMask(main) != 0)
                    {
                        ChooseCamera(main);
                        return main;
                    }
                }
            }
            catch { }

            Camera fallback = null;
            int fallbackScore = int.MinValue;
            try
            {
                var all = Camera.allCameras;
                for (int i = 0; i < all.Length; i++)
                {
                    var c = all[i];
                    if (c == null) continue;
                    int mask = SafeMask(c);
                    if (mask == 0) continue;
                    int bits = 0;
                    for (int b = 0; b < 32; b++) if ((mask & (1 << b)) != 0) bits++;
                    string nm = "";
                    try { nm = c.name.ToLowerInvariant(); } catch { }
                    int score = bits * 100;
                    if (nm.Contains("ui") || nm.Contains("top camera") || nm.Contains("3d_ui")
                        || nm.Contains("vhs") || nm.Contains("loading") || nm.Contains("overlay"))
                        score -= 5000000;
                    if (score > fallbackScore) { fallbackScore = score; fallback = c; }
                }
            }
            catch { }
            if (fallback != null)
            {
                ChooseCamera(fallback);
                return fallback;
            }
            return null;
        }

        private void ChooseCamera(Camera c)
        {
            _pickCam = c;
            string nm = "";
            try { nm = c.name; } catch { }
            if (nm != _lastCamName)
            {
                _lastCamName = nm;
                Plugin.L.LogInfo("camera -> " + nm + " pos=" + c.transform.position.ToString("0.0") +
                    " mask=0x" + SafeMask(c).ToString("X8") + " enabled=" + c.enabled);
                try
                {
                    var all = Camera.allCameras;
                    string list = "";
                    for (int i = 0; i < all.Length; i++)
                    {
                        var cc = all[i];
                        if (cc == null) continue;
                        string tn = "screen";
                        try { if (cc.targetTexture != null) tn = "RT"; } catch { }
                        int d = 0; try { d = (int)cc.depth; } catch { }
                        list += cc.name + "[en=" + cc.enabled + ",mask=0x" + SafeMask(cc).ToString("X8") + ",d=" + d + "," + tn + "] ";
                    }
                    Plugin.L.LogInfo("all cameras: " + list);
                }
                catch (Exception e) { Plugin.L.LogWarning("camera list: " + e.Message); }
            }
        }

        private void RefreshSceneName()
        {
            if (Time.time < _nextSceneCheck) return;
            _nextSceneCheck = Time.time + 1f;
            try
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                string n = sc.name;
                if (n != _sceneName)
                {
                    _sceneName = n;
                    Plugin.L.LogInfo("active scene: " + n + " handle=" + sc.handle);
                }
            }
            catch (Exception e)
            {
                if (!_sceneLogged) { _sceneLogged = true; Plugin.L.LogWarning("scene read: " + e.Message); }
            }
        }

        private void UpdateRenderLayer(Camera cam)
        {
            int mask = SafeMask(cam);
            if (mask > 0)
            {
                for (int i = 0; i < 32; i++)
                {
                    if ((mask & (1 << i)) != 0) { RenderLayer = i; break; }
                }
            }
            if (_layerDiag < 3)
            {
                _layerDiag++;
                Plugin.L.LogInfo("rain layer=" + RenderLayer + " mask=0x" + mask.ToString("X8"));
            }
        }

        private void LateUpdate()
        {
            EnforceCursor();
            try
            {
                float dt = Time.unscaledDeltaTime;
                _fade = Mathf.MoveTowards(_fade, _target > 0.5f ? 1f : 0f, dt * (_target > 0.5f ? 1.4f : 1.8f));

                if (_fade <= 0.002f)
                {
                    if (_wasActive)
                    {
                        _wasActive = false;
                        _particles.Stop();
                        _meshRain.Stop();
                        _atmos.Restore();
                        _wet.Restore();
                        _carWet.Restore();
                        _refl.Restore();
                        _grip.ForceRestore();
                        _audio.Update(0f, 0f, 0f, 0f);
                        _lensRain.Stop();
                        _carWet.Restore();
                        Plugin.L.LogInfo("rain scene off");
                    }
                    return;
                }

                var cam = PickCamera();
                if (cam == null) return;
                UpdateRenderLayer(cam);
                RefreshSceneName();

                Vector3 p = cam.transform.position;
                if (dt > 0.0001f) _camVel = (p - _lastCamPos) / dt;
                _lastCamPos = p;

                Vector3 fwdNow = cam.transform.forward;
                if (dt > 0.001f && _lastCamFwd.sqrMagnitude > 0.01f)
                {
                    float ang = Vector3.SignedAngle(_lastCamFwd, fwdNow, Vector3.up);
                    float rawYaw = ang / dt;
                    _yawRate = Mathf.Lerp(_yawRate, Mathf.Abs(rawYaw) < 2.5f ? 0f : rawYaw, 0.10f);
                }
                _lastCamFwd = fwdNow;

                if (Time.time >= _nextGround)
                {
                    _nextGround = Time.time + 0.3f;
                    _groundY = SampleGround(p);
                }
                if (Time.time >= _nextShelterCheck)
                {
                    _nextShelterCheck = Time.time + 0.35f;
                    int kind = ProbeShelter(p);
                    if (kind == 1)
                    {
                        _canopyStreak++;
                        if (_canopyStreak < 2) kind = 0;
                    }
                    else
                    {
                        _canopyStreak = 0;
                    }
                    _shelterTarget = kind == 0 ? 1f : 0f;
                    if (kind != _lastShelterKind)
                    {
                        _lastShelterKind = kind;
                        Plugin.L.LogInfo("shelter kind=" + kind + " scene=" + _sceneName + " pos=" + p.ToString("0.0"));
                    }
                }
                _shelter = Mathf.MoveTowards(_shelter, _shelterTarget, dt * 3.2f);
                float eff = _fade * _shelter;
                bool openAir = _shelter > 0.9f;

                _wasActive = true;
                float camHeight = p.y - _groundY;
                if (camHeight < 2.15f) _onFoot = true;
                else if (camHeight > 2.45f) _onFoot = false;
                _splashScale = Mathf.MoveTowards(_splashScale, _onFoot ? 1.8f : 1f, dt * 2.5f);

                float intensity = Plugin.Intensity.Value;
                int lvl = IntensityLevel(intensity);
                float autoFog = lvl == 0 ? 0.02f : (lvl == 1 ? 0.03f : (lvl == 2 ? 0.04f : 0.05f));
                float autoWind = lvl <= 1 ? intensity : 0.70f;
                bool autoMist = lvl >= 2;
                bool firstPerson = false;
                try { firstPerson = _lastCamName.ToLowerInvariant().Contains("fps"); } catch { }
                _particles.Update(transform, cam, eff, intensity, autoWind, openAir, _groundY, Plugin.DropSize.Value, autoMist && openAir, RenderLayer, _splashScale, firstPerson ? 3.6f : 0.8f);
                _meshRain.Update(cam, dt, eff, intensity, autoWind, Plugin.DropSize.Value, Plugin.UseMeshRain.Value, RenderLayer, _camVel);
                _atmos.Apply(cam, eff, autoFog, true, transform, intensity, autoWind);
                _wet.Update(cam, Plugin.Wetness.Value, openAir);
                _grip.Update(_fade, intensity, openAir, Plugin.WetGripOn.Value, Plugin.WetGrip.Value, Plugin.WetGripFront.Value);
                _lastSpeed = _camVel.magnitude * 3.6f;
                float carWet = Plugin.CarWetStrength.Value;
                float reflBoost = (!firstPerson && carWet > 0.01f) ? Mathf.Lerp(1f, 1.30f, carWet) : 1f;
                _refl.Update(cam, eff, openAir, reflBoost);
                _audio.Update(_fade, Plugin.Volume.Value, intensity, _shelter);
                bool carCamChanged = false;
                try { string cn = cam.name; carCamChanged = cn != _carCamName; _carCamName = cn; } catch { }
                _carWet.Update(cam, eff, !firstPerson, _lastSpeed, carWet, intensity, transform, RenderLayer, carCamChanged);
                _tireSpray.Update(cam, _lastSpeed, intensity, eff, openAir, transform, RenderLayer);
                // first-person windshield droplets disabled by request
                _lensRain.Update(_lastSpeed, intensity, eff, firstPerson);

                if (Plugin.Thunder.Value && openAir)
                {
                    _thunderTimer -= dt;
                    if (_thunderTimer <= 0f)
                    {
                        _thunderTimer = Plugin.ThunderInterval.Value * UnityEngine.Random.Range(0.55f, 1.65f);
                        Vector3 strike = p + new Vector3(UnityEngine.Random.Range(-450f, 450f), UnityEngine.Random.Range(60f, 200f), UnityEngine.Random.Range(-450f, 450f));
                        _audio.Thunder(strike, _fade, true);
                    }
                }

                if (Time.frameCount % 120 == 0)
                {
                    _status = string.Format("淡入 {0:0.00}   遮蔽 {1:0.00}   雨滴 {2}   FPS {3:0}", _fade, _shelter, _meshRain.ActiveDrops, 1f / Mathf.Max(0.0001f, Time.smoothDeltaTime));
                }
            }
            catch (Exception e)
            {
                Plugin.L.LogError("rain update: " + e);
                _target = 0f;
            }
        }

        private void ScanTerrainBounds(Vector3 camPos)
        {
            try
            {
                var arr = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Renderer>());
                float minY = float.MaxValue, maxY = float.MinValue;
                float minX = float.MaxValue, maxX = float.MinValue;
                float minZ = float.MaxValue, maxZ = float.MinValue;
                int counted = 0;
                for (int i = 0; i < arr.Length; i++)
                {
                    var r = arr[i].TryCast<Renderer>();
                    if (r == null) continue;
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var b = r.bounds;
                    if (b.size.x < 60f && b.size.z < 60f) continue;
                    if (b.size.y > 400f) continue;
                    if ((b.center - camPos).sqrMagnitude > 1500f * 1500f) continue;
                    counted++;
                    if (b.min.y < minY) minY = b.min.y;
                    if (b.max.y > maxY) maxY = b.max.y;
                    if (b.min.x < minX) minX = b.min.x;
                    if (b.max.x > maxX) maxX = b.max.x;
                    if (b.min.z < minZ) minZ = b.min.z;
                    if (b.max.z > maxZ) maxZ = b.max.z;
                }
                if (counted > 0)
                {
                    _terrainLogged = true;
                    Plugin.L.LogInfo("terrain bounds: chunks=" + counted +
                        " Y[" + minY.ToString("0.0") + " .. " + maxY.ToString("0.0") + "] span=" + (maxY - minY).ToString("0.0") +
                        "m  X[" + minX.ToString("0") + " .. " + maxX.ToString("0") + "] Z[" + minZ.ToString("0") + " .. " + maxZ.ToString("0") + "]" +
                        "  camY=" + camPos.y.ToString("0.0"));
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("terrain scan: " + e.Message); }
        }

        private void EnforceCursor()
        {
            if (!_panel) return;
            try
            {
                if (!Cursor.visible) Cursor.visible = true;
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            }
            catch { }
        }

        private int ProbeShelter(Vector3 p)
        {
            try
            {
                bool enclosedScene = _sceneName.IndexOf("garage", StringComparison.OrdinalIgnoreCase) >= 0
                    || _sceneName.IndexOf("storage", StringComparison.OrdinalIgnoreCase) >= 0
                    || _sceneName.IndexOf("menu", StringComparison.OrdinalIgnoreCase) >= 0;
                if (enclosedScene) return 2;

                int hits = 0;
                for (int i = 0; i < 5; i++)
                {
                    Vector3 off = Vector3.zero;
                    if (i == 1) off = Vector3.right * 2.5f;
                    else if (i == 2) off = Vector3.left * 2.5f;
                    else if (i == 3) off = Vector3.forward * 2.5f;
                    else if (i == 4) off = Vector3.back * 2.5f;
                    RaycastHit hit;
                    if (!Physics.Raycast(p + Vector3.up * 0.5f + off, Vector3.up, out hit, 9f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.collider == null) continue;
                    try { if (hit.collider.attachedRigidbody != null) continue; } catch { }
                    if (hit.normal.y > -0.4f) continue;
                    if (hit.distance > 7f) continue;
                    hits++;
                }
                return hits == 5 ? 1 : 0;
            }
            catch { }
            return 0;
        }

        private float SampleGround(Vector3 p)
        {
            try
            {
                var hits = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 90f);
                if (hits != null)
                {
                    float best = float.MinValue;
                    for (int i = 0; i < hits.Length; i++)
                    {
                        var h = hits[i];
                        if (h.collider == null) continue;
                        try { if (h.collider.attachedRigidbody != null) continue; } catch { }
                        try { if (h.collider.TryCast<CapsuleCollider>() != null) continue; } catch { }
                        if (h.point.y > best) best = h.point.y;
                    }
                    if (best > float.MinValue) return best;
                }
            }
            catch { }
            return p.y - 1.6f;
        }

        private static KeyCode ParseKey(string s, KeyCode fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            try { return (KeyCode)Enum.Parse(typeof(KeyCode), s.Trim(), true); }
            catch { return fallback; }
        }

        private void HandlePanelInput()
        {
            bool upDown = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Keypad8);
            bool upHeld = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.Keypad8);
            bool dnDown = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Keypad2);
            bool dnHeld = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Keypad2);
            bool lfDown = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Keypad4);
            bool lfHeld = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.Keypad4);
            bool rtDown = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Keypad6);
            bool rtHeld = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.Keypad6);
            bool enter = Input.GetKeyDown(KeyCode.KeypadEnter);

            HoldStep(1, upDown, upHeld, 0.40f, 0.12f);
            HoldStep(2, dnDown, dnHeld, 0.40f, 0.12f);
            HoldStep(3, lfDown, lfHeld, 0.32f, 0.055f);
            HoldStep(4, rtDown, rtHeld, 0.32f, 0.055f);

            if (enter && Time.unscaledTime >= _panelKeyGuard)
            {
                _panelKeyGuard = Time.unscaledTime + 0.2f;
                ToggleRow();
            }
        }

        private void HoldStep(int kind, bool pressed, bool held, float firstDelay, float repeat)
        {
            if (pressed)
            {
                _holdKind = kind;
                _holdNext = Time.unscaledTime + firstDelay;
                ApplyStep(kind);
                return;
            }
            if (held && _holdKind == kind)
            {
                if (Time.unscaledTime >= _holdNext)
                {
                    _holdNext = Time.unscaledTime + repeat;
                    _fastStep = true;
                    ApplyStep(kind);
                    _fastStep = false;
                }
                return;
            }
            if (!held && _holdKind == kind) _holdKind = 0;
        }

        private void ApplyStep(int kind)
        {
            if (kind == 1) { _panelIndex = (_panelIndex - 1 + RowCount) % RowCount; return; }
            if (kind == 2) { _panelIndex = (_panelIndex + 1) % RowCount; return; }
            float dir = kind == 4 ? 1f : -1f;
            switch (_panelIndex)
            {
                case 1: CycleIntensityDirection(dir > 0f ? 1 : -1); break;
                case 2: Plugin.DropSize.Value = Mathf.Clamp(Plugin.DropSize.Value + dir * 0.05f, 0.2f, 3f); break;
                case 3: Plugin.Wetness.Value = Mathf.Clamp(Plugin.Wetness.Value + dir * 0.02f, 0f, 1f); break;
                case 4: Plugin.Volume.Value = Mathf.Clamp(Plugin.Volume.Value + dir * 0.02f, 0f, 1f); break;
                case 6: Plugin.DropOpacity.Value = Mathf.Clamp(Plugin.DropOpacity.Value + dir * 0.02f, 0.02f, 0.6f); break;
            }
        }

        private void ToggleRow()
        {
            switch (_panelIndex)
            {
                case 0: _target = _target > 0.5f ? 0f : 1f; Plugin.L.LogInfo("panel toggle row=0 -> target=" + _target); break;
                case 5: Plugin.Thunder.Value = !Plugin.Thunder.Value; Plugin.L.LogInfo("panel toggle row=5 thunder=" + Plugin.Thunder.Value); break;
                case 7: Plugin.WetGripOn.Value = !Plugin.WetGripOn.Value; Plugin.L.LogInfo("panel toggle row=7 wetgrip=" + Plugin.WetGripOn.Value); break;
            }
        }

        private static Font _cjkFont;
        private static GUIStyle _label;
        private static bool _fontTried;

        private static void EnsureStyle()
        {
            if (_label != null) return;
            if (!_fontTried)
            {
                _fontTried = true;
                try
                {
                    _cjkFont = Font.CreateDynamicFontFromOSFont(new string[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Noto Sans CJK SC", "Arial Unicode MS" }, 13);
                }
                catch (Exception e) { Plugin.L.LogWarning("cjk font: " + e.Message); }
            }
            _label = new GUIStyle(GUI.skin.label);
            if (_cjkFont != null) _label.font = _cjkFont;
            _label.fontSize = 13;
            _label.richText = true;
            _label.wordWrap = false;
            _label.clipping = TextClipping.Clip;
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _bgTex.SetPixel(0, 0, new Color(0.03f, 0.035f, 0.05f, 0.86f));
                _bgTex.Apply();
                _bgTex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
        }

        private static Texture2D _bgTex;

        private static void Backdrop(Rect r)
        {
            if (_bgTex == null) return;
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, _bgTex);
            GUI.color = old;
        }

        private void L(string s) { GUILayout.Label(s, _label, GUILayout.Height(22f)); }

        private static string OnOff(bool v) { return v ? "开" : "关"; }

        private string Row(int i)
        {
            string mark = (i == _panelIndex) ? "> " : "   ";
            switch (i)
            {
                case 0: return mark + "雨天场景      " + (_target > 0.5f ? "开" : "关");
                case 1: return mark + "雨量          " + IntensityLabel(Plugin.Intensity.Value) + " " + Plugin.Intensity.Value.ToString("0.00") + "   (F10 预设)";
                case 2: return mark + "雨丝粗细      " + Plugin.DropSize.Value.ToString("0.00");
                case 3: return mark + "路面湿度      " + Plugin.Wetness.Value.ToString("0.00");
                case 4: return mark + "雨声音量      " + Plugin.Volume.Value.ToString("0.00");
                case 5: return mark + "雷电          " + OnOff(Plugin.Thunder.Value) + "   (F9)";
                case 6: return mark + "雨丝亮度      " + Plugin.DropOpacity.Value.ToString("0.00");
                case 7: return mark + "雨天抓地      " + OnOff(Plugin.WetGripOn.Value);
            }
            return mark;
        }

        private void DrawHud()
        {
            try
            {
                EnsureStyle();
                string camName = "?";
                int camMask = 0;
                try
                {
                    if (_pickCam != null) { camName = _pickCam.name; camMask = SafeMask(_pickCam); }
                }
                catch { }
                var hudRect = new Rect(20f, 64f, 660f, 252f);
                Backdrop(hudRect);
                GUILayout.BeginArea(hudRect, GUI.skin.box);
                L("<b>RAIN DEBUG (`)</b>");
                L("camera=" + camName + "  mask=0x" + camMask.ToString("X8") + "  scene=" + _sceneName);
                L("rainLayer=" + RenderLayer + "  meshLayer=" + _meshRain.LastLayer + "  meshVis=" + _meshRain.LastVisible + "  drops=" + _meshRain.ActiveDrops);
                L("fade=" + _fade.ToString("0.00") + "  shelter=" + _shelter.ToString("0.00") + "  kind=" + _lastShelterKind + "  intensity=" + Plugin.Intensity.Value.ToString("0.00"));
                L("speed=" + _lastSpeed.ToString("0") + " km/h  meshRain=" + Plugin.UseMeshRain.Value + "  splashes=" + Plugin.Splashes.Value);
                L("pos=(" + _lastCamPos.x.ToString("0.0") + ", " + _lastCamPos.y.ToString("0.0") + ", " + _lastCamPos.z.ToString("0.0") + ")  yaw=" + _yawRate.ToString("0"));
                L("grip: on=" + Plugin.WetGripOn.Value + "  rear=" + _grip.Factor.ToString("0.000") + "  front=" + _grip.FrontFactor.ToString("0.000") + "  wheels=" + _grip.WheelCount);
                L("grip probe: " + _grip.ProbeText);
                GUILayout.EndArea();
            }
            catch { }
        }

        private void OnGUI()
        {
            _lensRain.DrawGui();
            if (_debugHud) DrawHud();
            if (!_panel) return;
            EnforceCursor();
            try
            {
                EnsureStyle();
                float panelW = 470f;
                float panelH = 420f;
                float panelX = Mathf.Max(20f, Screen.width - panelW - 24f);
                var panelRect = new Rect(panelX, 64f, panelW, panelH);
                Backdrop(panelRect);
                GUILayout.BeginArea(panelRect, GUI.skin.box);
                L("<b>夜行 · 雨天模组  v" + Plugin.BuildTag + "  (Night Runners Weather)</b>");
                L("F6 关闭    ↑↓ 选择    ←→ 调整    小键盘Enter 开关");
                L("F8 雨天    F9 雷电    F10 雨量    ` 调试");
                GUILayout.Space(6f);
                for (int i = 0; i < RowCount; i++) L(Row(i));
                GUILayout.Space(6f);
                L(_status);
                GUILayout.EndArea();
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("gui: " + e.Message);
                _panel = false;
            }
        }
    }
}
