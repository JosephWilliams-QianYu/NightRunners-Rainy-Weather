using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Ronin.Rain
{
    /// <summary>
    /// Hooks RCC_WheelCollider.Frictions (the method that recomputes the tyre
    /// curves every physics step) and rescales the freshly computed curves by
    /// the wet factor. A postfix runs after the game's own computation and
    /// before the physics step, so the scaled values are what the solver sees.
    /// </summary>
    internal static class GripHarmony
    {
        private static readonly Dictionary<int, WheelFrictionCurve[]> _base = new Dictionary<int, WheelFrictionCurve[]>();

        internal static int Calls;
        internal static bool Patched;
        internal static string Status = "not patched";

        internal static void Install()
        {
            try
            {
                var m = AccessTools.Method(typeof(RCC_WheelCollider), "Frictions");
                if (m == null)
                {
                    Status = "Frictions() not found";
                }
                else
                {
                    var h = new Harmony("ronin.nrrain.wetgrip");
                    var postfix = new HarmonyMethod(typeof(GripHarmony), nameof(FrictionsPostfix));
                    h.Patch(m, postfix: postfix);
                    Patched = true;
                    Status = "patched " + m.DeclaringType.Name + "." + m.Name;
                }
            }
            catch (Exception e)
            {
                Patched = false;
                Status = "failed: " + e.Message;
            }
            Plugin.L.LogInfo("wet grip harmony: " + Status);
        }

        private static void FrictionsPostfix(RCC_WheelCollider __instance)
        {
            try
            {
                if (__instance == null) return;
                Calls++;

                float f = WetGrip.StaticFactor;
                try { if (__instance.isFront) f = WetGrip.StaticFrontFactor; } catch { }
                if (f >= 0.999f) return;

                int id = __instance.GetInstanceID();
                WheelFrictionCurve[] b;
                if (!_base.TryGetValue(id, out b))
                {
                    b = new WheelFrictionCurve[2];
                    b[0] = __instance.forwardFrictionCurve;
                    b[1] = __instance.sidewaysFrictionCurve;
                    _base[id] = b;
                }

                var ff = b[0];
                ff.stiffness = b[0].stiffness * f;
                ff.extremumValue = b[0].extremumValue * f;
                ff.asymptoteValue = b[0].asymptoteValue * f;
                __instance.forwardFrictionCurve = ff;

                var sf = b[1];
                sf.stiffness = b[1].stiffness * f;
                sf.extremumValue = b[1].extremumValue * f;
                sf.asymptoteValue = b[1].asymptoteValue * f;
                __instance.sidewaysFrictionCurve = sf;

                var uc = __instance._wheelCollider;
                if (uc != null)
                {
                    var uf = uc.forwardFriction;
                    uf.stiffness = b[0].stiffness * f;
                    uf.extremumValue = b[0].extremumValue * f;
                    uf.asymptoteValue = b[0].asymptoteValue * f;
                    uc.forwardFriction = uf;

                    var us = uc.sidewaysFriction;
                    us.stiffness = b[1].stiffness * f;
                    us.extremumValue = b[1].extremumValue * f;
                    us.asymptoteValue = b[1].asymptoteValue * f;
                    uc.sidewaysFriction = us;
                }
            }
            catch { }
        }
    }
}
