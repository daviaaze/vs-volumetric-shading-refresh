#!/usr/bin/env bash

# Quick Test Script for VS Shaders
# Builds, runs, and analyzes results in one command

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "🚀 VS Shaders Quick Test"
echo "======================="

# Step 1: Build
echo "1️⃣  Building mod..."
./VSShadersPOC/build.sh
echo ""

# Step 2: Start test and monitor
echo "2️⃣  Starting test environment..."
echo "   This will:"
echo "   - Create test world 'VSShaders-TestWorld'"
echo "   - Load mod from build output"  
echo "   - Store logs in test-logs/"
echo "   - Start in creative mode for easy testing"
echo ""

# Give user option to run in background or foreground
read -p "Run game in background? (y/n): " run_bg

# Background mode with log monitoring
echo "🎮 Starting VS in background..."

# Start game
vintagestory --openWorld "VSShaders-TestWorld" \
    --addModPath "$SCRIPT_DIR/VSShadersPOC/bin/Release/Mods" \
    --logPath "$SCRIPT_DIR/test-logs" \
    -p creativebuilding

VS_PID=$!
echo "   Game started (PID: $VS_PID)"
echo ""

echo "🎯 Game is running in background!"
echo "   To interact: Alt+Tab to game window"
echo "   To monitor: tail -f test-logs/client-main.log"
echo "   To stop: kill $VS_PID"


echo ""
echo "📋 Testing Checklist:"
echo "   ✅ Mod builds without errors"
echo "   🔲 Game starts without crashes"
echo "   🔲 VS Shaders mod loads successfully"
echo "   🔲 F8 hotkey shows status messages"
echo "   🔲 Effects disabled message appears"
echo "   🔲 No shader conflict errors"
echo ""
echo "🔧 Additional scripts:"
echo "   ./analyze-logs.sh - Analyze test results"
echo "   ./monitor-logs.sh - Live log monitoring"
echo "   ./test-vsshaders.sh - Full interactive testing"
