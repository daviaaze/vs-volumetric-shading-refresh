# VS Shaders Core

A clean, modular shader framework for Vintage Story using domain-driven design.

## Features

- **Domain-Driven Architecture**: Separate enhancer classes for each shader type
- **Official API Only**: Uses Vintage Story's native shader and rendering APIs
- **Zero Dependencies**: No Harmony patches or external libraries
- **Type-Safe Configuration**: Strongly-typed parameters and settings
- **Performance Optimized**: Efficient rendering with minimal overhead

## Installation

### Linux/NixOS (with Nix flake environment):
1. Build the mod:
   ```bash
   ./build.sh
   ```
   
2. Install the mod:
   ```bash
   cp -r VSShadersPOC/bin/Release/Mods/vsshaders ~/.config/VintagestoryData/Mods/
   ```

### Windows:
1. Set the VINTAGE_STORY environment variable to your installation path
2. Build the mod:
   ```powershell
   ./build.ps1
   ```
   
3. Copy `VSShadersPOC/bin/Release/Mods/vsshaders` to your Vintage Story mods directory

### Manual Installation:
Copy the built `vsshaders` folder to your Vintage Story mods directory:
- Linux: `~/.config/VintagestoryData/Mods/`
- Windows: `%APPDATA%/VintagestoryData/Mods/`

## Controls

- **F9**: Open configuration GUI
- **F3+T**: Reload shaders (standard Vintage Story hotkey)

## Effects

### Volumetric Lighting
Enhanced atmospheric effects using modular shader enhancers:
- **Standard Shader Enhancement**: Modifies VS's built-in standard shader
- **Godray Shader Enhancement**: Enhances godray-specific rendering
- **Real-time Configuration**: Adjust intensity, scattering, and other parameters
- **Performance Optimized**: Frame-throttled updates with efficient calculations

### Screen Overlay (Demo)
Simple overlay effect demonstrating the framework's capabilities.

## Architecture

The framework uses a clean, domain-driven structure:

```
VSShadersCore/
├── VSShadersModSystem.cs           # Main mod system
├── ShaderRegistry.cs               # Shader compilation and management
├── Effects/
│   ├── IShaderEffect.cs            # Effect interface and base class
│   ├── EffectManager.cs            # Effect coordination and rendering
│   ├── VolumetricLightingEffect.cs # Main volumetric lighting effect
│   └── ScreenOverlayEffect.cs      # Demo overlay effect
├── Enhancements/
│   ├── IShaderEnhancer.cs          # Enhancer interface and parameters
│   ├── StandardShaderEnhancer.cs   # Standard shader enhancement
│   ├── GodrayShaderEnhancer.cs     # Godray shader enhancement
│   └── ShaderEnhancementFactory.cs # Factory for creating enhancers
├── Services/
│   └── VolumetricCalculationService.cs # Calculation and math utilities
├── Settings/
│   └── VSShaderSettings.cs         # Configuration management
└── Gui/
    ├── VSShaderConfigDialog.cs     # Main configuration GUI
    └── VSShaderAdvancedDialog.cs   # Advanced settings GUI
```

## Key Design Principles

1. **Domain-Driven Design**: Each shader type has its own enhancer class
2. **Single Responsibility**: Classes have focused, well-defined purposes  
3. **Dependency Injection**: Services and factories for loose coupling
4. **Type Safety**: Strongly-typed parameters and configuration
5. **Performance First**: Efficient algorithms with minimal overhead
6. **Zero Dependencies**: Uses only official Vintage Story APIs

## Development

To add new shader enhancements:

1. Create a new class implementing `IShaderEnhancer`
2. Register it with the `ShaderEnhancementFactory`
3. Add configuration options to `VSShaderSettings`
4. Update the GUI to expose new parameters

The modular architecture makes it easy to add new shader types and effects without modifying existing code.
