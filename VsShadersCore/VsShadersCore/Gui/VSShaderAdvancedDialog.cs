using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using VSShadersPOC.VSShadersCore.Settings;

namespace VSShadersPOC.VSShadersCore.Gui
{
    /// <summary>
    /// Advanced configuration dialog for fine-tuning shader parameters
    /// </summary>
    public class VSShaderAdvancedDialog : GuiDialog
    {
        private readonly VsShaderSettings settings;
        private bool isSetup = false;

        public VSShaderAdvancedDialog(ICoreClientAPI api, VsShaderSettings settings) : base(api)
        {
            this.settings = settings;
        }

        public override string ToggleKeyCombinationCode => null;

        private void SetupDialog()
        {
            isSetup = true;

            var dialogBounds = ElementStdBounds.AutosizedMainDialog
                .WithAlignment(EnumDialogArea.CenterMiddle)
                .WithFixedWidth(480);

            var font = CairoFont.WhiteSmallText();
            var titleFont = CairoFont.WhiteDetailText();

            var bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;

            SingleComposer = capi.Gui.CreateCompo("vsshader_advanced", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar("🔧 Advanced Volumetric Lighting Settings", OnTitleBarCloseClicked)
                .BeginChildElements(bgBounds);

            var currentY = GuiStyle.TitleBarHeight + 10;

            // Warning text
            SingleComposer.AddStaticText("⚠️ Advanced Settings - Modify with care!", titleFont, 
                ElementBounds.Fixed(0, currentY, 450, 25));
            currentY += 35;

            SingleComposer.AddStaticText("These settings control the physics simulation of volumetric lighting.", font, 
                ElementBounds.Fixed(0, currentY, 450, 20));
            currentY += 35;

            // Physics Parameters Section
            SingleComposer.AddStaticText("Physics Parameters", titleFont, 
                ElementBounds.Fixed(0, currentY, 450, 25));
            currentY += 30;

            // Extinction coefficient
            SingleComposer.AddStaticText("Light Extinction", font,
                ElementBounds.Fixed(0, currentY, 220, 20));
            SingleComposer.AddHoverText("How much light gets absorbed by the atmosphere\n0 = no absorption, 1 = maximum absorption",
                font, 350, ElementBounds.Fixed(0, currentY, 220, 20));
            SingleComposer.AddSlider(OnExtinctionSlider,
                ElementBounds.Fixed(240, currentY, 200, 20), "extinction_slider");
            currentY += 35;

            // Atmospheric density multiplier
            SingleComposer.AddStaticText("Atmospheric Density", font,
                ElementBounds.Fixed(0, currentY, 220, 20));
            SingleComposer.AddHoverText("Multiplier for atmospheric fog density\nHigher values = thicker atmosphere",
                font, 350, ElementBounds.Fixed(0, currentY, 220, 20));
            SingleComposer.AddSlider(OnAtmoDensitySlider,
                ElementBounds.Fixed(240, currentY, 200, 20), "atmo_density_slider");
            currentY += 45;

            /*
            SingleComposer.AddStaticText("Demo Effects", titleFont, 
                ElementBounds.Fixed(0, currentY, 450, 25));
            currentY += 30;

            // Screen overlay toggle
            SingleComposer.AddStaticText("Enable Screen Overlay Demo", font,
                ElementBounds.Fixed(0, currentY, 320, 20));
            SingleComposer.AddSwitch(OnOverlayToggle,
                ElementBounds.Fixed(340, currentY, 30, 20), "overlay_toggle");
            currentY += 30;

            // Screen overlay intensity
            SingleComposer.AddStaticText("Overlay Intensity", font,
                ElementBounds.Fixed(0, currentY, 220, 20));
            SingleComposer.AddHoverText("Intensity of the demo screen overlay effect",
                font, 350, ElementBounds.Fixed(0, currentY, 220, 20));
            SingleComposer.AddSlider(OnOverlayIntensitySlider,
                ElementBounds.Fixed(240, currentY, 200, 20), "overlay_intensity_slider");
            currentY += 40;
            */

            // Technical Information
            SingleComposer.AddStaticText("Technical Information", titleFont, 
                ElementBounds.Fixed(0, currentY, 450, 25));
            currentY += 30;

            SingleComposer.AddStaticText("• Uses Henyey-Greenstein phase function for realistic scattering", font, 
                ElementBounds.Fixed(10, currentY, 440, 20));
            currentY += 22;
            SingleComposer.AddStaticText("• GPU-optimized raymarching with atmospheric noise", font, 
                ElementBounds.Fixed(10, currentY, 440, 20));
            currentY += 22;
            SingleComposer.AddStaticText("• 100% Official API - no Harmony patches required", font, 
                ElementBounds.Fixed(10, currentY, 440, 20));
            currentY += 22;
            SingleComposer.AddStaticText("• Automatic integration with fog, weather, and day/night cycles", font, 
                ElementBounds.Fixed(10, currentY, 440, 20));
            currentY += 35;

            // Buttons
            SingleComposer.AddSmallButton("← Back to Main", OnBackToMain,
                ElementBounds.Fixed(0, currentY, 120, 25));
            SingleComposer.AddSmallButton("Reset Advanced", OnResetAdvanced,
                ElementBounds.Fixed(140, currentY, 120, 25));
            SingleComposer.AddSmallButton("Close", OnCloseButtonClicked,
                ElementBounds.Fixed(280, currentY, 80, 25));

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
                SingleComposer.GetSlider("extinction_slider").SetValues((int)(settings.ExtinctionCoefficient * 100), 0, 100, 1);
                SingleComposer.GetSlider("atmo_density_slider").SetValues((int)(settings.AtmosphericDensityMultiplier / 3.0f * 100), 0, 100, 1);
                SingleComposer.GetSwitch("overlay_toggle").On = settings.ScreenOverlayEnabled;
                SingleComposer.GetSlider("overlay_intensity_slider").SetValues((int)(settings.OverlayIntensity * 100), 0, 100, 1);
            }
            catch (Exception ex)
            {
                capi.Logger.Error($"[VS Shaders] Error refreshing advanced GUI values: {ex.Message}");
            }
        }

        private bool OnExtinctionSlider(int value)
        {
            float extinction = value / 100.0f; // 0-1.0 range
            settings.UpdateFloat("extinction", extinction);
            capi.Logger.Notification($"[VS Shaders] Light extinction set to {extinction:F2}");
            return true;
        }

        private bool OnAtmoDensitySlider(int value)
        {
            float density = value / 100.0f * 3.0f; // 0-3.0 range
            settings.UpdateFloat("atmo_density", density);
            capi.Logger.Notification($"[VS Shaders] Atmospheric density set to {density:F2}");
            return true;
        }

        private bool OnOverlayToggle(bool enabled)
        {
            settings.UpdateBool("overlay_enabled", enabled);
            capi.Logger.Notification($"[VS Shaders] Screen overlay {(enabled ? "enabled" : "disabled")}");
            return true;
        }

        private bool OnOverlayIntensitySlider(int value)
        {
            float intensity = value / 100.0f; // 0-1.0 range
            settings.UpdateFloat("overlay_intensity", intensity);
            capi.Logger.Notification($"[VS Shaders] Overlay intensity set to {intensity:F2}");
            return true;
        }

        private bool OnBackToMain()
        {
            TryClose();
            new VSShaderConfigDialog(capi, settings).TryOpen();
            return true;
        }

        private bool OnResetAdvanced()
        {
            // Reset only advanced settings to defaults
            settings.UpdateFloat("extinction", 0.9f);
            settings.UpdateFloat("atmo_density", 1.0f);
            settings.UpdateBool("overlay_enabled", false);
            settings.UpdateFloat("overlay_intensity", 0.1f);
            
            RefreshValues();
            capi.Logger.Notification("[VS Shaders] Advanced settings reset to defaults");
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
