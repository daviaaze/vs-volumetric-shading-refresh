using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using VSShadersPOC.VSShadersCore.Effects;
using VSShadersPOC.VSShadersCore.Settings;

namespace VSShadersPOC.VSShadersCore.Gui
{
    /// <summary>
    /// Settings GUI scaffold for VS Shaders. Opens with Ctrl + C.
    /// Shows current settings and stays synchronized with VS graphics settings.
    /// </summary>
    public class ShaderSettingsDialog : GuiDialog
    {
        private readonly ICoreClientAPI _api;
        private readonly EffectManager _effectManager;
        private readonly VsGraphicsOnlySettings _vsSettings;

        // Cached values for display
        private bool _volEnabled;
        private int _volQuality;
        private float _volIntensity;
        private float _scatteringCoeff;
        private float _extinctionCoeff;
        private float _phaseG;
        private float _atmoDensity;
        private float _sunMultiplier;
        private float _moonMultiplier;
        private float _godrayStrength;

        private bool _ssrEnabled;
        private int _ssrSteps;
        private float _ssrIntensity;
        private float _ssrStepSize;
        private float _ssrThickness;
        private float _ssrMaxDistance;

        private bool _overlayEnabled;
        private float _overlayIntensity;

        private bool _softShadowsEnabled;

        public ShaderSettingsDialog(ICoreClientAPI capi, EffectManager effectManager, VsGraphicsOnlySettings vsSettings) : base(capi)
        {
            _api = capi;
            _effectManager = effectManager;
            _vsSettings = vsSettings;

            // Subscribe to VS settings change events to keep the GUI display in sync
            _vsSettings.VolumetricLightingChanged += OnVolumetricChanged;
            _vsSettings.VolumetricQualityChanged += OnVolumetricQualityChanged;
            _vsSettings.SsrChanged += OnSsrChanged;
            _vsSettings.SsrQualityChanged += OnSsrQualityChanged;
            _vsSettings.SoftShadowsChanged += OnSoftShadowsChanged;

            ReadCurrentSettings();
            Compose();
        }

        public override string ToggleKeyCombinationCode => null;

        public override bool TryOpen()
        {
            ReadCurrentSettings();
            Compose();
            return base.TryOpen();
        }

        public override bool TryClose()
        {
            return base.TryClose();
        }

        public new bool IsOpened() => base.IsOpened();

        private void Compose()
        {
            SingleComposer?.Dispose();

            var dialogBounds = ElementBounds.Fixed(0, 0, 720, 580)
                .WithAlignment(EnumDialogArea.CenterFixed)
                .WithFixedAlignmentOffset(0, 0);

            var contentBounds = ElementBounds.Fixed(0, 40, 700, 520);

            SingleComposer = capi.Gui
                .CreateCompo("vsshaders-settings", dialogBounds)
                .AddDialogTitleBar("VS Shaders Settings", OnTitleBarCloseClicked)
                .BeginChildElements(contentBounds)
                    // === SCREEN OVERLAY SECTION ===
                    .AddStaticText("📺 Screen Overlay Effects", CairoFont.WhiteDetailText(), ElementBounds.Fixed(10, 10, 680, 25))
                    .AddStaticText($"Enabled: {(_overlayEnabled ? "ON" : "OFF")}  |  Intensity: {_overlayIntensity:F3}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 35, 480, 20))
                    .AddSmallButton("Toggle Overlay", OnOverlayToggleClicked, ElementBounds.Fixed(20, 55, 120, 24))
                    .AddSmallButton("-", OnOverlayIntensityMinusClicked, ElementBounds.Fixed(150, 55, 30, 24))
                    .AddSmallButton("+", OnOverlayIntensityPlusClicked, ElementBounds.Fixed(185, 55, 30, 24))

                    // === VOLUMETRIC LIGHTING SECTION ===
                    .AddStaticText("🌅 Volumetric Lighting", CairoFont.WhiteDetailText(), ElementBounds.Fixed(10, 90, 680, 25))
                    .AddStaticText($"Enabled: {(_volEnabled ? "ON" : "OFF")}  |  Quality: {_volQuality}  |  Intensity: {_volIntensity:F2}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 115, 480, 20))
                    .AddSmallButton("Toggle Volumetric", OnVolToggleClicked, ElementBounds.Fixed(20, 135, 120, 24))
                    .AddSmallButton("-Q", OnVolQualityMinusClicked, ElementBounds.Fixed(150, 135, 30, 24))
                    .AddSmallButton("+Q", OnVolQualityPlusClicked, ElementBounds.Fixed(185, 135, 30, 24))
                    .AddSmallButton("-I", OnVolIntensityMinusClicked, ElementBounds.Fixed(220, 135, 30, 24))
                    .AddSmallButton("+I", OnVolIntensityPlusClicked, ElementBounds.Fixed(255, 135, 30, 24))
                    
                    // Advanced Volumetric Parameters
                    .AddStaticText($"Scattering: {_scatteringCoeff:F2}  |  Extinction: {_extinctionCoeff:F2}  |  Phase: {_phaseG:F2}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 165, 480, 20))
                    .AddSmallButton("Scatt-", OnScatteringMinusClicked, ElementBounds.Fixed(20, 185, 40, 24))
                    .AddSmallButton("Scatt+", OnScatteringPlusClicked, ElementBounds.Fixed(65, 185, 40, 24))
                    .AddSmallButton("Ext-", OnExtinctionMinusClicked, ElementBounds.Fixed(110, 185, 35, 24))
                    .AddSmallButton("Ext+", OnExtinctionPlusClicked, ElementBounds.Fixed(150, 185, 35, 24))
                    .AddSmallButton("Ph-", OnPhaseMinusClicked, ElementBounds.Fixed(190, 185, 35, 24))
                    .AddSmallButton("Ph+", OnPhasePlusClicked, ElementBounds.Fixed(230, 185, 35, 24))

                    // === LIGHTING ENHANCEMENTS ===
                    .AddStaticText("☀️ Lighting Enhancements", CairoFont.WhiteDetailText(), ElementBounds.Fixed(10, 220, 680, 25))
                    .AddStaticText($"Atmosphere: {_atmoDensity:F2}  |  Sun: {_sunMultiplier:F2}  |  Moon: {_moonMultiplier:F2}  |  Godray: {_godrayStrength:F2}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 245, 600, 20))
                    .AddSmallButton("Atm-", OnAtmosphereMinusClicked, ElementBounds.Fixed(20, 265, 35, 24))
                    .AddSmallButton("Atm+", OnAtmospherePlusClicked, ElementBounds.Fixed(60, 265, 35, 24))
                    .AddSmallButton("Sun-", OnSunMinusClicked, ElementBounds.Fixed(100, 265, 35, 24))
                    .AddSmallButton("Sun+", OnSunPlusClicked, ElementBounds.Fixed(140, 265, 35, 24))
                    .AddSmallButton("Moon-", OnMoonMinusClicked, ElementBounds.Fixed(180, 265, 40, 24))
                    .AddSmallButton("Moon+", OnMoonPlusClicked, ElementBounds.Fixed(225, 265, 40, 24))
                    .AddSmallButton("God-", OnGodrayMinusClicked, ElementBounds.Fixed(270, 265, 35, 24))
                    .AddSmallButton("God+", OnGodrayPlusClicked, ElementBounds.Fixed(310, 265, 35, 24))

                    // === SCREEN SPACE REFLECTIONS SECTION ===
                    .AddStaticText("💧 Screen-Space Reflections", CairoFont.WhiteDetailText(), ElementBounds.Fixed(10, 300, 680, 25))
                    .AddStaticText($"Enabled: {(_ssrEnabled ? "ON" : "OFF")}  |  Steps: {_ssrSteps}  |  Intensity: {_ssrIntensity:F2}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 325, 480, 20))
                    .AddSmallButton("Toggle SSR", OnSsrToggleClicked, ElementBounds.Fixed(20, 345, 100, 24))
                    .AddSmallButton("-S", OnSsrStepsMinusClicked, ElementBounds.Fixed(130, 345, 30, 24))
                    .AddSmallButton("+S", OnSsrStepsPlusClicked, ElementBounds.Fixed(165, 345, 30, 24))
                    .AddSmallButton("-I", OnSsrIntensityMinusClicked, ElementBounds.Fixed(200, 345, 30, 24))
                    .AddSmallButton("+I", OnSsrIntensityPlusClicked, ElementBounds.Fixed(235, 345, 30, 24))
                    
                    // Advanced SSR Parameters
                    .AddStaticText($"Step Size: {_ssrStepSize:F2}  |  Thickness: {_ssrThickness:F2}  |  Max Distance: {_ssrMaxDistance:F0}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 375, 500, 20))
                    .AddSmallButton("Size-", OnSsrStepSizeMinusClicked, ElementBounds.Fixed(20, 395, 45, 24))
                    .AddSmallButton("Size+", OnSsrStepSizePlusClicked, ElementBounds.Fixed(70, 395, 45, 24))
                    .AddSmallButton("Thick-", OnSsrThicknessMinusClicked, ElementBounds.Fixed(120, 395, 45, 24))
                    .AddSmallButton("Thick+", OnSsrThicknessPlusClicked, ElementBounds.Fixed(170, 395, 45, 24))
                    .AddSmallButton("Dist-", OnSsrMaxDistMinusClicked, ElementBounds.Fixed(220, 395, 40, 24))
                    .AddSmallButton("Dist+", OnSsrMaxDistPlusClicked, ElementBounds.Fixed(265, 395, 40, 24))

                    // === OTHER SETTINGS ===
                    .AddStaticText("🔧 Other Settings", CairoFont.WhiteDetailText(), ElementBounds.Fixed(10, 430, 680, 25))
                    .AddStaticText($"Soft Shadows: {(_softShadowsEnabled ? "ON" : "OFF")}",
                        CairoFont.WhiteSmallText(), ElementBounds.Fixed(20, 455, 480, 20))
                    .AddSmallButton("Toggle Soft Shadows", OnSoftShadowsToggleClicked, ElementBounds.Fixed(20, 475, 140, 24))

                    // Footer
                    .AddSmallButton("Close", OnCloseClicked, ElementBounds.Fixed(10, 206, 80, 28))
                .EndChildElements()
                .Compose();
        }

        private void OnTitleBarCloseClicked()
        {
            TryClose();
        }

        private bool OnCloseClicked()
        {
            TryClose();
            return true;
        }

        // ---- Button handlers ----

        private bool OnVolToggleClicked()
        {
            _vsSettings.SetVolumetricEnabled(!_volEnabled);
            return true;
        }

        private bool OnVolQualityMinusClicked()
        {
            // Step samples down: 64 -> 32 -> 16
            var newQ = _volQuality >= 64 ? 32 : (_volQuality > 16 ? 16 : 16);
            _vsSettings.SetVolumetricQualitySamples(newQ);
            // Keep intensity custom override consistent if user set it
            ApplyVolumetricCustomIntensity(_volIntensity);
            return true;
        }

        private bool OnVolQualityPlusClicked()
        {
            // Step samples up: 16 -> 32 -> 64
            var newQ = _volQuality <= 16 ? 32 : (_volQuality < 64 ? 64 : 64);
            _vsSettings.SetVolumetricQualitySamples(newQ);
            ApplyVolumetricCustomIntensity(_volIntensity);
            return true;
        }

        private bool OnVolIntensityMinusClicked()
        {
            var newI = Math.Max(0f, (float)Math.Round((_volIntensity - 0.1f) * 10f) / 10f);
            _volIntensity = newI;
            ApplyVolumetricCustomIntensity(newI);
            RefreshDisplay();
            return true;
        }

        private bool OnVolIntensityPlusClicked()
        {
            var newI = Math.Min(2f, (float)Math.Round((_volIntensity + 0.1f) * 10f) / 10f);
            _volIntensity = newI;
            ApplyVolumetricCustomIntensity(newI);
            RefreshDisplay();
            return true;
        }

        private void ApplyVolumetricCustomIntensity(float intensity)
        {
            if (_effectManager.GetEffect("volumetric_lighting") is VolumetricLightingEffect vol)
            {
                vol.ApplySettings(_volEnabled, _volQuality, intensity);
            }
        }

        private bool OnSsrToggleClicked()
        {
            _vsSettings.SetSsrEnabled(!_ssrEnabled);
            return true;
        }

        private bool OnSsrStepsMinusClicked()
        {
            // Step down: 64 -> 32 -> 16 -> 16
            var newSteps = _ssrSteps >= 64 ? 32 : (_ssrSteps > 16 ? 16 : 16);
            _vsSettings.SetSsrSteps(newSteps);
            ApplySsrCustomIntensity(_ssrIntensity, newSteps);
            return true;
        }

        private bool OnSsrStepsPlusClicked()
        {
            // Step up: 16 -> 32 -> 64 -> 64
            var newSteps = _ssrSteps <= 16 ? 32 : (_ssrSteps < 64 ? 64 : 64);
            _vsSettings.SetSsrSteps(newSteps);
            ApplySsrCustomIntensity(_ssrIntensity, newSteps);
            return true;
        }

        private bool OnSsrIntensityMinusClicked()
        {
            var newI = Math.Max(0f, (float)Math.Round((_ssrIntensity - 0.1f) * 10f) / 10f);
            _ssrIntensity = newI;
            ApplySsrCustomIntensity(newI, _ssrSteps);
            RefreshDisplay();
            return true;
        }

        private bool OnSsrIntensityPlusClicked()
        {
            var newI = Math.Min(2f, (float)Math.Round((_ssrIntensity + 0.1f) * 10f) / 10f);
            _ssrIntensity = newI;
            ApplySsrCustomIntensity(newI, _ssrSteps);
            RefreshDisplay();
            return true;
        }

        private void ApplySsrCustomIntensity(float intensity, int steps)
        {
            if (_effectManager.GetEffect("screen_space_reflections") is ScreenSpaceReflectionsEffect ssr)
            {
                ssr.ApplySettings(steps, intensity);
            }
        }

        private bool OnSoftShadowsToggleClicked()
        {
            _vsSettings.SetShadowsEnabled(!_softShadowsEnabled);
            return true;
        }

        private void ReadCurrentSettings()
        {
            var (ven, vq, vint) = _vsSettings.GetVolumetricSettings();
            _volEnabled = ven;
            _volQuality = vq;
            _volIntensity = vint;

            var (sen, ssteps, sint) = _vsSettings.GetSsrSettings();
            _ssrEnabled = sen;
            _ssrSteps = ssteps;
            _ssrIntensity = sint;

            _softShadowsEnabled = _vsSettings.GetSoftShadowsEnabled();
            
            // Load all the missing settings from VSShaderSettings
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var shaderSettings = modSystem?.GetShaderSettings();
            if (shaderSettings != null)
            {
                _overlayEnabled = shaderSettings.ScreenOverlayEnabled;
                _overlayIntensity = shaderSettings.OverlayIntensity;
                _scatteringCoeff = shaderSettings.ScatteringCoefficient;
                _extinctionCoeff = shaderSettings.ExtinctionCoefficient;
                _phaseG = shaderSettings.PhaseG;
                _atmoDensity = shaderSettings.AtmosphericDensityMultiplier;
                _sunMultiplier = shaderSettings.SunLightMultiplier;
                _moonMultiplier = shaderSettings.MoonLightMultiplier;
                _godrayStrength = shaderSettings.GodrayStrength;
                _ssrStepSize = shaderSettings.SsrStepSize;
                _ssrThickness = shaderSettings.SsrThickness;
                _ssrMaxDistance = shaderSettings.SsrMaxDistance;
            }
        }

        private void RefreshDisplay()
        {
            // Only refresh the GUI when it is currently open to avoid unnecessary buffer updates
            if (!IsOpened())
            {
                return;
            }

            // Re-compose for now to refresh static text; in a later iteration, update individual elements.
            Compose();
        }

        // Event handlers to keep GUI in sync when VS settings change
        private void OnVolumetricChanged(bool enabled)
        {
            _volEnabled = enabled;
            RefreshDisplay();
        }

        private void OnVolumetricQualityChanged(int quality)
        {
            _volQuality = quality;
            // Recompute intensity from accessor for consistency
            var (_, _, intensity) = _vsSettings.GetVolumetricSettings();
            _volIntensity = intensity;
            RefreshDisplay();
        }

        private void OnSsrChanged(bool enabled)
        {
            _ssrEnabled = enabled;
            RefreshDisplay();
        }

        private void OnSsrQualityChanged(int steps)
        {
            _ssrSteps = steps;
            var (_, _, intensity) = _vsSettings.GetSsrSettings();
            _ssrIntensity = intensity;
            RefreshDisplay();
        }

        private void OnSoftShadowsChanged(bool enabled)
        {
            _softShadowsEnabled = enabled;
            RefreshDisplay();
        }

        // === MISSING BUTTON HANDLERS FOR ALL NEW SETTINGS ===

        // Screen Overlay handlers
        private bool OnOverlayToggleClicked()
        {
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("overlay_enabled", !_overlayEnabled);
                _overlayEnabled = !_overlayEnabled;
                RefreshDisplay();
                _api.Logger.Notification($"[VS Shaders] Screen overlay {(_overlayEnabled ? "enabled" : "disabled")}");
            }
            return true;
        }

        private bool OnOverlayIntensityMinusClicked()
        {
            var newIntensity = Math.Max(0f, _overlayIntensity - 0.01f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("overlay_intensity", newIntensity);
                _overlayIntensity = newIntensity;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnOverlayIntensityPlusClicked()
        {
            var newIntensity = Math.Min(1f, _overlayIntensity + 0.01f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("overlay_intensity", newIntensity);
                _overlayIntensity = newIntensity;
                RefreshDisplay();
            }
            return true;
        }

        // Advanced Volumetric handlers
        private bool OnScatteringMinusClicked()
        {
            var newValue = Math.Max(0f, _scatteringCoeff - 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("scattering_coefficient", newValue);
                _scatteringCoeff = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnScatteringPlusClicked()
        {
            var newValue = Math.Min(2f, _scatteringCoeff + 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("scattering_coefficient", newValue);
                _scatteringCoeff = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnExtinctionMinusClicked()
        {
            var newValue = Math.Max(0f, _extinctionCoeff - 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("extinction_coefficient", newValue);
                _extinctionCoeff = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnExtinctionPlusClicked()
        {
            var newValue = Math.Min(2f, _extinctionCoeff + 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("extinction_coefficient", newValue);
                _extinctionCoeff = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnPhaseMinusClicked()
        {
            var newValue = Math.Max(0f, _phaseG - 0.05f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("phase_g", newValue);
                _phaseG = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnPhasePlusClicked()
        {
            var newValue = Math.Min(1f, _phaseG + 0.05f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("phase_g", newValue);
                _phaseG = newValue;
                RefreshDisplay();
            }
            return true;
        }

        // Lighting Enhancement handlers
        private bool OnAtmosphereMinusClicked()
        {
            var newValue = Math.Max(0f, _atmoDensity - 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("atmospheric_density", newValue);
                _atmoDensity = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnAtmospherePlusClicked()
        {
            var newValue = Math.Min(3f, _atmoDensity + 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("atmospheric_density", newValue);
                _atmoDensity = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSunMinusClicked()
        {
            var newValue = Math.Max(0f, _sunMultiplier - 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("sun_multiplier", newValue);
                _sunMultiplier = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSunPlusClicked()
        {
            var newValue = Math.Min(3f, _sunMultiplier + 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("sun_multiplier", newValue);
                _sunMultiplier = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnMoonMinusClicked()
        {
            var newValue = Math.Max(0f, _moonMultiplier - 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("moon_multiplier", newValue);
                _moonMultiplier = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnMoonPlusClicked()
        {
            var newValue = Math.Min(3f, _moonMultiplier + 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("moon_multiplier", newValue);
                _moonMultiplier = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnGodrayMinusClicked()
        {
            var newValue = Math.Max(0f, _godrayStrength - 0.2f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("godray_strength", newValue);
                _godrayStrength = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnGodrayPlusClicked()
        {
            var newValue = Math.Min(5f, _godrayStrength + 0.2f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("godray_strength", newValue);
                _godrayStrength = newValue;
                RefreshDisplay();
            }
            return true;
        }

        // Advanced SSR handlers
        private bool OnSsrStepSizeMinusClicked()
        {
            var newValue = Math.Max(0.1f, _ssrStepSize - 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("ssr_step_size", newValue);
                _ssrStepSize = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSsrStepSizePlusClicked()
        {
            var newValue = Math.Min(2f, _ssrStepSize + 0.1f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("ssr_step_size", newValue);
                _ssrStepSize = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSsrThicknessMinusClicked()
        {
            var newValue = Math.Max(0.01f, _ssrThickness - 0.05f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("ssr_thickness", newValue);
                _ssrThickness = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSsrThicknessPlusClicked()
        {
            var newValue = Math.Min(1f, _ssrThickness + 0.05f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("ssr_thickness", newValue);
                _ssrThickness = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSsrMaxDistMinusClicked()
        {
            var newValue = Math.Max(10f, _ssrMaxDistance - 25f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("ssr_max_distance", newValue);
                _ssrMaxDistance = newValue;
                RefreshDisplay();
            }
            return true;
        }

        private bool OnSsrMaxDistPlusClicked()
        {
            var newValue = Math.Min(500f, _ssrMaxDistance + 25f);
            var modSystem = _api.ModLoader.GetModSystem<VsShadersModSystem>();
            var settings = modSystem?.GetShaderSettings();
            if (settings != null)
            {
                settings.UpdateSetting("ssr_max_distance", newValue);
                _ssrMaxDistance = newValue;
                RefreshDisplay();
            }
            return true;
        }

        public override void Dispose()
        {
            try
            {
                _vsSettings.VolumetricLightingChanged -= OnVolumetricChanged;
                _vsSettings.VolumetricQualityChanged -= OnVolumetricQualityChanged;
                _vsSettings.SsrChanged -= OnSsrChanged;
                _vsSettings.SsrQualityChanged -= OnSsrQualityChanged;
                _vsSettings.SoftShadowsChanged -= OnSoftShadowsChanged;
            }
            catch
            {
                // ignore
            }
            base.Dispose();
        }
    }
}
