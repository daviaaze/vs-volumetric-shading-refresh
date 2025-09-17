using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;

namespace VSShadersPOC.VSShadersCore.Enhancements
{
    /// <summary>
    /// Factory for creating and managing shader enhancers
    /// </summary>
    public class ShaderEnhancementFactory
    {
        private readonly List<IShaderEnhancer> enhancers;
        private readonly ICoreClientAPI api;

        public ShaderEnhancementFactory(ICoreClientAPI api)
        {
            this.api = api;
            this.enhancers = new List<IShaderEnhancer>
            {
                new StandardShaderEnhancer(api),
                new GodrayShaderEnhancer(api)
            };
        }

        /// <summary>
        /// Get the appropriate enhancer for a shader
        /// </summary>
        public IShaderEnhancer GetEnhancer(IShaderProgram shader)
        {
            return enhancers.FirstOrDefault(e => e.CanEnhance(shader));
        }

        /// <summary>
        /// Get all available enhancers
        /// </summary>
        public IEnumerable<IShaderEnhancer> GetAllEnhancers()
        {
            return enhancers.AsReadOnly();
        }

        /// <summary>
        /// Add a custom enhancer
        /// </summary>
        public void RegisterEnhancer(IShaderEnhancer enhancer)
        {
            enhancers.Add(enhancer);
            api.Logger.Notification($"[VS Shaders] Registered enhancer: {enhancer.ShaderType}");
        }
    }
}
