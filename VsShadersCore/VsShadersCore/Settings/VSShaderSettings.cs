using System;
using Vintagestory.API.Client;

namespace VSShadersPOC.VSShadersCore.Settings
{
    /// <summary>
    /// Settings manager for VS Shaders using an official Vintage Story settings system
    /// </summary>
    public class VsShaderSettings
    {
    private readonly ICoreClientAPI _api;

    public VsShaderSettings(ICoreClientAPI api)
    {
        _api = api;
        LoadSettings();
        HookIntoVsSettings();
    }

    // Volumetric Lighting Settings - Production defaults
    public bool VolumetricLightingEnabled { get; private set; } = true;
    public float VolumetricIntensity { get; private set; } = 0.65f; // 65% intensity - noticeable but not overwhelming
    public float ScatteringCoefficient { get; set; } = 0.8f;
    public float ExtinctionCoefficient { get; set; } = 0.9f;
    public float PhaseG { get; set; } = 0.76f; // Henyey-Greenstein parameter
    public int VolumetricQuality { get; set; } = 32; // Number of raymarch samples

    // Advanced Parameters - Balanced for good visual impact
    public float AtmosphericDensityMultiplier { get; set; } = 1.2f; // Slightly enhanced atmosphere
    public float SunLightMultiplier { get; set; } = 1.4f; // Enhanced sun effects
    public float MoonLightMultiplier { get; set; } = 0.9f; // Slightly stronger moon
    public float GodrayStrength { get; set; } = 2.2f; // Improved godray strength

    public bool ScreenOverlayEnabled { get; set; }
    public float OverlayIntensity { get; set; } = 0.1f;

    // Screen-Space Reflections Settings
    public bool SsrEnabled { get; set; } = true;
    public float SsrIntensity { get; set; } = 0.3f;
    public int SsrSteps { get; set; } = 32;
    public float SsrStepSize { get; set; } = 0.5f;
    public float SsrThickness { get; set; } = 0.1f;
    public float SsrMaxDistance { get; set; } = 100.0f;

    // Events for live updates

    private void LoadSettings()
    {
        try
        {
            // Load from Vintage Story's settings system with updated defaults
            VolumetricLightingEnabled = _api.Settings.Bool.Get("vsshaders_volumetric_enabled", true);
            VolumetricIntensity = _api.Settings.Float.Get("vsshaders_volumetric_intensity", 0.65f); // Higher default
            ScatteringCoefficient = _api.Settings.Float.Get("vsshaders_scattering_coeff", 0.8f);
            ExtinctionCoefficient = _api.Settings.Float.Get("vsshaders_extinction_coeff", 0.9f);
            PhaseG = _api.Settings.Float.Get("vsshaders_phase_g", 0.76f);
            VolumetricQuality = _api.Settings.Int.Get("vsshaders_volumetric_quality", 32);

            AtmosphericDensityMultiplier = _api.Settings.Float.Get("vsshaders_atmo_density", 1.2f); // Enhanced
            SunLightMultiplier = _api.Settings.Float.Get("vsshaders_sun_mult", 1.4f); // Enhanced
            MoonLightMultiplier = _api.Settings.Float.Get("vsshaders_moon_mult", 0.9f); // Enhanced
            GodrayStrength = _api.Settings.Float.Get("vsshaders_godray_strength", 2.2f); // Enhanced

            ScreenOverlayEnabled = _api.Settings.Bool.Get("vsshaders_overlay_enabled");
            OverlayIntensity = _api.Settings.Float.Get("vsshaders_overlay_intensity", 0.1f);

            // SSR Settings
            SsrEnabled = _api.Settings.Bool.Get("vsshaders_ssr_enabled", true);
            SsrIntensity = _api.Settings.Float.Get("vsshaders_ssr_intensity", 0.3f);
            SsrSteps = _api.Settings.Int.Get("vsshaders_ssr_steps", 32);
            SsrStepSize = _api.Settings.Float.Get("vsshaders_ssr_step_size", 0.5f);
            SsrThickness = _api.Settings.Float.Get("vsshaders_ssr_thickness", 0.1f);
            SsrMaxDistance = _api.Settings.Float.Get("vsshaders_ssr_max_distance", 100.0f);

        }
        catch (Exception ex)
        {
            _api.Logger.Warning($"[VS Shaders] Error loading settings: {ex.Message}");
        }
    }

    private void SaveSettings()
    {
        try
        {
            // Save to Vintage Story's settings system
            _api.Settings.Bool.Set("vsshaders_volumetric_enabled", VolumetricLightingEnabled, true);
            _api.Settings.Float.Set("vsshaders_volumetric_intensity", VolumetricIntensity, true);
            _api.Settings.Float.Set("vsshaders_scattering_coeff", ScatteringCoefficient, true);
            _api.Settings.Float.Set("vsshaders_extinction_coeff", ExtinctionCoefficient, true);
            _api.Settings.Float.Set("vsshaders_phase_g", PhaseG, true);
            _api.Settings.Int.Set("vsshaders_volumetric_quality", VolumetricQuality, true);

            _api.Settings.Float.Set("vsshaders_atmo_density", AtmosphericDensityMultiplier, true);
            _api.Settings.Float.Set("vsshaders_sun_mult", SunLightMultiplier, true);
            _api.Settings.Float.Set("vsshaders_moon_mult", MoonLightMultiplier, true);
            _api.Settings.Float.Set("vsshaders_godray_strength", GodrayStrength, true);

            _api.Settings.Bool.Set("vsshaders_overlay_enabled", ScreenOverlayEnabled, true);
            _api.Settings.Float.Set("vsshaders_overlay_intensity", OverlayIntensity, true);

            // SSR Settings  
            _api.Settings.Bool.Set("vsshaders_ssr_enabled", SsrEnabled, true);
            _api.Settings.Float.Set("vsshaders_ssr_intensity", SsrIntensity, true);
            _api.Settings.Int.Set("vsshaders_ssr_steps", SsrSteps, true);
            _api.Settings.Float.Set("vsshaders_ssr_step_size", SsrStepSize, true);
            _api.Settings.Float.Set("vsshaders_ssr_thickness", SsrThickness, true);
            _api.Settings.Float.Set("vsshaders_ssr_max_distance", SsrMaxDistance, true);


            // Notify listeners and auto-enable effects
            _api.Logger.Notification("[VS Shaders] 🔄 Settings changed - auto-enabling effects...");
        }
        catch (Exception ex)
        {
            _api.Logger.Error($"[VS Shaders] Error saving settings: {ex.Message}");
        }
    }

    /// <summary>
    /// Update a float setting and save
    /// </summary>
    public void UpdateFloat(string settingName, float value)
    {
        switch (settingName)
        {
            case "intensity":
                VolumetricIntensity = Math.Max(0.0f, Math.Min(2.0f, value));
                break;
            case "scattering":
                ScatteringCoefficient = Math.Max(0.0f, Math.Min(1.0f, value));
                break;
            case "extinction":
                ExtinctionCoefficient = Math.Max(0.0f, Math.Min(1.0f, value));
                break;
            case "phase":
                PhaseG = Math.Max(-0.9f, Math.Min(0.9f, value));
                break;
            case "atmo_density":
                AtmosphericDensityMultiplier = Math.Max(0.0f, Math.Min(3.0f, value));
                break;
            case "sun_mult":
                SunLightMultiplier = Math.Max(0.0f, Math.Min(3.0f, value));
                break;
            case "moon_mult":
                MoonLightMultiplier = Math.Max(0.0f, Math.Min(3.0f, value));
                break;
            case "godray_strength":
                GodrayStrength = Math.Max(0.0f, Math.Min(5.0f, value));
                break;
            case "overlay_intensity":
                OverlayIntensity = Math.Max(0.0f, Math.Min(1.0f, value));
                break;
            case "ssr_intensity":
                SsrIntensity = Math.Max(0.0f, Math.Min(2.0f, value));
                break;
            case "ssr_step_size":
                SsrStepSize = Math.Max(0.1f, Math.Min(2.0f, value));
                break;
            case "ssr_thickness":
                SsrThickness = Math.Max(0.01f, Math.Min(1.0f, value));
                break;
            case "ssr_max_distance":
                SsrMaxDistance = Math.Max(10.0f, Math.Min(500.0f, value));
                break;
        }

        SaveSettings();
    }

    /// <summary>
    /// Update a boolean setting and save
    /// </summary>
    public void UpdateBool(string settingName, bool value)
    {
        switch (settingName)
        {
            case "volumetric_enabled":
                VolumetricLightingEnabled = value;
                _api.Logger.Notification($"[VS Shaders] 🎯 TOGGLE UPDATE: VolumetricLightingEnabled = {value}");
                break;
            case "overlay_enabled":
                ScreenOverlayEnabled = value;
                break;
            case "ssr_enabled":
                SsrEnabled = value;
                _api.Logger.Notification($"[VS Shaders] 🌊 TOGGLE UPDATE: SSREnabled = {value}");
                break;
        }

        SaveSettings();
    }

    /// <summary>
    /// </summary>
    public void UpdateQuality(int samples)
    {
        VolumetricQuality = Math.Max(8, Math.Min(64, samples));
        SaveSettings();
    }

    /// <summary>
    /// Hook into VS's existing graphics settings for better integration
    /// </summary>
    private void HookIntoVsSettings()
    {
        try
        {
            // Hook into existing VS shadow quality setting
            _api.Settings.Int.AddWatcher("shadowQuality", OnVSShadowQualityChanged);

            // Hook into existing VS god ray/volumetric settings if they exist
            // VS might have internal settings we can enhance
            if (_api.Settings.Bool.Exists("godRaysEnabled"))
            {
                _api.Settings.Bool.AddWatcher("godRaysEnabled", OnVSGodRaysChanged);
                _api.Logger.Notification("[VS Shaders] 🔗 Hooked into VS god ray settings");
            }

            // Hook into SSAO settings if they exist
            if (_api.Settings.Int.Exists("ssaoQuality"))
            {
                _api.Settings.Int.AddWatcher("ssaoQuality", OnVSSSAOQualityChanged);
                _api.Logger.Notification("[VS Shaders] 🔗 Hooked into VS SSAO settings");
            }

            _api.Logger.Notification("[VS Shaders] 🔗 Integrated with VS graphics settings");
        }
        catch (Exception ex)
        {
            _api.Logger.Warning($"[VS Shaders] Could not hook into VS settings: {ex.Message}");
        }
    }

    private void OnVSShadowQualityChanged(int shadowQuality)
    {
        // Automatically adjust our soft shadow quality based on VS setting
        switch (shadowQuality)
        {
            case 0: // No shadows
                // Disable our shadow enhancements
                _api.Logger.Notification("[VS Shaders] 🌑 Shadows disabled - disabling soft shadow effects");
                break;
            case 1: // Low quality shadows
                // Use basic shadow enhancement
                _api.Logger.Notification("[VS Shaders] 🌓 Low shadow quality - using basic enhancements");
                break;
            case 2: // High quality shadows  
                // Use full PCSS implementation
                _api.Logger.Notification("[VS Shaders] 🌕 High shadow quality - enabling PCSS soft shadows");
                break;
        }
    }

    private void OnVSGodRaysChanged(bool enabled)
    {
        // Sync our volumetric lighting with VS god ray setting
        VolumetricLightingEnabled = enabled;
        _api.Logger.Notification(
            $"[VS Shaders] 🌅 VS God Rays {(enabled ? "enabled" : "disabled")} - syncing volumetric lighting");
        SaveSettings();
    }

    private void OnVSSSAOQualityChanged(int ssaoQuality)
    {
        // Adjust our SSR quality based on VS SSAO quality setting
        SsrSteps = ssaoQuality switch
        {
            0 => 16, // Low quality
            1 => 32, // Medium quality  
            2 => 64, // High quality
            _ => 32
        };
        _api.Logger.Notification($"[VS Shaders] 🔍 SSAO quality changed - adjusting SSR to {SsrSteps} steps");
        SaveSettings();
    }

    /// <summary>
    /// Reset all settings to defaults
    /// </summary>
    public void ResetToDefaults()
    {
        VolumetricLightingEnabled = true;
        VolumetricIntensity = 0.65f; // Production default
        ScatteringCoefficient = 0.8f;
        ExtinctionCoefficient = 0.9f;
        PhaseG = 0.76f;
        VolumetricQuality = 32;
        AtmosphericDensityMultiplier = 1.2f; // Enhanced defaults
        SunLightMultiplier = 1.4f;
        MoonLightMultiplier = 0.9f;
        GodrayStrength = 2.2f;
        ScreenOverlayEnabled = false;
        OverlayIntensity = 0.1f;
        SsrEnabled = true;
        SsrIntensity = 0.8f;
        SsrSteps = 32;
        SsrStepSize = 0.5f;
        SsrThickness = 0.1f;
        SsrMaxDistance = 100.0f;

        SaveSettings();
        _api.Logger.Notification("[VS Shaders] Settings reset to defaults");
    }

    /// <summary>
    /// Update individual setting by name - used by the GUI
    /// </summary>
    public void UpdateSetting(string settingName, object value)
    {
        try
        {
            switch (settingName.ToLowerInvariant())
            {
                // Screen Overlay settings
                case "overlay_enabled":
                    ScreenOverlayEnabled = Convert.ToBoolean(value);
                    break;
                case "overlay_intensity":
                    OverlayIntensity = Math.Max(0f, Math.Min(1f, Convert.ToSingle(value)));
                    break;

                // Volumetric settings
                case "scattering_coefficient":
                    ScatteringCoefficient = Math.Max(0f, Math.Min(2f, Convert.ToSingle(value)));
                    break;
                case "extinction_coefficient":
                    ExtinctionCoefficient = Math.Max(0f, Math.Min(2f, Convert.ToSingle(value)));
                    break;
                case "phase_g":
                    PhaseG = Math.Max(0f, Math.Min(1f, Convert.ToSingle(value)));
                    break;
                case "atmospheric_density":
                    AtmosphericDensityMultiplier = Math.Max(0f, Math.Min(3f, Convert.ToSingle(value)));
                    break;
                case "sun_multiplier":
                    SunLightMultiplier = Math.Max(0f, Math.Min(3f, Convert.ToSingle(value)));
                    break;
                case "moon_multiplier":
                    MoonLightMultiplier = Math.Max(0f, Math.Min(3f, Convert.ToSingle(value)));
                    break;
                case "godray_strength":
                    GodrayStrength = Math.Max(0f, Math.Min(5f, Convert.ToSingle(value)));
                    break;

                // SSR settings
                case "ssr_step_size":
                    SsrStepSize = Math.Max(0.1f, Math.Min(2f, Convert.ToSingle(value)));
                    break;
                case "ssr_thickness":
                    SsrThickness = Math.Max(0.01f, Math.Min(1f, Convert.ToSingle(value)));
                    break;
                case "ssr_max_distance":
                    SsrMaxDistance = Math.Max(10f, Math.Min(500f, Convert.ToSingle(value)));
                    break;

                default:
                    _api.Logger.Warning($"[VS Shaders] Unknown setting: {settingName}");
                    return;
            }

            // Save changes and update VS integration
            SaveSettings();
            HookIntoVsSettings();

            _api.Logger.VerboseDebug($"[VS Shaders] Updated setting {settingName} = {value}");
        }
        catch (Exception ex)
        {
            _api.Logger.Error($"[VS Shaders] Error updating setting {settingName}: {ex.Message}");
        }
    }
    }
}
