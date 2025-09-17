using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using VSShadersPOC.VSShadersCore.Settings;

namespace VSShadersPOC.VSShadersCore.Gui
{
    /// <summary>
    /// Main configuration dialog for VS Shaders
    /// </summary>
    public class VSShaderConfigDialog : GuiDialog
    {
        private readonly VsShaderSettings settings;
        private bool isSetup = false;

        public VSShaderConfigDialog(ICoreClientAPI api, VsShaderSettings settings) : base(api)
        {
            this.settings = settings;
        }

        public override string ToggleKeyCombinationCode => "vsshaderconfig";

        private void SetupDialog()
        {
            isSetup = true;

            var dialogBounds = ElementStdBounds.AutosizedMainDialog
                .WithAlignment(EnumDialogArea.CenterMiddle);

            var font = CairoFont.WhiteSmallText();
            var titleFont = CairoFont.WhiteDetailText();

            var bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;

            SingleComposer = capi.Gui.CreateCompo("vsshader_config", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar("🌟 VS Shaders Configuration", OnTitleBarCloseClicked)
                .BeginChildElements(bgBounds);

            var currentY = GuiStyle.TitleBarHeight + 10;

            // Header
            SingleComposer.AddStaticText("Official API Volumetric Lighting Settings", titleFont, 
                ElementBounds.Fixed(0, currentY, 400, 25));
            currentY += 35;

            // Enable/Disable switch - THIS ACTUALLY ENABLES THE EFFECT
            SingleComposer.AddStaticText("🎯 Enable Enhanced Volumetric Lighting", font,
                ElementBounds.Fixed(0, currentY, 300, 20));
            SingleComposer.AddHoverText("Toggle to enable/disable all volumetric enhancements.\nThis replaces the old F8 hotkey!",
                font, 350, ElementBounds.Fixed(0, currentY, 300, 20));
            SingleComposer.AddSwitch(OnVolumetricToggle,
                ElementBounds.Fixed(320, currentY, 30, 20), "volumetric_toggle");
            currentY += 35;

            // Quality setting
            SingleComposer.AddStaticText("Quality (Raymarch Samples)", font,
                ElementBounds.Fixed(0, currentY, 300, 20));
            SingleComposer.AddHoverText("Higher values = better quality but lower performance\n8-64 samples (default: 32)",
                font, 300, ElementBounds.Fixed(0, currentY, 300, 20));
            SingleComposer.AddNumberInput(
                ElementBounds.Fixed(320, currentY, 80, 25), OnQualityChanged, font, "quality_input");
            currentY += 35;

            // Intensity slider
            SingleComposer.AddStaticText("Intensity", font,
                ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddHoverText("Controls the overall strength of volumetric lighting",
                font, 250, ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddSlider(OnIntensitySlider,
                ElementBounds.Fixed(220, currentY, 180, 20), "intensity_slider");
            currentY += 30;

            // Scattering coefficient
            SingleComposer.AddStaticText("Light Scattering", font,
                ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddHoverText("How much light scatters through the atmosphere",
                font, 250, ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddSlider(OnScatteringSlider,
                ElementBounds.Fixed(220, currentY, 180, 20), "scattering_slider");
            currentY += 30;

            // Phase function parameter
            SingleComposer.AddStaticText("Forward/Back Scatter", font,
                ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddHoverText("Controls forward vs backward light scattering\n-0.9 = back scatter, +0.9 = forward scatter",
                font, 250, ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddSlider(OnPhaseSlider,
                ElementBounds.Fixed(220, currentY, 180, 20), "phase_slider");
            currentY += 30;

            // Sun/Moon multipliers
            SingleComposer.AddStaticText("Sun Light Multiplier", font,
                ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddHoverText("Enhances sun light for more dramatic effects",
                font, 250, ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddSlider(OnSunMultSlider,
                ElementBounds.Fixed(220, currentY, 180, 20), "sun_mult_slider");
            currentY += 30;

            SingleComposer.AddStaticText("Moon Light Multiplier", font,
                ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddHoverText("Enhances moon light for atmospheric night scenes",
                font, 250, ElementBounds.Fixed(0, currentY, 200, 20));
            SingleComposer.AddSlider(OnMoonMultSlider,
                ElementBounds.Fixed(220, currentY, 180, 20), "moon_mult_slider");
            currentY += 40;

            // Buttons
            SingleComposer.AddSmallButton("Reset to Defaults", OnResetDefaults,
                ElementBounds.Fixed(0, currentY, 140, 25));
            SingleComposer.AddSmallButton("Advanced Settings", OnAdvancedSettings,
                ElementBounds.Fixed(160, currentY, 140, 25));
            SingleComposer.AddSmallButton("Close", OnCloseButtonClicked,
                ElementBounds.Fixed(320, currentY, 80, 25));

            SingleComposer.EndChildElements().Compose();
        }

        public override bool TryOpen()
        {
            if (!isSetup)
            {
                SetupDialog();
            }

            if (!base.TryOpen())
                return false;

            RefreshValues();
            return true;
        }

        private void RefreshValues()
        {
            if (!IsOpened()) return;

            try
            {
                SingleComposer.GetSwitch("volumetric_toggle").On = settings.VolumetricLightingEnabled;
                SingleComposer.GetNumberInput("quality_input").SetValue(settings.VolumetricQuality);
                
                SingleComposer.GetSlider("intensity_slider").SetValues((int)(settings.VolumetricIntensity * 50), 0, 100, 1);
                SingleComposer.GetSlider("scattering_slider").SetValues((int)(settings.ScatteringCoefficient * 100), 0, 100, 1);
                SingleComposer.GetSlider("phase_slider").SetValues((int)((settings.PhaseG + 0.9f) / 1.8f * 100), 0, 100, 1);
                SingleComposer.GetSlider("sun_mult_slider").SetValues((int)(settings.SunLightMultiplier / 3.0f * 100), 0, 100, 1);
                SingleComposer.GetSlider("moon_mult_slider").SetValues((int)(settings.MoonLightMultiplier / 3.0f * 100), 0, 100, 1);
            }
            catch (Exception ex)
            {
                capi.Logger.Error($"[VS Shaders] Error refreshing GUI values: {ex.Message}");
            }
        }

        private void OnVolumetricToggle(bool enabled)
        {
            settings.UpdateBool("volumetric_enabled", enabled);
            capi.Logger.Notification($"[VS Shaders] 🎯 Enhanced volumetric lighting {(enabled ? "✅ ENABLED" : "❌ DISABLED")}");
            
            if (enabled)
            {
                capi.Logger.Notification("[VS Shaders] 🌟 Effect is now active - move other sliders to see changes!");
            }
            else
            {
                capi.Logger.Notification("[VS Shaders] 💤 Effect disabled - enable it to see volumetric changes");
            }
        }

        private void OnQualityChanged(string value)
        {
            if (int.TryParse(value, out int quality))
            {
                settings.UpdateQuality(quality);
            }
        }

        private bool OnIntensitySlider(int value)
        {
            float intensity = value / 100.0f * 2.0f; // 0-2.0 range
            settings.UpdateFloat("intensity", intensity);
            return true;
        }

        private bool OnScatteringSlider(int value)
        {
            float scattering = value / 100.0f; // 0-1.0 range
            settings.UpdateFloat("scattering", scattering);
            return true;
        }

        private bool OnPhaseSlider(int value)
        {
            float phase = (value / 100.0f * 1.8f) - 0.9f; // -0.9 to +0.9 range
            settings.UpdateFloat("phase", phase);
            return true;
        }

        private bool OnSunMultSlider(int value)
        {
            float mult = value / 100.0f * 3.0f; // 0-3.0 range
            settings.UpdateFloat("sun_mult", mult);
            return true;
        }

        private bool OnMoonMultSlider(int value)
        {
            float mult = value / 100.0f * 3.0f; // 0-3.0 range
            settings.UpdateFloat("moon_mult", mult);
            return true;
        }

        private bool OnResetDefaults()
        {
            settings.ResetToDefaults();
            RefreshValues();
            capi.Logger.Notification("[VS Shaders] Settings reset to defaults");
            return true;
        }

        private bool OnAdvancedSettings()
        {
            TryClose();
            new VSShaderAdvancedDialog(capi, settings).TryOpen();
            return true;
        }

        private void OnTitleBarCloseClicked()
        {
            TryClose();
        }

        private bool OnCloseButtonClicked()
        {
            TryClose();
            return true;
        }
    }
}
