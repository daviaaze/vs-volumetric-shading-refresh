using Vintagestory.API.Client;
using Vintagestory.API.Common;
using VSShadersPOC.VSShadersCore.Effects;
using VSShadersPOC.VSShadersCore.Settings;
using System;
using JetBrains.Annotations;
using VSShadersPOC.VSShadersCore.Gui;

namespace VSShadersPOC.VSShadersCore
{
    [UsedImplicitly]
    public class VsShadersModSystem : ModSystem
    {
        private ICoreClientAPI _api;
        private ShaderRegistry _shaderRegistry;
        private EffectManager _effectManager;
        private ScreenOverlayEffect _screenOverlayEffect;
        private VsGraphicsOnlySettings _vsGraphicsSettings;
        private VsShaderSettings _shaderSettings;
        private ShaderSettingsDialog _settingsDialog;
        
        private int _lastFrameWidth = -1;
        private int _lastFrameHeight = -1;
        
        public override bool ShouldLoad(EnumAppSide forSide) 
            => forSide == EnumAppSide.Client;

        public override void StartClientSide(ICoreClientAPI api)
        {
            _api = api;
            
            // Initialize settings
            _shaderSettings = new VsShaderSettings(api);
            
            // Initialize shader registry and effect manager
            _shaderRegistry = new ShaderRegistry(api);
            _effectManager = new EffectManager(api);
            
            _vsGraphicsSettings = new VsGraphicsOnlySettings(api);
            
            // Initialize effects with VS graphics integration
            var volumetricEffect = new VolumetricLightingEffect(api, _shaderRegistry);
            _effectManager.RegisterEffect("volumetric_lighting", volumetricEffect);
            
            // Initialize Screen Overlay effect for demonstration
            _screenOverlayEffect = new ScreenOverlayEffect(api, _shaderRegistry);
            _effectManager.RegisterEffect("screen_overlay", _screenOverlayEffect);
            
            // Initialize Screen-Space Reflections effect
            var ssrEffect = new ScreenSpaceReflectionsEffect(api, _shaderRegistry);
            _effectManager.RegisterEffect("screen_space_reflections", ssrEffect);

            // Apply initial settings from VS graphics to effects
            var (vEnabled, vQuality, vIntensity) = _vsGraphicsSettings.GetVolumetricSettings();
            volumetricEffect.Enabled = vEnabled;
            volumetricEffect.ApplySettings(vEnabled, vQuality, vIntensity);

            var (sEnabled, sSteps, sIntensity) = _vsGraphicsSettings.GetSsrSettings();
            ssrEffect.Enabled = sEnabled;
            ssrEffect.ApplySettings(sSteps, sIntensity);
            
            // Listen for VS graphics setting changes and update effects
            _vsGraphicsSettings.VolumetricLightingChanged += (enabled) =>
            {
                if (_effectManager.GetEffect("volumetric_lighting") is not VolumetricLightingEffect volumetricLightingEffect)
                    return;

                volumetricLightingEffect.Enabled = enabled;

                // Apply the full settings tuple after the change
                var (en, q, inten) = _vsGraphicsSettings.GetVolumetricSettings();
                volumetricLightingEffect.ApplySettings(en, q, inten);

                var status = enabled ? "enabled" : "disabled";
                api.Logger.Notification($"[VS Shaders] Volumetric lighting {status} via VS graphics settings");
            };

            _vsGraphicsSettings.VolumetricQualityChanged += (quality) =>
            {
                if (_effectManager.GetEffect("volumetric_lighting") is not VolumetricLightingEffect volumetricLightingEffect) return;

                var (en, q, inten) = _vsGraphicsSettings.GetVolumetricSettings();
                volumetricLightingEffect.ApplySettings(en, q, inten);

                api.Logger.Notification($"[VS Shaders] Volumetric quality: {quality} samples (via VS)");
            };
            
            _vsGraphicsSettings.SsrChanged += enabled =>
            {
                if (_effectManager.GetEffect("screen_space_reflections") is not ScreenSpaceReflectionsEffect
                    screenSpaceReflectionsEffect) return;

                screenSpaceReflectionsEffect.Enabled = enabled;

                var (_, steps, intensity) = _vsGraphicsSettings.GetSsrSettings();
                screenSpaceReflectionsEffect.ApplySettings(steps, intensity);

                var status = enabled ? "enabled" : "disabled";
                api.Logger.Notification($"[VS Shaders] SSR {status} via VS graphics settings");
            };

            _vsGraphicsSettings.SsrQualityChanged += steps =>
            {
                if (_effectManager.GetEffect("screen_space_reflections") is not ScreenSpaceReflectionsEffect
                    screenSpaceReflectionsEffect) return;

                var (_, s, intensity) = _vsGraphicsSettings.GetSsrSettings();
                screenSpaceReflectionsEffect.ApplySettings(s, intensity);

                api.Logger.Notification($"[VS Shaders] SSR steps: {steps} (via VS)");
            };
            
            // Register event handlers
            api.Event.ReloadShader += OnReloadShaders;
            api.Event.LevelFinalize += OnLevelFinalize;
            
            // Note: VS may not have a direct viewport resize event, but we can track frame size changes
            api.Event.RegisterGameTickListener(CheckViewportResize, 1000); // Check every second
            
            // Register hotkey: default C; handler enforces Ctrl modifier
            api.Input.RegisterHotKey(
                "vsshaders-config",
                "VS Shaders: Open Settings",
                GlKeys.C,
                HotkeyType.GUIOrOtherControls,
                false,
                true,
                true
            );
            api.Input.SetHotKeyHandler("vsshaders-config",_ =>
            {
                try
                {
                    _settingsDialog ??= new ShaderSettingsDialog(api, _effectManager, _vsGraphicsSettings);

                    if (_settingsDialog.IsOpened())
                    {
                        _settingsDialog.TryClose();
                    }
                    else
                    {
                        _settingsDialog.TryOpen();
                    }
                }
                catch (Exception ex)
                {
                    api.Logger.Error($"[VS Shaders] Error toggling settings GUI: {ex.Message}");
                }
                return true;
            });

            api.Logger.Notification("[VS Shaders] Ready! Effects controlled via VS Graphics Settings");
        }

        private void OnLevelFinalize()
        {
            _effectManager.InitializeEffects();
            _api.Logger.Notification("[VS Shaders] Effects initialized");
        }

        private bool OnReloadShaders()
        {
            try
            {
                // Reload all shaders and let effects rebind without recreating meshes
                _shaderRegistry?.ReloadShaders();
                _effectManager?.ReloadEffects();

                _api.Logger.Notification("[VS Shaders] Shaders and effects reloaded successfully");
                return true;
            }
            catch (Exception ex)
            {
                _api.Logger.Error($"[VS Shaders] Error reloading shaders/effects: {ex.Message}");
                return false;
            }
        }

        public VsShaderSettings GetShaderSettings() => _shaderSettings;

        private void CheckViewportResize(float deltaTime)
        {
            // Check if viewport size has changed (RENDER-STAGES-MATRIX-RULES.md compliance)
            var currentWidth = _api.Render.FrameWidth;
            var currentHeight = _api.Render.FrameHeight;

            if (_lastFrameWidth != currentWidth || _lastFrameHeight != currentHeight)
            {
                
                // Notify all effects of the viewport change
                _effectManager?.NotifyViewportResize(currentWidth, currentHeight);
                
                // Update tracking variables
                _lastFrameWidth = currentWidth;
                _lastFrameHeight = currentHeight;
            }
        }

        public override void Dispose()
        {
            _settingsDialog?.Dispose();
            _screenOverlayEffect?.Dispose();
            _effectManager?.Dispose();
            _shaderRegistry?.Dispose();
            
            base.Dispose();
        }
    }
}