using System;
using Vintagestory.API.Client;
using VSShadersPOC.VSShadersCore;

namespace VSShadersPOC.VSShadersCore.Effects
{
    public class ScreenOverlayEffect : BaseShaderEffect
    {
        public override string Name => "Screen Overlay";
        public override EnumRenderStage PreferredStage => EnumRenderStage.AfterFinalComposition;
        public override double RenderOrder => 0.99; // Ensure overlay is last within its stage
        
        private IShaderProgram _overlayShader;
        private ShaderUniformManager _uniformManager;
        private MeshRef _quadMesh;
        private double _timeAccumulator;
        
        public ScreenOverlayEffect(ICoreClientAPI api, ShaderRegistry shaderRegistry) 
            : base(api, shaderRegistry)
        {
        }
        

        public override void Initialize()
        {
            Api.Logger.Notification("[VS Shaders] Initializing Screen Overlay Effect...");
            
            // Check if screen overlay is enabled in settings (defaults to false)
            var settings = Api.ModLoader.GetModSystem<VsShadersModSystem>()?.GetShaderSettings();
            if (settings?.ScreenOverlayEnabled != true)
            {
                Enabled = false;
                Api.Logger.Notification("[VS Shaders] Screen Overlay Effect disabled via settings");
                return;
            }
            
            // Create the overlay shader
            _overlayShader = ShaderRegistry.CreateShader("screen-overlay", 
                "shaders/screen-overlay.vsh", 
                "shaders/screen-overlay.fsh");
            
            if (_overlayShader == null)
            {
                Api.Logger.Error("[VS Shaders] Failed to create screen overlay shader");
                return;
            }
            
            _uniformManager = ShaderRegistry.GetUniformManager("screen-overlay");

            // Create a full-screen quad mesh only once
            if (_quadMesh == null)
            {
                CreateFullscreenQuad();
            }
            
            Api.Logger.Notification("[VS Shaders] Screen Overlay Effect initialized successfully");
        }

        private void CreateFullscreenQuad()
        {
            var mesh = new MeshData
            {
                // Define vertices for a full-screen quad
                xyz = new[]
                {
                    -1.0f, -1.0f, 0.0f,  // Bottom-left
                    1.0f, -1.0f, 0.0f,  // Bottom-right
                    -1.0f,  1.0f, 0.0f,  // Top-left
                    1.0f,  1.0f, 0.0f   // Top-right
                },
                // UV coordinates
                Uv = new[]
                {
                    0.0f, 0.0f,  // Bottom-left
                    1.0f, 0.0f,  // Bottom-right
                    0.0f, 1.0f,  // Top-left
                    1.0f, 1.0f   // Top-right
                },
                // Indices for two triangles forming a quad
                Indices = new[]
                {
                    0, 1, 2,  // First triangle
                    2, 1, 3   // Second triangle
                }
            };

            mesh.SetVerticesCount(4);
            mesh.SetIndicesCount(6);
            
            _quadMesh = Api.Render.UploadMesh(mesh);
        }

        public override void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            if (!Enabled || _overlayShader == null || _quadMesh == null)
                return;

            if (stage != PreferredStage)
                return;
            
            try
            {
                _timeAccumulator += deltaTime;
                
                // Store current shader state
                var currentShader = Api.Render.CurrentActiveShader;
                
                if (currentShader != null && currentShader != _overlayShader)
                {
                    try
                    {
                        currentShader.Stop();
                    }
                    catch (Exception ex)
                    {
                        Api.Logger.Warning($"[VS Shaders] Failed to stop current shader for overlay: {ex.Message}");
                        return; // Skip this frame
                    }
                }
                
                // Enable alpha blending for overlay effect
                Api.Render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
                
                // Use our overlay shader with error handling
                try
                {
                    _overlayShader.Use();
                }
                catch (InvalidOperationException)
                {
                    // Another shader is still active, skip this frame
                    Api.Render.GlToggleBlend(false);
                    currentShader?.Use();
                    return;
                }
                
                try
                {
                    _uniformManager?.SetFloat("time", (float)_timeAccumulator);
                    _uniformManager?.SetVector2("resolution", 
                        Api.Render.FrameWidth, 
                        Api.Render.FrameHeight);
                }
                catch
                {
                }
                
                // Render the full-screen quad
                if (_quadMesh != null)
                {
                    Api.Render.RenderMesh(_quadMesh);
                }
                
                // Cleanup - always stop our shader
                try
                {
                    _overlayShader.Stop();
                }
                catch (Exception ex)
                {
                    Api.Logger.Warning($"[VS Shaders] Error stopping overlay shader: {ex.Message}");
                }
                
                Api.Render.GlToggleBlend(false);
                
                // Restore the previous shader if needed
                if (currentShader == null || currentShader == _overlayShader) return;
                {
                    try
                    {
                        currentShader.Use();
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception ex)
            {
                Api.Logger.Error($"[VS Shaders] Error in screen overlay render: {ex.Message}");
                // Ensure we clean up even on error
                _overlayShader?.Stop();
                Api.Render.GlToggleBlend(false);
            }
        }

        public override void Reload()
        {
            Api.Logger.Notification("[VS Shaders] Reloading Screen Overlay Effect...");
            
            // Dispose current shader and recompile with the same key/paths
            _overlayShader?.Dispose();
            _overlayShader = ShaderRegistry.CreateShader(
                "screen-overlay",
                "shaders/screen-overlay.vsh",
                "shaders/screen-overlay.fsh"
            );

            if (_overlayShader != null)
            {
                _uniformManager = ShaderRegistry.GetUniformManager("screen-overlay");
            }
        }

        public override void OnViewportResize(int width, int height)
        {
            // Screen overlay uses full-screen quad - automatically adapts to new resolution
            
            // Full-screen quad mesh remains valid, effect adapts via resolution uniform
            // No additional action needed as we pass resolution uniform each frame
        }

        public override void Dispose()
        {
            _overlayShader?.Dispose();
            _quadMesh?.Dispose();
        }
    }
}
