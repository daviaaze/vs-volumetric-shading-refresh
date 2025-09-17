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
