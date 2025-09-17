using System;
using Vintagestory.API.Client;
using VSShadersPOC.VSShadersCore.Settings;
using static VSShadersPOC.VSShadersCore.FramebufferValidator;

namespace VSShadersPOC.VSShadersCore.Effects
{
    /// <summary>
    /// Screen-Space Reflections effect for realistic water and surface reflections
    /// Replaces VolumetricShadingRefreshed's complex patch-based SSR system
    /// </summary>
    public class ScreenSpaceReflectionsEffect : BaseShaderEffect, IDisposable
    {
        public override string Name => "screen_space_reflections";
        public override EnumRenderStage PreferredStage => EnumRenderStage.AfterFinalComposition; // Late/post stage
        public override double RenderOrder => 0.2; // After volumetrics within late stage
        public override int RenderRange => 99;

        private IShaderProgram _ssrShader;
        private ShaderUniformManager _uniforms;
        private MeshRef _quadMesh;
        private int _ssrSteps = 32;
        private float _ssrIntensity = 0.8f;
        
        public ScreenSpaceReflectionsEffect(ICoreClientAPI api, ShaderRegistry shaderRegistry)
            : base(api, shaderRegistry)
        {
        }

        public override void Initialize()
        {
            Api.Logger.Notification("[VS Shaders] Initializing Screen-Space Reflections Effect");
            
            try
            {
                _ssrShader = ShaderRegistry.CreateShader("screen_space_reflections", 
                    "shaders/screen_space_reflections.vsh", 
                    "shaders/screen_space_reflections.fsh");
                
                if (_ssrShader != null)
                {
                    Api.Logger.Notification("[VS Shaders] SSR shader compiled successfully");

                    // Create a full-screen quad mesh for SSR only once
                    if (_quadMesh == null)
                    {
                        var mesh = new MeshData
                        {
                            xyz = new[]
                            {
                                -1.0f, -1.0f, 0.0f,
                                 1.0f, -1.0f, 0.0f,
                                -1.0f,  1.0f, 0.0f,
                                 1.0f,  1.0f, 0.0f
                            },
                            Uv = new[]
                            {
                                0.0f, 0.0f,
                                1.0f, 0.0f,
                                0.0f, 1.0f,
                                1.0f, 1.0f
                            },
                            Indices = new[]
                            {
                                0, 1, 2,
                                2, 1, 3
                            }
                        };
                        mesh.SetVerticesCount(4);
                        mesh.SetIndicesCount(6);
                        _quadMesh = Api.Render.UploadMesh(mesh);
                    }

                    _uniforms = ShaderRegistry.GetUniformManager("screen_space_reflections");
                }
                else
                {
                    Api.Logger.Error("[VS Shaders] Failed to compile SSR shader");
                }
            }
            catch (Exception ex)
            {
                Api.Logger.Error($"[VS Shaders] SSR initialization error: {ex.Message}");
            }
        }

        public override void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            if (!Enabled || _ssrShader == null || _ssrShader.Disposed)
                return;

            if (stage != PreferredStage) return;
            RenderScreenSpaceReflections();
        }

        public void ApplySettings(int steps, float intensity)
        {
            _ssrSteps = Math.Max(1, steps);
            _ssrIntensity = Math.Max(0f, intensity);
        }

        private void RenderScreenSpaceReflections()
        {
            try
            {
                if (_quadMesh == null) return;

                // Prevent shader conflicts by checking the current state
                var previousShader = Api.Render.CurrentActiveShader;
                if (previousShader != null && previousShader != _ssrShader)
                {
                    try { previousShader.Stop(); }
                    catch
                    {
                        return;
                    }
                }

                // Enable blending for compositing SSR over the scene
                Api.Render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);

                _ssrShader.Use();

                // Pass simplified parameters for screen-space calculations
                _uniforms?.SetVector2("screenSize", Api.Render.FrameWidth, Api.Render.FrameHeight);
                
                // Pass camera position for world space calculations
                var cameraPos = Api.World.Player.Entity.Pos.XYZ;
                _uniforms?.SetVector3("cameraPosition", (float)cameraPos.X, (float)cameraPos.Y, (float)cameraPos.Z);

                _uniforms?.SetFloat("ssrIntensity", _ssrIntensity);
                _uniforms?.SetInt("ssrSteps", _ssrSteps);

                _uniforms?.SetFloat("ssrStepSize", 0.5f);
                _uniforms?.SetFloat("ssrThickness", 0.1f);
                _uniforms?.SetFloat("maxRayDistance", 100.0f);

                var frameBuffers = Api.Render.FrameBuffers;
                if (frameBuffers.Count > (int)EnumFrameBuffer.Primary)
                {
                    var primaryFB = frameBuffers[(int)EnumFrameBuffer.Primary];
                    if (ValidateFramebufferCompleteness(Api, "Primary", primaryFB))
                    {
                        _uniforms?.SetInt("sceneColor", 0); // Primary scene color unit
                        _uniforms?.SetInt("sceneDepth", 1);  // Primary scene depth unit
                    }
                    else
                    {
                        Api.Logger.Warning("[VS Shaders] Primary framebuffer validation failed - SSR may not work correctly");
                    }

                    if (frameBuffers.Count > (int)EnumFrameBuffer.SSAO)
                    {
                        var ssaoFB = frameBuffers[(int)EnumFrameBuffer.SSAO];
                        if (ValidateFramebufferCompleteness(Api, "SSAO", ssaoFB))
                        {
                            _uniforms?.SetInt("sceneNormal", 2); // SSAO frame buffer normals unit
                        }
                        else
                        {
                            _uniforms?.SetInt("sceneNormal", 0);
                        }
                    }
                    else
                    {
                        _uniforms?.SetInt("sceneNormal", 0);
                    }
                }
                else
                {
                    Api.Logger.Warning("[VS Shaders] Insufficient framebuffers available - SSR disabled");
                }

                // Draw full-screen quad
                Api.Render.RenderMesh(_quadMesh);

                // Cleanup - always stop our shader and restore state
                try { _ssrShader.Stop(); } catch (Exception) { /* ignore */ }
                Api.Render.GlToggleBlend(false);

                if (previousShader != null && previousShader != _ssrShader)
                {
                    try { previousShader.Use(); } catch (Exception) { /* ignore */ }
                }
            }
            catch (Exception ex)
            {
                Api.Logger.Error($"[VS Shaders] SSR rendering error: {ex.Message}");
                try { _ssrShader?.Stop(); } catch { /* ignore */ }
                Api.Render.GlToggleBlend(false);
            }
        }

        public override void Reload()
        {
            Api.Logger.Notification("[VS Shaders] Reloading Screen-Space Reflections Effect");
            try
            {
                _ssrShader?.Dispose();
            }
            catch { /* ignore */ }
            _ssrShader = ShaderRegistry.CreateShader(
                "screen_space_reflections",
                "shaders/screen_space_reflections.vsh",
                "shaders/screen_space_reflections.fsh"
            );

            if (_ssrShader == null)
            {
                Api.Logger.Error("[VS Shaders] SSR shader reload failed");
            }
        }

        public override void OnViewportResize(int width, int height)
        {
            
            // Screen-space effects automatically adapt to new resolution via uniform parameters
            // No additional action needed as we pass screenSize uniform each frame
        }

        public override void Dispose()
        {
            _ssrShader?.Dispose();
            _ssrShader = null; // Clear reference after disposal
            _quadMesh?.Dispose();
            _quadMesh = null;
        }
    }
}
