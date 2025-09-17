using System;
using System.Collections.Generic;
using Vintagestory.API.Client;

namespace VSShadersPOC.VSShadersCore.Effects
{
    public class EffectManager : IRenderer
    {
        private readonly ICoreClientAPI _api;
        private readonly Dictionary<string, IShaderEffect> _effects;
        private bool _effectsEnabled = true;

        public EffectManager(ICoreClientAPI api)
        {
            _api = api;
            _effects = new Dictionary<string, IShaderEffect>();
        }

        public void RegisterEffect(string name, IShaderEffect effect)
        {
            if (_effects.TryGetValue(name, out var value))
            {
                _api.Logger.Warning($"[VS Shaders] Effect {name} already registered, replacing...");
                value?.Dispose();
            }

            _effects[name] = effect;
            
                effect.Initialize();

            _api.Logger.Notification($"[VS Shaders] Registered effect: {name}");
        }

        public void InitializeEffects(bool startEnabled = true)
        {
            _api.Logger.Notification("[VS Shaders] Initializing effects...");

            _effectsEnabled = true;

            foreach (var effect in _effects.Values)
            {
                try
                {
                    effect.Initialize();
                    
                    _api.Event.RegisterRenderer(effect, effect.PreferredStage, $"vsshaders_{effect.Name}");
                }
                catch (Exception ex)
                {
                    _api.Logger.Error($"[VS Shaders] Failed to initialize effect {effect.Name}: {ex.Message}");
                }
            }
            
            _effectsEnabled = startEnabled;
            
            var statusMessage = _effectsEnabled ? "enabled" : "disabled";
            _api.Logger.Notification($"[VS Shaders] Initialized {_effects.Count} effects ({statusMessage} by default)");
        }

        public double RenderOrder => 0.5;
        public int RenderRange => 99;

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            // This method is no longer used since effects register individually
            // Kept for IRenderer interface compatibility
        }

        public void ToggleEffects()
        {
            _effectsEnabled = !_effectsEnabled;
            
            // Enable/disable all effects
            foreach (var effect in _effects.Values)
            {
                effect.Enabled = _effectsEnabled;
            }
            
            var status = _effectsEnabled ? "enabled" : "disabled";
            _api.Logger.Notification($"[VS Shaders] Effects {status}");
        }

        public void ReloadEffects()
        {
            _api.Logger.Notification("[VS Shaders] Reloading effects...");
            
            foreach (var effect in _effects.Values)
            {
                try
                {
                    effect.Reload();
                }
                catch (Exception ex)
                {
                    _api.Logger.Error($"[VS Shaders] Error reloading effect {effect.Name}: {ex.Message}");
                }
            }
        }

        public void NotifyViewportResize(int width, int height)
        {
            
            foreach (var effect in _effects.Values)
            {
                try
                {
                    effect.OnViewportResize(width, height);
                }
                catch (Exception ex)
                {
                    _api.Logger.Error($"[VS Shaders] Error in viewport resize for effect {effect.Name}: {ex.Message}");
                }
            }
        }

        public IShaderEffect GetEffect(string name)
        {
            _effects.TryGetValue(name, out var effect);
            return effect;
        }

        public void Dispose()
        {
            // Unregister and dispose of all effects
            foreach (var effect in _effects.Values)
            {
                try
                {
                    _api.Event.UnregisterRenderer(effect, effect.PreferredStage);
                    effect.Dispose();
                }
                catch (Exception ex)
                {
                    _api.Logger.Warning($"[VS Shaders] Error disposing effect {effect.Name}: {ex.Message}");
                }
            }
            
            _effects.Clear();
        }
    }
}
