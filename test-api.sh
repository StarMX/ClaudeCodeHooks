#!/bin/bash

# Claude Code Hooks API 冒烟测试脚本

set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:5000}"
HOOK_SIGNATURE="${HOOK_SIGNATURE:-mx-star}"
AUTH_HEADER=("-H" "X-Hook-Signature: ${HOOK_SIGNATURE}")
JSON_HEADER=("-H" "Content-Type: application/json")

echo "========================================="
echo "Claude Code Hooks API 冒烟测试脚本"
echo "BASE_URL=${BASE_URL}"
echo "========================================="
echo ""

call_json() {
  local method="$1"
  local url="$2"
  local body="${3:-}"

  if [[ -n "$body" ]]; then
    curl -s -X "$method" "$url" "${JSON_HEADER[@]}" "${AUTH_HEADER[@]}" -d "$body" | jq .
  else
    curl -s -X "$method" "$url" "${AUTH_HEADER[@]}" | jq .
  fi
}

# 测试 1: 健康检查（不需要签名）
echo "测试 1: 健康检查"
echo "-------------------------------------------"
curl -s -X GET "$BASE_URL/health" | jq .
echo ""
echo ""

# 测试 2: 获取配置（需要签名）
echo "测试 2: 获取所有 Hook 配置"
echo "-------------------------------------------"
call_json GET "$BASE_URL/api/config"
echo ""
echo ""

# 测试 3: SessionStart 最小请求体（路由补全 eventType）
echo "测试 3: SessionStart 最小请求体"
echo "-------------------------------------------"
call_json POST "$BASE_URL/api/hooks/SessionStart" '{}'
echo ""
echo ""

# 测试 4: PreToolUse 带 payload.command
echo "测试 4: PreToolUse"
echo "-------------------------------------------"
call_json POST "$BASE_URL/api/hooks/PreToolUse" '{
  "toolName": "Bash",
  "payload": {
    "command": "dotnet build --no-restore"
  }
}'
echo ""
echo ""

# 测试 5: Pre-Commit Hook，无 payload 时不应空引用
echo "测试 5: Pre-Commit Hook（无 payload）"
echo "-------------------------------------------"
call_json POST "$BASE_URL/api/hooks/pre-commit" '{}'
echo ""
echo ""

# 测试 6: Pre-Commit Hook，带 files
echo "测试 6: Pre-Commit Hook（带 files）"
echo "-------------------------------------------"
call_json POST "$BASE_URL/api/hooks/pre-commit" '{
  "payload": {
    "files": ["src/main.cs", "src/utils.cs"]
  }
}'
echo ""
echo ""

# 测试 7: 未签名 Hook 请求应返回 401
echo "测试 7: 未签名 Hook 请求应返回 401"
echo "-------------------------------------------"
printf '%s' '{}' | curl -s -i -X POST "$BASE_URL/api/hooks/SessionStart" \
  -H "Content-Type: application/json" \
  --data-binary @-
echo ""
echo ""

echo "========================================="
echo "测试完成！"
echo "========================================="
