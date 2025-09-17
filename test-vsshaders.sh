#!/usr/bin/env bash

# VS Shaders Testing Script
# Runs Vintage Story with our mod and custom logging for easy testing

set -e

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
MOD_PATH="$SCRIPT_DIR/VSShadersPOC/bin/Release/Mods"
LOG_PATH="$SCRIPT_DIR/test-logs"
WORLD_NAME="VSShaders-TestWorld"
# Check if we're in Nix dev environment
if [ -n "$VINTAGE_STORY" ]; then
    VS_EXECUTABLE="$VINTAGE_STORY/Vintagestory"
else
    VS_EXECUTABLE="vintagestory"
fi

# Check if VS executable exists
if [ -n "$VINTAGE_STORY" ] && [ ! -f "$VS_EXECUTABLE" ]; then
    echo "❌ Vintage Story executable not found at: $VS_EXECUTABLE"
    echo "   Expected path: $VINTAGE_STORY/Vintagestory"
    exit 1
elif [ -z "$VINTAGE_STORY" ]; then
    echo "ℹ️  VINTAGE_STORY not set - trying system vintagestory"
    echo "   For best results, run: nix develop -c ./test-vsshaders.sh"
fi

echo "🧪 VS Shaders Testing Environment"
echo "=================================="

# Create log directory
mkdir -p "$LOG_PATH"
echo "📁 Log directory: $LOG_PATH"

# Build the mod first
echo "🔨 Building mod..."
cd "$SCRIPT_DIR"
./VSShadersPOC/build.sh
if [ $? -ne 0 ]; then
    echo "❌ Build failed!"
    exit 1
fi
echo "✅ Build successful!"

# Verify mod files exist
if [ ! -d "$MOD_PATH" ]; then
    echo "❌ Mod build output not found at: $MOD_PATH"
    exit 1
fi

if [ ! -d "$MOD_PATH/vsshaders" ]; then
    echo "❌ VSShaders mod directory not found!"
    exit 1
fi

echo "📦 Mod files:"
ls -la "$MOD_PATH/vsshaders/"

# Clear previous logs
echo "🧹 Clearing previous test logs..."
rm -f "$LOG_PATH"/*.log

# Show the command we're about to run
echo ""
echo "🚀 Starting Vintage Story with VS Shaders..."
echo "   World: $WORLD_NAME"  
echo "   Mod Path: $MOD_PATH"
echo "   Log Path: $LOG_PATH"
echo "   Style: creativebuilding (for easy testing)"
echo ""
echo "Command to run:"
echo "$VS_EXECUTABLE --openWorld \"$WORLD_NAME\" --addModPath \"$MOD_PATH\" --logPath \"$LOG_PATH\" -p creativebuilding"
echo ""

# Create log monitoring helper script
cat > "$SCRIPT_DIR/monitor-logs.sh" << 'EOF'
#!/usr/bin/env bash
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LOG_PATH="$SCRIPT_DIR/test-logs"

echo "📊 VS Shaders Log Monitor"
echo "========================"
echo "Log directory: $LOG_PATH"
echo "Press Ctrl+C to stop monitoring"
echo ""

# Function to show available logs
show_logs() {
    echo "Available logs:"
    ls -la "$LOG_PATH"/*.log 2>/dev/null || echo "No logs found yet"
    echo ""
}

# Show initial state
show_logs

# Monitor for new logs and VS Shaders messages
while true; do
    # Monitor main log for VS Shaders messages
    if [ -f "$LOG_PATH/client-main.log" ]; then
        echo "=== Latest VS Shaders Messages ==="
        tail -n 20 "$LOG_PATH/client-main.log" | grep "\[VS Shaders\]" | tail -n 5
        echo ""
    fi
    
    # Check for crashes
    if [ -f "$LOG_PATH/client-crash.log" ]; then
        echo "⚠️  CRASH DETECTED!"
        echo "Latest crash info:"
        tail -n 10 "$LOG_PATH/client-crash.log"
        echo ""
    fi
    
    sleep 5
done
EOF

chmod +x "$SCRIPT_DIR/monitor-logs.sh"

echo "📊 Log monitoring script created: $SCRIPT_DIR/monitor-logs.sh"
echo "   Run this in a separate terminal to monitor logs in real-time"
echo ""

# Offer interactive options
echo "Choose an option:"
echo "1) Run VS with mod and wait (recommended)"
echo "2) Run VS with mod in background"  
echo "3) Just show the command to run manually"
echo "4) Monitor existing logs"
echo ""
read -p "Enter choice (1-4): " choice

case $choice in
    1)
        echo "🎮 Starting Vintage Story..."
        echo "   Game will start with VS Shaders mod loaded"
        echo "   Press F8 in-game to toggle effects"
        echo "   Check logs in: $LOG_PATH"
        echo ""
        "$VS_EXECUTABLE" --openWorld "$WORLD_NAME" --addModPath "$MOD_PATH" --logPath "$LOG_PATH" -p creativebuilding
        ;;
    2)
        echo "🎮 Starting Vintage Story in background..."
        nohup "$VS_EXECUTABLE" --openWorld "$WORLD_NAME" --addModPath "$MOD_PATH" --logPath "$LOG_PATH" -p creativebuilding > /dev/null 2>&1 &
        VS_PID=$!
        echo "   Process ID: $VS_PID"
        echo "   Logs in: $LOG_PATH"
        echo "   Run './monitor-logs.sh' to watch logs"
        echo "   Kill with: kill $VS_PID"
        ;;
    3)
        echo "Manual command:"
        echo "$VS_EXECUTABLE --openWorld \"$WORLD_NAME\" --addModPath \"$MOD_PATH\" --logPath \"$LOG_PATH\" -p creativebuilding"
        ;;
    4)
        exec "$SCRIPT_DIR/monitor-logs.sh"
        ;;
    *)
        echo "Invalid choice. Run the script again."
        exit 1
        ;;
esac

echo ""
echo "🔧 Testing Notes:"
echo "- Effects are currently disabled for stability"
echo "- Press F8 in-game to see status messages"  
echo "- Check logs for VS Shaders initialization"
echo "- Look for 'No issues captured during startup' message"
echo ""
echo "📋 What to test:"
echo "- Mod loads without crashes ✅"
echo "- F8 hotkey responds with messages ✅"
echo "- No shader conflict errors ✅"
echo "- Infrastructure ready for effects 🔧"
