using System;
using Vintagestory.API.Client;

namespace VSShadersPOC.VSShadersCore.Enhancements
{
    /// <summary>
    /// Enhances godray-specific shaders
    /// </summary>
    public class GodrayShaderEnhancer : IShaderEnhancer
    {
        private readonly ICoreClientAPI _api;

        public string ShaderType => "Godray";

        public GodrayShaderEnhancer(ICoreClientAPI api)
        {
            _api = api;
        }

        public bool CanEnhance(IShaderProgram shader)
        {
            return shader?.GetType().Name == "ShaderProgramGodrays";
        }

        public bool ApplyEnhancement(IShaderProgram shader, EnhancementParameters parameters)
        {
            var anySuccess = false;

            try
            {
                shader.Use();

                // Apply discovered godray-specific uniforms
                var godrayUniforms = new[]
                {
                    ("DirectionIn", parameters.Intensity),
                    ("IGlobalTimeIn", parameters.Intensity * 10.0f),
                    ("Dusk", parameters.Intensity > 1.0f ? 1 : 0)
                };

                foreach (var (name, value) in godrayUniforms)
                {
                    try
                    {
                        if (name == "Dusk")
                            shader.Uniform(name, (int)value);
                        else
                            shader.Uniform(name, value);
                        anySuccess = true;
                    }
                    catch
                    {
                        // Uniform not available
                    }
                }

                // Try generic intensity uniforms
                var intensityUniforms = new[]
                {
                    "intensity", "strength", "multiplier", "brightness", "factor",
                    "godrayIntensity", "lightIntensity", "volumetricStrength"
                };

                foreach (var uniformName in intensityUniforms)
                {
                    try
                    {
                        shader.Uniform(uniformName, parameters.Intensity);
                        anySuccess = true;
                    }
                    catch
                    {
                        // Uniform not available
                    }
                }
            }
            finally
            {
                try
                {
                    shader.Stop();
                }
                catch (Exception ex)
                {
                    _api.Logger.Warning($"[VS Shaders] Error stopping godray shader: {ex.Message}");
                }
            }

            return anySuccess;
        }
    }
}
