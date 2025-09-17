#!/usr/bin/env bash

# VS Shaders Log Analysis Script
# Analyzes test logs for issues and mod status

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LOG_PATH="$SCRIPT_DIR/test-logs"

echo "📊 VS Shaders Log Analysis"
echo "=========================="

if [ ! -d "$LOG_PATH" ]; then
    echo "❌ No test logs found. Run ./test-vsshaders.sh first."
    exit 1
fi

echo "📁 Log directory: $LOG_PATH"
echo ""

# Function to check if logs exist
check_log() {
    local log_file="$1"
    local description="$2"
    
    if [ -f "$LOG_PATH/$log_file" ]; then
        echo "✅ $description found"
        return 0
    else
        echo "❌ $description missing"
        return 1
    fi
}

# Check available logs
echo "=== Available Logs ==="
check_log "client-main.log" "Main game log"
check_log "client-debug.log" "Debug log" 
check_log "client-crash.log" "Crash log"
echo ""

# Analyze mod loading
echo "=== VS Shaders Mod Status ==="
if [ -f "$LOG_PATH/client-main.log" ]; then
    echo "🔍 Checking mod initialization..."
    
    # Check if mod loaded
    if grep -q "VSShadersPOC.VSShadersCore.VSShadersModSystem" "$LOG_PATH/client-main.log"; then
        echo "✅ VS Shaders mod system loaded"
    else
        echo "❌ VS Shaders mod system not found"
    fi
    
    # Check initialization messages
    if grep -q "\[VS Shaders\].*infrastructure successfully loaded" "$LOG_PATH/client-main.log"; then
        echo "✅ Infrastructure loaded successfully"
    else
        echo "❌ Infrastructure loading issues"
    fi
    
    # Check effects status
    if grep -q "\[VS Shaders\].*Effects currently disabled" "$LOG_PATH/client-main.log"; then
        echo "✅ Effects properly disabled (expected)"
    else
        echo "⚠️  Effects status unclear"
    fi
    
    # Show all VS Shaders messages
    echo ""
    echo "📋 All VS Shaders messages:"
    grep "\[VS Shaders\]" "$LOG_PATH/client-main.log" | head -20
else
    echo "❌ Main log not found"
fi

echo ""

# Check for crashes
echo "=== Crash Analysis ==="
if [ -f "$LOG_PATH/client-crash.log" ]; then
    echo "⚠️  CRASH LOG FOUND"
    echo "Latest crash information:"
    echo "------------------------"
    tail -n 20 "$LOG_PATH/client-crash.log"
    
    # Check for specific shader errors
    if grep -q "InvalidOperationException.*shader.*in use" "$LOG_PATH/client-crash.log"; then
        echo ""
        echo "🔍 Analysis: Shader conflict detected"
        echo "   This suggests effects are not properly disabled"
    fi
else
    echo "✅ No crashes detected"
fi

echo ""

# Check startup status
echo "=== Game Startup Analysis ==="
if [ -f "$LOG_PATH/client-main.log" ]; then
    if grep -q "No issues captured during startup" "$LOG_PATH/client-main.log"; then
        echo "✅ Clean startup - no issues detected"
    else
        echo "⚠️  Startup issues may be present"
    fi
    
    if grep -q "Started.*systems on Client" "$LOG_PATH/client-main.log"; then
        echo "✅ All game systems started properly"
    fi
else
    echo "❌ Cannot analyze startup"
fi

echo ""

# Performance check
echo "=== Performance Indicators ==="
if [ -f "$LOG_PATH/client-debug.log" ]; then
    # Look for FPS or performance issues
    fps_issues=$(grep -c "FPS\|performance\|lag\|slow" "$LOG_PATH/client-debug.log" 2>/dev/null || echo 0)
    if [ "$fps_issues" -gt 5 ]; then
        echo "⚠️  Potential performance issues detected ($fps_issues mentions)"
    else
        echo "✅ No obvious performance issues"
    fi
fi

# GPU detection
echo ""
echo "=== GPU/Hardware Detection ==="
if grep -q "GPU:" "$LOG_PATH/client-debug.log" 2>/dev/null; then
    gpu_info=$(grep "GPU:" "$LOG_PATH/client-debug.log" | head -1)
    echo "✅ GPU detected: $gpu_info"
else
    echo "❓ GPU information not found in debug logs"
fi

echo ""

# Summary and recommendations
echo "=== Summary & Recommendations ==="
if [ -f "$LOG_PATH/client-crash.log" ]; then
    echo "❌ TESTING FAILED - Crashes detected"
    echo "   Recommendation: Check shader conflicts, disable problematic effects"
elif grep -q "No issues captured during startup" "$LOG_PATH/client-main.log" 2>/dev/null && grep -q "\[VS Shaders\].*infrastructure successfully loaded" "$LOG_PATH/client-main.log" 2>/dev/null; then
    echo "✅ TESTING SUCCESSFUL - Mod infrastructure stable"
    echo "   Recommendation: Infrastructure ready for implementing VS-compatible effects"
else
    echo "⚠️  TESTING INCONCLUSIVE - Review logs manually"
    echo "   Recommendation: Check mod loading and initialization messages"
fi

echo ""
echo "🔧 Quick Commands:"
echo "   View live logs: tail -f $LOG_PATH/client-main.log"
echo "   Search logs: grep 'pattern' $LOG_PATH/*.log"
echo "   Clean logs: rm $LOG_PATH/*.log"
echo "   Retest: ./test-vsshaders.sh"
