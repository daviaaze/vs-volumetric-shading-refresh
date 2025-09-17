using System;
using Vintagestory.API.Client;
using VSShadersPOC.VSShadersCore.Settings;
using VSShadersPOC.VSShadersCore.Enhancements;
using VSShadersPOC.VSShadersCore.Services;
using static VSShadersPOC.VSShadersCore.FramebufferValidator;

namespace VSShadersPOC.VSShadersCore.Effects
{
    /// <summary>
    /// Clean, modular volumetric lighting effect using domain-driven design
    /// </summary>
    public class VolumetricLightingEffect : BaseShaderEffect
    {
        public override string Name => "volumetric_lighting";
        public override EnumRenderStage PreferredStage => EnumRenderStage.AfterOIT;
        public override double RenderOrder => 0.1;
        public override int RenderRange => 99;

        private readonly ShaderEnhancementFactory _enhancementFactory;
        private VsShaderSettings _settings;
        private bool _hasLoggedStartup;

        private int _quality = 32;
        private float _intensity = 0.7f;

        public VolumetricLightingEffect(ICoreClientAPI api, ShaderRegistry shaderRegistry)
            : base(api, shaderRegistry)
        {
            _enhancementFactory = new ShaderEnhancementFactory(api);
        }

        public override void Initialize()
        {
            Api.Logger.Notification("[VS Shaders] Initializing Volumetric Lighting Effect");
        }

        public override void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            if (!Enabled || _settings == null)
                return;

            if (stage != PreferredStage) return;
            
            // Log once that we're running
            if (!_hasLoggedStartup)
            {
                Api.Logger.Notification("[VS Shaders] Volumetric lighting active");
                _hasLoggedStartup = true;
            }

            EnhanceShaders();
        }

        private void EnhanceShaders()
        {
            try
            {
                var dayLight = Api.World.Calendar.DayLightStrength;
                var sunPosition = Api.World.Calendar.SunPosition;

                // Calculate enhancement parameters
                var result = VolumetricCalculationService.CalculateEnhancement(dayLight, sunPosition, _settings);
                
                // Try to enhance available shaders
                EnhanceShaderType(EnumShaderProgram.Standard, result);
                EnhanceShaderType(EnumShaderProgram.Godrays, result);
            }
            catch (Exception ex)
            {
                Api.Logger.Error($"[VS Shaders] Enhancement error: {ex.Message}");
            }
        }

        private void EnhanceShaderType(EnumShaderProgram shaderType, EnhancementResult result)
        {
            var shader = Api.Render.GetEngineShader(shaderType);
            if (shader == null)
                return;

            var enhancer = _enhancementFactory.GetEnhancer(shader);
            if (enhancer == null)
                return;

            var parameters = VolumetricCalculationService.ToParameters(result, _settings);
            if (shaderType == EnumShaderProgram.Standard)
                parameters.Intensity = result.StandardValue; // Use boosted value for standard shader

            enhancer.ApplyEnhancement(shader, parameters);
            
            if (shaderType != EnumShaderProgram.Godrays) return;
            var frameBuffers = Api.Render.FrameBuffers;
            if (frameBuffers.Count > (int)EnumFrameBuffer.GodRays)
            {
                var godrayFB = frameBuffers[(int)EnumFrameBuffer.GodRays];
                if (ValidateFramebufferCompleteness(Api, "GodRays", godrayFB))
                {
                }
                else
                {
                    Api.Logger.Warning("[VS Shaders] GodRays framebuffer validation failed - using fallback rendering");
                }
            }
        }

        public void UpdateSettings(VsShaderSettings newSettings)
        {
            _settings = newSettings;
            if (_settings is { VolumetricLightingEnabled: true })
            {
                Api.Logger.Notification("[VS Shaders] Volumetric settings updated, effect ready");
            }
        }

        public void ApplySettings(bool enabled, int quality, float intensity)
        {
            Enabled = enabled;
            _quality = Math.Max(16, quality);
            _intensity = Math.Max(0f, intensity);
        }

        public override void Reload()
        {
            Api.Logger.Notification("[VS Shaders] Reloading Volumetric Lighting Effect");
        }

        public override void OnViewportResize(int width, int height)
        {
            // Volumetric lighting uses engine shaders - no custom FBOs to resize
            
            // This effect enhances existing VS engine shaders which handle their own resize events
            // No additional action needed
        }

        public override void Dispose()
        {
        }
    }
}
