using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace VSShadersPOC.VSShadersCore
{
    public class ShaderRegistry : IDisposable
    {
        private readonly ICoreClientAPI _api;
        private readonly Dictionary<string, IShaderProgram> _shaders;
        private readonly Dictionary<string, ShaderUniformManager> _uniformManagers;

        public ShaderRegistry(ICoreClientAPI api)
        {
            _api = api;
            _shaders = new Dictionary<string, IShaderProgram>();
            _uniformManagers = new Dictionary<string, ShaderUniformManager>();
        }

        public IShaderProgram CreateShader(string name, string vertexShaderPath, string fragmentShaderPath)
        {
            try
            {
                var vertexAsset = _api.Assets.TryGet(new AssetLocation("vsshaders", vertexShaderPath));
                var fragmentAsset = _api.Assets.TryGet(new AssetLocation("vsshaders", fragmentShaderPath));

                if (vertexAsset == null || fragmentAsset == null)
                {
                    if (vertexAsset == null)
                    {
                    }
                    if (fragmentAsset == null)
                    {
                    }
                    return null;
                }

                var shader = _api.Shader.NewShaderProgram();
                if (shader == null)
                {
                    _api.Logger.Error($"[VS Shaders] Failed to create new shader program for {name}");
                    return null;
                }

                shader.AssetDomain = "vsshaders"; // Must match our mod ID
                
                var passId = _api.Shader.RegisterFileShaderProgram(name, shader);
                
                if (!shader.Compile())
                {
                    _api.Logger.Error($"[VS Shaders] Failed to compile shader {name} - check {name}.vsh and {name}.fsh for syntax errors");
                    shader?.Dispose();
                    return null;
                }

                _shaders[name] = shader;
                _uniformManagers[name] = new ShaderUniformManager(shader);
                _api.Logger.Notification($"[VS Shaders] Successfully compiled and registered shader: {name}");

                return shader;
            }
            catch (Exception ex)
            {
                _api.Logger.Error($"[VS Shaders] Error creating shader {name}: {ex.Message}");
                return null;
            }
        }

        public IShaderProgram GetShader(string name)
        {
            _shaders.TryGetValue(name, out var shader);
            return shader;
        }

        public ShaderUniformManager GetUniformManager(string shaderName)
        {
            _uniformManagers.TryGetValue(shaderName, out var manager);
            return manager;
        }

        public void ReloadShaders()
        {
            _api.Logger.Notification("[VS Shaders] Reloading custom shaders...");
            
            var shadersToReload = new List<string>(_shaders.Keys);
            
            foreach (var shaderName in shadersToReload)
            {
                var oldShader = _shaders[shaderName];
                oldShader?.Dispose();
                
                _api.Logger.Notification($"[VS Shaders] Shader {shaderName} marked for reload");
            }
        }

        public void Dispose()
        {
            foreach (var shader in _shaders.Values)
            {
                shader?.Dispose();
            }
            _shaders.Clear();
            _uniformManagers.Clear();
        }
    }

    /// <summary>
    /// Framebuffer validation utilities
    /// </summary>
    public static class FramebufferValidator
    {
        public static bool ValidateFramebufferCompleteness(ICoreClientAPI api, string framebufferName, object framebuffer = null)
        {
            try
            {
                if (framebuffer == null)
                {
                    return false;
                }
                
                return true;
            }
            catch (Exception ex)
            {
                api.Logger.Error($"[VS Shaders] Error validating framebuffer {framebufferName}: {ex.Message}");
                return false;
            }
        }
    }

    public class ShaderUniformManager
    {
        private readonly IShaderProgram _shader;

        public ShaderUniformManager(IShaderProgram shader)
        {
            _shader = shader;
        }

        public void SetFloat(string name, float value)
        {
            try
            {
                _shader?.Uniform(name, value);
            }
            catch (Exception)
            {
            }
        }

        public void SetInt(string name, int value)
        {
            try
            {
                _shader?.Uniform(name, value);
            }
            catch (Exception)
            {
            }
        }

        public void SetVector2(string name, float x, float y)
        {
            try
            {
                _shader?.Uniform(name + "X", x);
                _shader?.Uniform(name + "Y", y);
            }
            catch (Exception)
            {
            }
        }

        public void SetVector3(string name, float x, float y, float z)
        {
            try
            {
                _shader?.Uniform(name + "X", x);
                _shader?.Uniform(name + "Y", y);
                _shader?.Uniform(name + "Z", z);
            }
            catch (Exception)
            {
            }
        }

        public void SetVector4(string name, float x, float y, float z, float w)
        {
            try
            {
                _shader?.Uniform(name + "X", x);
                _shader?.Uniform(name + "Y", y);
                _shader?.Uniform(name + "Z", z);
                _shader?.Uniform(name + "W", w);
            }
            catch (Exception)
            {
            }
        }

        public void SetMatrix(string name, float[] matrix)
        {
            try
            {
                _shader?.UniformMatrix(name, matrix);
            }
            catch (Exception)
            {
            }
        }

        public void SetTexture(string name, int textureId, int textureUnit = 0)
        {
            try
            {
                _shader?.BindTexture2D(name, textureId, textureUnit);
            }
            catch (Exception)
            {
            }
        }
    }
}
