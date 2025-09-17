using Vintagestory.API.Client;
using VSShadersPOC.VSShadersCore.Settings;

namespace VSShadersPOC.VSShadersCore.Enhancements
{
    /// <summary>
    /// Interface for shader enhancement strategies
    /// </summary>
    public interface IShaderEnhancer
    {
        string ShaderType { get; }
        bool CanEnhance(IShaderProgram shader);
        bool ApplyEnhancement(IShaderProgram shader, EnhancementParameters parameters);
    }

    /// <summary>
    /// Parameters for shader enhancement
    /// </summary>
    public struct EnhancementParameters
    {
        public float Intensity { get; set; }
        public float ScatteringFactor { get; set; }
        public float ExtinctionFactor { get; set; }
        public float DynamicStrength { get; set; }
        public VsShaderSettings Settings { get; set; }
    }
}
