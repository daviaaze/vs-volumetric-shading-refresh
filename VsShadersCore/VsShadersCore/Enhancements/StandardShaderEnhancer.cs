using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace VSShadersPOC.VSShadersCore.Enhancements
{
    /// <summary>
    /// </summary>
    public class StandardShaderEnhancer : IShaderEnhancer
    {
        private readonly ICoreClientAPI api;

        public string ShaderType => "Standard";

        public StandardShaderEnhancer(ICoreClientAPI api)
        {
            this.api = api;
        }

        public bool CanEnhance(IShaderProgram shader)
        {
            return shader is IStandardShaderProgram;
        }

        public bool ApplyEnhancement(IShaderProgram shader, EnhancementParameters parameters)
        {
            if (!(shader is IStandardShaderProgram standardShader))
                return false;

            bool anySuccess = false;

            try
            {
                shader.Use();

                try
                {
                    standardShader.ExtraGodray = parameters.Intensity;
                    anySuccess = true;
                }
                catch (Exception ex)
                {
                    api.Logger.Warning($"[VS Shaders] ExtraGodray failed: {ex.Message}");
                }

                // Apply fog enhancements
                try
                {
                    standardShader.FogDensityIn = 0.8f + (parameters.ScatteringFactor * 1.2f);
                    standardShader.FogMinIn = 0.1f + (parameters.ExtinctionFactor * 0.2f);
                    anySuccess = true;
                }
                catch (Exception ex)
                {
                    api.Logger.Warning($"[VS Shaders] Fog properties failed: {ex.Message}");
                }

                // Apply generic uniforms
                anySuccess |= TrySetUniforms(shader, parameters);
            }
            finally
            {
                try
                {
                    shader.Stop();
                }
                catch (Exception ex)
                {
                    api.Logger.Warning($"[VS Shaders] Error stopping shader: {ex.Message}");
                }
            }

            return anySuccess;
        }

        private bool TrySetUniforms(IShaderProgram shader, EnhancementParameters parameters)
        {
            var uniforms = new[]
            {
                ("extraGodray", parameters.Intensity),
                ("fogDensityIn", 0.8f + parameters.ScatteringFactor),
                ("fogMinIn", 0.1f + parameters.ExtinctionFactor)
            };

            bool anySuccess = false;
            foreach (var (name, value) in uniforms)
            {
                try
                {
                    shader.Uniform(name, value);
                    anySuccess = true;
                }
                catch
                {
                    // Uniform not available
                }
            }

            return anySuccess;
        }
    }
}
