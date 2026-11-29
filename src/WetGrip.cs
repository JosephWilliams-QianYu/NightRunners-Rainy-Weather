using System;
using UnityEngine;

namespace Ronin.Rain
{
    /// <summary>
    /// Wet road grip. Two levers, both restored to their original values when
    /// the rain stops:
    ///   1. CarData.handling_frontTireGrip / handling_rearTireGrip (the per-car
    ///      tyre grip tuning the game feeds into its friction solver);
    ///   2. the live forward/sideways friction curves of the player wheels
    ///      (stiffness + extremum/asymptote values).
    /// Only the player car is touched.
    /// </summary>
    internal sealed class WetGrip
    {
        private sealed class WheelBase
        {
            internal RCC_WheelCollider rcc;
            internal WheelCollider uc;
            internal WheelFrictionCurve fwd;
            internal WheelFrictionCurve side;
            internal WheelFrictionCurve rccFwd;
            internal WheelFrictionCurve rccSide;
            internal bool changeFriction;
            internal float modifiedStiffness;
        }

        private float _factor = 1f;
        private float _frontFactor = 1f;
        private RCC_CarControllerV3 _car;
        private CarData _cd;
        private WheelBase[] _wheels = new WheelBase[0];
        private bool _captured;
        private float _baseFront;
        private float _baseRear;
        private int _carId;

        private float _nextCarFind;
        private float _nextLog;
        private string _probe = "no car";
        private string _preRcc = "-";
        private string _preUc = "-";

        internal float Factor { get { return _factor; } }
        internal float FrontFactor { get { return _frontFactor; } }
        internal int WheelCount { get { return _wheels == null ? 0 : _wheels.Length; } }
        internal string ProbeText { get { return _probe; } }
        internal static float StaticFactor = 1f;
        internal static float StaticFrontFactor = 1f;

        internal void Update(float fade, float intensity, bool openAir, bool enabled, float strength, float frontStrength)
        {
            try
            {
                float wet = Mathf.Clamp01(intensity) * Mathf.Clamp01(fade);
                float damp = Mathf.Lerp(0.55f, 1f, wet);

                float targetR = 1f;
                if (enabled && openAir && strength > 0.005f && wet > 0.01f)
                    targetR = 1f - Mathf.Pow(Mathf.Clamp01(strength), 1.5f) * damp;
                if (targetR < 0.40f) targetR = 0.40f;   // keep the car drivable

                float targetF = 1f;
                if (enabled && openAir && frontStrength > 0.005f && wet > 0.01f)
                    targetF = 1f - Mathf.Pow(Mathf.Clamp01(frontStrength), 1.5f) * damp;
                if (targetF < 0.40f) targetF = 0.40f;

                _factor = Mathf.MoveTowards(_factor, targetR, 0.45f * Time.deltaTime);
                _frontFactor = Mathf.MoveTowards(_frontFactor, targetF, 0.45f * Time.deltaTime);
                StaticFactor = _factor;
                StaticFrontFactor = _frontFactor;

                if (Time.time >= _nextCarFind)
                {
                    _nextCarFind = Time.time + 2f;
                    RefreshCar();
                }
                if (_car == null) return;

                if (_factor > 0.999f)
                {
                    if (_captured) Restore();
                }
                else
                {
                    if (!_captured) Capture();
                    Apply(_factor);
                }

                if (Time.time >= _nextLog)
                {
                    _nextLog = Time.time + 3f;
                    LogDiag();
                }
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("wet grip update: " + e.Message);
                _factor = 1f;
            }
        }

        internal void ForceRestore()
        {
            _factor = 1f;
            if (_captured) Restore();
        }

        private void RefreshCar()
        {
            try
            {
                GodConstant gc = null;
                try { gc = GodConstant.Instance; } catch { }
                RCC_CarControllerV3 car = null;
                if (gc != null) { try { car = gc.playerCar; } catch { } }
                if (car == null)
                {
                    _car = null;
                    _cd = null;
                    return;
                }
                int id = 0;
                try { id = car.GetInstanceID(); } catch { }
                if (_car != null && id != 0 && id == _carId) return;
                _car = car;
                _carId = id;
                _cd = null;
                try { _cd = car.carData; } catch { }
            }
            catch { _car = null; _cd = null; }
        }

        private void Capture()
        {
            _captured = true;
            _baseFront = 0f;
            _baseRear = 0f;
            if (_cd != null)
            {
                try { _baseFront = _cd.handling_frontTireGrip; } catch { }
                try { _baseRear = _cd.handling_rearTireGrip; } catch { }
            }

            var list = new System.Collections.Generic.List<WheelBase>();
            try
            {
                var arr = _car != null ? _car.allWheelColliders : null;
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++)
                    {
                        RCC_WheelCollider rcc = null;
                        try { rcc = arr[i]; } catch { }
                        if (rcc == null) continue;
                        var w = new WheelBase();
                        w.rcc = rcc;
                        try { w.uc = rcc._wheelCollider; } catch { }
                        if (w.uc != null)
                        {
                            try { w.fwd = w.uc.forwardFriction; } catch { }
                            try { w.side = w.uc.sidewaysFriction; } catch { }
                        }
                        try { w.rccFwd = rcc.forwardFrictionCurve; } catch { }
                        try { w.rccSide = rcc.sidewaysFrictionCurve; } catch { }
                        try { w.changeFriction = rcc.ChangeFriction; } catch { }
                        try { w.modifiedStiffness = rcc.ModifiedStiffness; } catch { }
                        list.Add(w);
                    }
                }
            }
            catch { }
            _wheels = list.ToArray();

            string s = "wet grip baseline: frontGrip=" + _baseFront.ToString("0.00") + " rearGrip=" + _baseRear.ToString("0.00") + " wheels=" + _wheels.Length;
            for (int i = 0; i < _wheels.Length && i < 4; i++)
            {
                var w = _wheels[i];
                s += "  [w" + i + "] cf=" + w.changeFriction + " mod=" + w.modifiedStiffness.ToString("0.00");
                if (w.uc != null)
                    s += " F=" + w.fwd.stiffness.ToString("0.00") + "/" + w.fwd.extremumValue.ToString("0.00") + "/" + w.fwd.asymptoteValue.ToString("0.00")
                       + " S=" + w.side.stiffness.ToString("0.00") + "/" + w.side.extremumValue.ToString("0.00") + "/" + w.side.asymptoteValue.ToString("0.00");
            }
            Plugin.L.LogInfo(s);
        }

        private void Apply(float f)
        {
            if (_cd != null)
            {
                try { _cd.handling_frontTireGrip = _baseFront * _frontFactor; } catch { }
                try { _cd.handling_rearTireGrip = _baseRear * f; } catch { }
            }
            for (int i = 0; i < _wheels.Length; i++)
            {
                var w = _wheels[i];
                if (i == 0)
                {
                    try
                    {
                        var rf0 = w.rcc.forwardFrictionCurve;
                        _preRcc = rf0.stiffness.ToString("0.00") + "/" + rf0.extremumValue.ToString("0.00") + "/" + rf0.asymptoteValue.ToString("0.00");
                    }
                    catch { }
                    try
                    {
                        var uf0 = w.uc.forwardFriction;
                        _preUc = uf0.stiffness.ToString("0.00") + "/" + uf0.extremumValue.ToString("0.00") + "/" + uf0.asymptoteValue.ToString("0.00");
                    }
                    catch { }
                }

                float fw = f;
                try { if (w.rcc != null && w.rcc.isFront) fw = _frontFactor; } catch { }

                if (w.rcc != null)
                {
                    try
                    {
                        var rf = w.rccFwd;
                        rf.stiffness = w.rccFwd.stiffness * fw;
                        rf.extremumValue = w.rccFwd.extremumValue * fw;
                        rf.asymptoteValue = w.rccFwd.asymptoteValue * fw;
                        w.rcc.forwardFrictionCurve = rf;

                        var rs = w.rccSide;
                        rs.stiffness = w.rccSide.stiffness * fw;
                        rs.extremumValue = w.rccSide.extremumValue * fw;
                        rs.asymptoteValue = w.rccSide.asymptoteValue * fw;
                        w.rcc.sidewaysFrictionCurve = rs;
                    }
                    catch { }
                }

                if (w.uc == null) continue;
                try
                {
                    var ff = w.fwd;
                    ff.stiffness = w.fwd.stiffness * fw;
                    ff.extremumValue = w.fwd.extremumValue * fw;
                    ff.asymptoteValue = w.fwd.asymptoteValue * fw;
                    w.uc.forwardFriction = ff;

                    var sf = w.side;
                    sf.stiffness = w.side.stiffness * fw;
                    sf.extremumValue = w.side.extremumValue * fw;
                    sf.asymptoteValue = w.side.asymptoteValue * fw;
                    w.uc.sidewaysFriction = sf;
                }
                catch { }
            }
        }

        private void Restore()
        {
            _captured = false;
            if (_cd != null)
            {
                try { _cd.handling_frontTireGrip = _baseFront; } catch { }
                try { _cd.handling_rearTireGrip = _baseRear; } catch { }
            }
            for (int i = 0; i < _wheels.Length; i++)
            {
                var w = _wheels[i];
                try { if (w.rcc != null) w.rcc.forwardFrictionCurve = w.rccFwd; } catch { }
                try { if (w.rcc != null) w.rcc.sidewaysFrictionCurve = w.rccSide; } catch { }
                if (w.uc == null) continue;
                try { w.uc.forwardFriction = w.fwd; } catch { }
                try { w.uc.sidewaysFriction = w.side; } catch { }
            }
            _wheels = new WheelBase[0];
            Plugin.L.LogInfo("wet grip restored");
        }

        private void LogDiag()
        {
            string s = "wet grip: factor=" + _factor.ToString("0.000");
            if (_cd != null)
            {
                string fg = "?", rg = "?";
                try { fg = _cd.handling_frontTireGrip.ToString("0.00"); } catch { }
                try { rg = _cd.handling_rearTireGrip.ToString("0.00"); } catch { }
                s += "  data front=" + fg + " rear=" + rg;
            }
            if (_wheels.Length > 0)
            {
                var w = _wheels[0];
                if (w != null && w.uc != null)
                {
                    try
                    {
                        var ff = w.uc.forwardFriction;
                        var sf = w.uc.sidewaysFriction;
                        s += "  w0 F=" + ff.stiffness.ToString("0.00") + "/" + ff.extremumValue.ToString("0.00")
                           + " S=" + sf.stiffness.ToString("0.00") + "/" + sf.extremumValue.ToString("0.00")
                           + " mod=" + w.modifiedStiffness.ToString("0.00");
                    }
                    catch { }
                }
            }
            if (_car != null)
            {
                float fs = 0f, rs = 0f;
                try { fs = _car.frontSlip; } catch { }
                try { rs = _car.rearSlip; } catch { }
                s += "  slip F=" + fs.ToString("0.00") + " R=" + rs.ToString("0.00");
            }
            s += "  pre rcc=" + _preRcc + " uc=" + _preUc;
            s += "  harmony=" + (GripHarmony.Patched ? "on" : "off") + " calls=" + GripHarmony.Calls;
            Plugin.L.LogInfo(s);
            _probe = s.Replace("wet grip: ", "");
        }
    }
}
