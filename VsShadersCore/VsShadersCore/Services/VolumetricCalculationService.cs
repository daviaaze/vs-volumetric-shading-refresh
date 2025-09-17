using System;
using Vintagestory.API.MathTools;
using VSShadersPOC.VSShadersCore.Settings;
using VSShadersPOC.VSShadersCore.Enhancements;

namespace VSShadersPOC.VSShadersCore.Services
{
    /// <summary>
    /// Service for calculating volumetric lighting parameters
    /// </summary>
    public abstract class VolumetricCalculationService
    {
        /// <summary>
        /// Calculate enhancement parameters based on environment and settings
        /// </summary>
        public static EnhancementResult CalculateEnhancement(
            float dayLight, 
            Vec3f sunPosition, 
            VsShaderSettings settings)
        {
            var dynamicStrength = CalculateDynamicGodrayStrength(dayLight, sunPosition);
            var scatteringFactor = 0.5f + settings.ScatteringCoefficient * 1.5f;
            var extinctionFactor = 1.0f - settings.ExtinctionCoefficient * 0.5f;
            var phaseFactor = 1.0f + settings.PhaseG * 0.3f;
            var densityFactor = settings.AtmosphericDensityMultiplier;

            const float baseMultiplier = 3.0f;
            const float standardBoost = 2.0f;

            var finalValue = dynamicStrength * settings.GodrayStrength * settings.VolumetricIntensity 
                           * scatteringFactor * extinctionFactor * phaseFactor * densityFactor * baseMultiplier;

            return new EnhancementResult
            {
                FinalValue = finalValue,
                StandardValue = finalValue * standardBoost,
                ScatteringFactor = scatteringFactor,
                ExtinctionFactor = extinctionFactor,
                DynamicStrength = dynamicStrength
            };
        }

        private static float CalculateDynamicGodrayStrength(float dayLight, Vec3f sunPosition)
        {
            var timeMultiplier = dayLight switch
            {
                > 0.1f and < 0.3f => 2.0f, // Golden hour
                > 0.7f => 1.5f,             // Bright day
                < 0.1f => 0.1f,             // Night
                _ => 1.0f                                 // Default
            };

            var sunAngle = Math.Abs(sunPosition.Y);
            var angleMultiplier = Math.Max(0.5f, 2.0f - sunAngle * 2.0f);

            return timeMultiplier * angleMultiplier * dayLight;
        }

        /// <summary>
        /// Convert calculation result to enhancement parameters
        /// </summary>
        public static EnhancementParameters ToParameters(EnhancementResult result, VsShaderSettings settings)
        {
            return new EnhancementParameters
            {
                Intensity = result.FinalValue,
                ScatteringFactor = result.ScatteringFactor,
                ExtinctionFactor = result.ExtinctionFactor,
                DynamicStrength = result.DynamicStrength,
                Settings = settings
            };
        }
    }

    /// <summary>
    /// Result of enhancement calculations
    /// </summary>
    public struct EnhancementResult
    {
        public float FinalValue { get; init; }
        public float StandardValue { get; init; }
        public float ScatteringFactor { get; init; }
        public float ExtinctionFactor { get; init; }
        public float DynamicStrength { get; init; }
    }
}
