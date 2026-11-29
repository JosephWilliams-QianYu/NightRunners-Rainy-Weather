using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace Ronin.Rain
{
    [BepInPlugin(Guid, "Night Runners 雨天模组", "1.0.0")]
    public class Plugin : BasePlugin
    {
        public const string Guid = "ronin.nrrain";
        internal const string BuildTag = "1.0.0";
        internal static ManualLogSource L;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<float> Intensity;
        internal static ConfigEntry<float> Wind;
        internal static ConfigEntry<float> FogDensity;
        internal static ConfigEntry<float> Wetness;
        internal static ConfigEntry<float> DropSize;
        internal static ConfigEntry<bool> Mist;
        internal static ConfigEntry<bool> Overcast;
        internal static ConfigEntry<float> Volume;
        internal static ConfigEntry<bool> Thunder;
        internal static ConfigEntry<float> ThunderInterval;
        internal static ConfigEntry<string> ToggleKey;
        internal static ConfigEntry<string> PanelKey;
        internal static ConfigEntry<string> ThunderKey;
        internal static ConfigEntry<string> IntensityKey;
        internal static ConfigEntry<string> ScanKey;
        internal static ConfigEntry<bool> WetMaterials;
        internal static ConfigEntry<bool> Splashes;
        internal static ConfigEntry<bool> WetReflection;
        internal static ConfigEntry<float> DropOpacity;
        internal static ConfigEntry<bool> UseMeshRain;
        internal static ConfigEntry<float> LightDarkening;
        internal static ConfigEntry<float> CarWetStrength;
        internal static ConfigEntry<float> WetGrip;
        internal static ConfigEntry<float> WetGripFront;
        internal static ConfigEntry<bool> WetGripOn;

        public override void Load()
        {
            L = Log;

            Enabled = Config.Bind("Rain", "Enabled", true, "Enable the rain scene at startup.");
            Intensity = Config.Bind("Rain", "Intensity", 0.55f, new ConfigDescription("Rain density, 0..1 (F10 cycles presets).", new AcceptableValueRange<float>(0f, 1f)));
            DropSize = Config.Bind("Rain", "DropSize", 1f, new ConfigDescription("Rain streak thickness multiplier, 0.3..2.0.", new AcceptableValueRange<float>(0.2f, 3f)));
            DropOpacity = Config.Bind("Rain", "DropOpacity", 0.2f, new ConfigDescription("Rain streak opacity, 0.02..0.35 (0.2 = 80% transparent).", new AcceptableValueRange<float>(0.02f, 0.35f)));
            Wind = Config.Bind("Rain", "Wind", 0.35f, new ConfigDescription("Sideways wind on the rain, 0..1.", new AcceptableValueRange<float>(0f, 1f)));
            Splashes = Config.Bind("Rain", "GroundSplashes", true, "Spawn ground splash ripples around the camera.");
            UseMeshRain = Config.Bind("Rain", "UseMeshRain", true, "Draw rain as fixed-size mesh strips (recommended).");

            FogDensity = Config.Bind("Atmosphere", "FogDensity", 0.008f, new ConfigDescription("Fog density when raining (exponential squared).", new AcceptableValueRange<float>(0f, 0.06f)));
            Overcast = Config.Bind("Atmosphere", "OvercastSky", false, "Dark overcast cloud dome above the camera (off = clearer sky).");
            LightDarkening = Config.Bind("Atmosphere", "LightDarkening", 0.65f, new ConfigDescription("How strongly heavy rain and thick cloud dim the ambient/sun light, 0..1.", new AcceptableValueRange<float>(0f, 1f)));
            Mist = Config.Bind("Atmosphere", "GroundMist", false, "Low drifting rain mist around the car.");
            WetMaterials = Config.Bind("Atmosphere", "WetSurfaces", true, "Make nearby surfaces shiny (wet look).");
            Wetness = Config.Bind("Atmosphere", "Wetness", 0.75f, new ConfigDescription("How wet nearby surfaces look, 0..1.", new AcceptableValueRange<float>(0f, 1f)));
            WetReflection = Config.Bind("Atmosphere", "WetReflection", true, "Live cubemap so wet surfaces reflect streets (uses a hidden camera).");
            CarWetStrength = Config.Bind("Atmosphere", "CarWetStrength", 0.8f, new ConfigDescription("Wet paint + glass rain streaks on the player car, third person only. 0 = off.", new AcceptableValueRange<float>(0f, 1f)));
            WetGrip = Config.Bind("Rain", "WetGrip", 0.01f, new ConfigDescription("Wet grip decay preset on the REAR wheels (rain preset).", new AcceptableValueRange<float>(0f, 1f)));
            WetGripFront = Config.Bind("Rain", "WetGripFront", 0.14f, new ConfigDescription("Wet grip decay preset on the FRONT wheels (rain preset).", new AcceptableValueRange<float>(0f, 1f)));
            WetGripOn = Config.Bind("Rain", "WetGripOn", true, "Enable the wet grip reduction (F6 row).");

            Volume = Config.Bind("Audio", "Volume", 0.5f, new ConfigDescription("Rain loop volume, 0..1.", new AcceptableValueRange<float>(0f, 1f)));
            Thunder = Config.Bind("Audio", "Thunder", true, "Occasional lightning and thunder.");
            ThunderInterval = Config.Bind("Audio", "ThunderIntervalSeconds", 42f, new ConfigDescription("Average seconds between thunder claps.", new AcceptableValueRange<float>(8f, 300f)));

            ToggleKey = Config.Bind("Keys", "ToggleKey", "F8", "Hotkey that turns the rain scene on/off.");
            PanelKey = Config.Bind("Keys", "PanelKey", "F6", "Hotkey that opens the tuning panel.");
            ThunderKey = Config.Bind("Keys", "ThunderKey", "F9", "Hotkey that toggles thunder and lightning.");
            IntensityKey = Config.Bind("Keys", "IntensityKey", "F10", "Hotkey that cycles rain intensity presets.");
            ScanKey = Config.Bind("Keys", "ScanKey", "BackQuote", "Hotkey that scans terrain/road renderer bounds and logs the height range.");

            try
            {
                ClassInjector.RegisterTypeInIl2Cpp<RainDriver>();
                var go = new GameObject("RoninRainDriver");
                go.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<RainDriver>();
                L.LogInfo("rain driver created, build " + BuildTag);
                GripHarmony.Install();
            }
            catch (Exception e)
            {
                L.LogError("rain driver failed: " + e);
            }
        }
    }
}
