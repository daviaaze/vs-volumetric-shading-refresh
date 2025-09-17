using Vintagestory.API.Client;

namespace VSShadersPOC.VSShadersCore.Effects
{
    public interface IShaderEffect : IRenderer
    {
        string Name { get; }
        EnumRenderStage PreferredStage { get; }
        bool Enabled { get; set; }

        void Initialize();
        void Reload();
        void OnViewportResize(int width, int height);
    }

    public abstract class BaseShaderEffect : IShaderEffect
    {
        protected readonly ICoreClientAPI Api;
        protected readonly ShaderRegistry ShaderRegistry;

        public abstract string Name { get; }
        public abstract EnumRenderStage PreferredStage { get; }
        public bool Enabled { get; set; } = true;
        
        // IRenderer implementation
        public virtual double RenderOrder => 0.5;
        public virtual int RenderRange => 99;

        protected BaseShaderEffect(ICoreClientAPI api, ShaderRegistry shaderRegistry)
        {
            Api = api;
            ShaderRegistry = shaderRegistry;
        }

        public abstract void Initialize();
        public abstract void OnRenderFrame(float deltaTime, EnumRenderStage stage);
        public abstract void Reload();
        public abstract void OnViewportResize(int width, int height);
        public abstract void Dispose();
    }
}
