#!/bin/bash
# 调用本地 Unity MCP 的 execute_code（curl 版，mcp_exec.py 在本机会卡住）
# 用法: ./mcp_call.sh code.cs
set -u
CODE_FILE="$1"
SID=$(curl -si -m 20 -X POST http://127.0.0.1:8080/mcp \
  -H "Content-Type: application/json" -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"wb-cli","version":"1"}}}' \
  | grep -i "mcp-session-id" | tr -d '\r' | awk '{print $2}')
if [ -z "$SID" ]; then echo '{"error":"no session"}'; exit 1; fi

BODY=$(CODE="$CODE_FILE" python -c "
import json, os
code = open(os.environ['CODE'], encoding='utf-8').read()
print(json.dumps({'jsonrpc':'2.0','id':2,'method':'tools/call','params':{'name':'execute_code','arguments':{'action':'execute','code':code}}}))
")
curl -s -m 590 -X POST http://127.0.0.1:8080/mcp \
  -H "Content-Type: application/json" -H "Accept: application/json, text/event-stream" \
  -H "mcp-session-id: $SID" -d "$BODY"
echo
