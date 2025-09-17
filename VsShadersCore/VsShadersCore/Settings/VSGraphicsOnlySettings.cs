using System;
using Vintagestory.API.Client;

namespace VSShadersPOC.VSShadersCore.Settings
{
    /// <summary>
    /// Pure VS graphics settings integration - NO F9 dialog
    /// Maps our shader effects directly to existing VS graphics settings
    /// </summary>
    public class VsGraphicsOnlySettings
    {
        private readonly ICoreClientAPI _api;
        
        // Internal effect state - controlled only by VS settings
        private bool VolumetricLightingEnabled { get; set; }
        private int VolumetricQuality { get; set; }
        private bool SsrEnabled { get; set; }
        private int SsrQuality { get; set; }
        private bool SoftShadowsEnabled { get; set; }
        
        // Recorded setting keys for two-way sync
        private string _volQualityKey;          // "ssaoQuality" or "lightingQuality"
        private string _ssrEnabledKeyBool;      // "waterReflections"
        private string _ssrQualityKeyInt;       // "reflectionQuality"
        private string _shadowQualityKeyInt;    // "shadowQuality"
        private string _shadowsEnabledKeyBool;  // "shadowsEnabled"

        // Events for effects to listen to
        public event Action<bool> VolumetricLightingChanged;
        public event Action<int> VolumetricQualityChanged;
        public event Action<bool> SsrChanged;
        public event Action<int> SsrQualityChanged;
        public event Action<bool> SoftShadowsChanged;

        public VsGraphicsOnlySettings(ICoreClientAPI api)
        {
            _api = api;
            DetectAndHookVsSettings();
        }

        /// <summary>
        /// Detect available VS settings and hook into them
        /// </summary>
        private void DetectAndHookVsSettings()
        {
            _api.Logger.Notification("[VS Shaders] 🔗 Mapping to VS graphics settings (NO F9 dialog):");

            // Strategy: Map our effects to the closest VS settings
            
            // 1. VOLUMETRIC LIGHTING -> Hook into existing graphics quality settings
            if (TryHookSetting("ssaoQuality", "int"))
            {
                _volQualityKey = "ssaoQuality";
                _api.Settings.Int.AddWatcher("ssaoQuality", OnSSAOQualityChanged);
                _api.Logger.Notification("  ✅ Volumetric lighting mapped to SSAO Quality");
            }
            else if (TryHookSetting("lightingQuality", "int"))
            {
                _volQualityKey = "lightingQuality";
                _api.Settings.Int.AddWatcher("lightingQuality", OnLightingQualityChanged);
                _api.Logger.Notification("  ✅ Volumetric lighting mapped to Lighting Quality");
            }
            else
            {
                // Fallback: Always enabled with medium quality
                VolumetricLightingEnabled = true;
                VolumetricQuality = 32;
                _api.Logger.Notification("  ⚙️ Volumetric lighting: Always enabled (no VS setting found)");
            }

            // 2. SCREEN SPACE REFLECTIONS -> Hook into water/reflection settings
            if (TryHookSetting("waterReflections", "bool"))
            {
                _ssrEnabledKeyBool = "waterReflections";
                _api.Settings.Bool.AddWatcher("waterReflections", OnWaterReflectionsChanged);
                _api.Logger.Notification("  ✅ SSR mapped to Water Reflections setting");
            }
            else if (TryHookSetting("reflectionQuality", "int"))
            {
                _ssrQualityKeyInt = "reflectionQuality";
                _api.Settings.Int.AddWatcher("reflectionQuality", OnReflectionQualityChanged);
                _api.Logger.Notification("  ✅ SSR mapped to Reflection Quality setting");
            }
            else
            {
                // Fallback: Enabled on medium-quality systems
                SsrEnabled = VolumetricQuality >= 32; // Link to volumetric quality
                SsrQuality = 32;
                _api.Logger.Notification("  ⚙️ SSR: Linked to volumetric quality (no reflection setting found)");
            }

            // 3. SOFT SHADOWS -> Hook into shadow settings
            if (TryHookSetting("shadowQuality", "int"))
            {
                _shadowQualityKeyInt = "shadowQuality";
                _api.Settings.Int.AddWatcher("shadowQuality", OnShadowQualityChanged);
                _api.Logger.Notification("  ✅ Soft shadows mapped to Shadow Quality");
            }
            else if (TryHookSetting("shadowsEnabled", "bool"))
            {
                _shadowsEnabledKeyBool = "shadowsEnabled";
                _api.Settings.Bool.AddWatcher("shadowsEnabled", OnShadowsEnabledChanged);
                _api.Logger.Notification("  ✅ Soft shadows mapped to Shadows Enabled");
            }
            else
            {
                // Fallback: Enabled with medium quality
                SoftShadowsEnabled = true;
                _api.Logger.Notification("  ⚙️ Soft shadows: Always enabled (no shadow setting found)");
            }

            _api.Logger.Notification("[VS Shaders] 🎯 Pure VS integration complete - F9 dialog removed!");
        }

        private bool TryHookSetting(string key, string type)
        {
            try
            {
                return type switch
                {
                    "bool" => _api.Settings.Bool.Exists(key),
                    "int" => _api.Settings.Int.Exists(key),
                    "float" => _api.Settings.Float.Exists(key),
                    _ => false
                };
            }
            catch
            {
                return false;
            }
        }

        // VS Settings Event Handlers

        private void OnSSAOQualityChanged(int ssaoQuality)
        {
            // Map SSAO quality to volumetric lighting
            VolumetricLightingEnabled = ssaoQuality > 0;
            VolumetricQuality = ssaoQuality switch
            {
                0 => 16,   // Low/Off -> Basic volumetrics
                1 => 32,   // Medium -> Good volumetrics  
                2 => 64,   // High -> Premium volumetrics
                _ => 32
            };

            _api.Logger.Notification($"[VS Shaders] 🌅 SSAO Quality {ssaoQuality} -> Volumetric: {(VolumetricLightingEnabled ? "ON" : "OFF")}, Quality: {VolumetricQuality}");
            
            VolumetricLightingChanged?.Invoke(VolumetricLightingEnabled);
            VolumetricQualityChanged?.Invoke(VolumetricQuality);
        }

        private void OnLightingQualityChanged(int lightingQuality)
        {
            VolumetricLightingEnabled = lightingQuality > 0;
            VolumetricQuality = Math.Max(16, lightingQuality * 16); // Scale appropriately
            
            _api.Logger.Notification($"[VS Shaders] Lighting Quality {lightingQuality} -> Volumetric Quality: {VolumetricQuality}");
            
            VolumetricLightingChanged?.Invoke(VolumetricLightingEnabled);
            VolumetricQualityChanged?.Invoke(VolumetricQuality);
        }

        private void OnWaterReflectionsChanged(bool enabled)
        {
            SsrEnabled = enabled;
            SsrQuality = enabled ? 32 : 16; // Full quality if enabled
            
            _api.Logger.Notification($"[VS Shaders] Water Reflections {(enabled ? "ON" : "OFF")} -> SSR: {(SsrEnabled ? "ENABLED" : "DISABLED")}");
            
            SsrChanged?.Invoke(SsrEnabled);
            SsrQualityChanged?.Invoke(SsrQuality);
        }

        private void OnReflectionQualityChanged(int reflectionQuality)
        {
            SsrEnabled = reflectionQuality > 0;
            SsrQuality = reflectionQuality switch
            {
                0 => 16,   // Off/Low
                1 => 32,   // Medium
                2 => 64,   // High
                _ => 32
            };
            
            _api.Logger.Notification($"[VS Shaders] Reflection Quality {reflectionQuality} -> SSR Quality: {SsrQuality}");
            
            SsrChanged?.Invoke(SsrEnabled);
            SsrQualityChanged?.Invoke(SsrQuality);
        }

        private void OnShadowQualityChanged(int shadowQuality)
        {
            SoftShadowsEnabled = shadowQuality > 1; // Only enable PCSS on high quality
            
            _api.Logger.Notification($"[VS Shaders] 🌑 Shadow Quality {shadowQuality} -> Soft Shadows: {(SoftShadowsEnabled ? "ENABLED" : "DISABLED")}");
            
            SoftShadowsChanged?.Invoke(SoftShadowsEnabled);
        }

        private void OnShadowsEnabledChanged(bool enabled)
        {
            SoftShadowsEnabled = enabled;
            
            _api.Logger.Notification($"[VS Shaders] 🌑 Shadows {(enabled ? "ON" : "OFF")} -> Soft Shadows: {(SoftShadowsEnabled ? "ENABLED" : "DISABLED")}");
            
            SoftShadowsChanged?.Invoke(SoftShadowsEnabled);
        }


        public void SetVolumetricEnabled(bool enabled)
        {
            if (!string.IsNullOrEmpty(_volQualityKey))
            {
                var tier = enabled ? 1 : 0;
                try { _api.Settings.Int.Set(_volQualityKey, tier, true); } catch { /* ignore */ }
            }
            else
            {
                VolumetricLightingEnabled = enabled;
                VolumetricLightingChanged?.Invoke(VolumetricLightingEnabled);
            }
        }

        public void SetVolumetricQualitySamples(int samples)
        {
            // Map samples to tier 0/1/2 for the native setting key
            var tier = samples <= 16 ? 0 : (samples >= 64 ? 2 : 1);

            if (!string.IsNullOrEmpty(_volQualityKey))
            {
                try { _api.Settings.Int.Set(_volQualityKey, tier, true); } catch { /* ignore */ }
            }
            else
            {
                VolumetricQuality = samples;
                VolumetricQualityChanged?.Invoke(VolumetricQuality);
                VolumetricLightingEnabled = samples > 0;
                VolumetricLightingChanged?.Invoke(VolumetricLightingEnabled);
            }
        }

        public void SetSsrEnabled(bool enabled)
        {
            if (!string.IsNullOrEmpty(_ssrEnabledKeyBool))
            {
                try { _api.Settings.Bool.Set(_ssrEnabledKeyBool, enabled, true); } catch { /* ignore */ }
            }
            else if (!string.IsNullOrEmpty(_ssrQualityKeyInt))
            {
                var tier = enabled ? 1 : 0;
                try { _api.Settings.Int.Set(_ssrQualityKeyInt, tier, true); } catch { /* ignore */ }
            }
            else
            {
                SsrEnabled = enabled;
                SsrChanged?.Invoke(SsrEnabled);
            }
        }

        public void SetSsrSteps(int steps)
        {
            // Map steps to tier 0/1/2 for the native setting key
            var tier = steps <= 16 ? 0 : (steps >= 64 ? 2 : 1);

            if (!string.IsNullOrEmpty(_ssrQualityKeyInt))
            {
                try { _api.Settings.Int.Set(_ssrQualityKeyInt, tier, true); } catch { /* ignore */ }
            }
            else if (!string.IsNullOrEmpty(_ssrEnabledKeyBool))
            {
                // No direct steps control; ensure enabled state follows
                var enabled = steps > 0;
                try { _api.Settings.Bool.Set(_ssrEnabledKeyBool, enabled, true); } catch { /* ignore */ }
            }
            else
            {
                SsrQuality = steps;
                SsrQualityChanged?.Invoke(SsrQuality);
                SsrEnabled = steps > 0;
                SsrChanged?.Invoke(SsrEnabled);
            }
        }

        public void SetShadowsEnabled(bool enabled)
        {
            if (!string.IsNullOrEmpty(_shadowQualityKeyInt))
            {
                // Set to high if enabling, off if disabling
                var tier = enabled ? 2 : 0;
                try { _api.Settings.Int.Set(_shadowQualityKeyInt, tier, true); } catch { /* ignore */ }
            }
            else if (!string.IsNullOrEmpty(_shadowsEnabledKeyBool))
            {
                try { _api.Settings.Bool.Set(_shadowsEnabledKeyBool, enabled, true); } catch { /* ignore */ }
            }
            else
            {
                SoftShadowsEnabled = enabled;
                SoftShadowsChanged?.Invoke(SoftShadowsEnabled);
            }
        }

        /// <summary>
        /// Get current volumetric lighting settings for effects
        /// </summary>
        public (bool enabled, int quality, float intensity) GetVolumetricSettings()
        {
            var intensity = VolumetricQuality switch
            {
                <= 16 => 0.4f,   // Low quality -> subtle effect
                <= 32 => 0.7f,   // Medium -> balanced
                >= 64 => 1.0f,   // High -> full effect
                _ => 0.7f
            };

            return (VolumetricLightingEnabled, VolumetricQuality, intensity);
        }

        /// <summary>
        /// Get current SSR settings for effects
        /// </summary>
        public (bool enabled, int steps, float intensity) GetSsrSettings()
        {
            var intensity = SsrQuality switch
            {
                <= 16 => 0.5f,
                <= 32 => 0.8f,
                >= 64 => 1.0f,
                _ => 0.8f
            };

            return (SsrEnabled, SsrQuality, intensity);
        }

        public bool GetSoftShadowsEnabled() => SoftShadowsEnabled;
    }
}
