#!/usr/bin/env bash
# Build script for VS Shaders POC
echo "Building VS Shaders POC..."

nix develop --command bash -c "
    cd VSShadersPOC
    echo 'VINTAGE_STORY is set to: \$VINTAGE_STORY'
    echo 'Building project...'
    dotnet clean
    dotnet build --configuration Release
    if [ \$? -eq 0 ]; then
        echo '✓ Build successful!'
    else
        echo '✗ Build failed!'
        exit 1
    fi
"
