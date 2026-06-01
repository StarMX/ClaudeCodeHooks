# CLAUDE Code Hooks HTTP 后端

基于 .NET 10.0 的 ASP.NET Core HTTP Hook 后端服务，用于接收和处理 Claude Code Hook 事件，并保留 Git Hook 兼容端点。

## 核心能力

- 支持 14 个 Claude Code 主要事件、5 个 Git Hook 事件和工具 matcher 场景
- 统一使用 `appsettings.json` 管理服务、签名、Hook 和日志配置
- `/api/hooks/*` 与 `/api/config*` 默认启用签名验证
- `/health` 与 `/` 保持无需签名，便于探活和服务发现
- Handler 支持链式执行、超时取消、建议聚合和统一响应格式
- Hook 配置名兼容大小写、连字符、下划线和 handler 类名写法

## 快速开始

### 环境要求

- .NET 10.0 SDK 或更高版本
- Linux/macOS/Windows

### 启动服务

```bash
cd /data/projects/hooks

dotnet restore
dotnet build
dotnet run
```

服务默认监听 `http://localhost:5000`。

### 健康检查

健康检查不需要签名：

```bash
curl http://localhost:5000/health
```

## API 端点

### Claude Code 事件

| 端点 | 方法 | 描述 |
|------|------|------|
| `/api/hooks/SessionStart` | POST | 会话开始、恢复或上下文压缩 |
| `/api/hooks/Stop` | POST | Claude 完成响应 |
| `/api/hooks/StopFailure` | POST | 轮次因 API 错误结束 |
| `/api/hooks/UserPromptSubmit` | POST | 用户提交提示 |
| `/api/hooks/PermissionRequest` | POST | 权限请求 |
| `/api/hooks/PermissionDenied` | POST | 权限被自动模式分类器拒绝 |
| `/api/hooks/PreToolUse` | POST | 工具执行前 |
| `/api/hooks/PostToolUse` | POST | 工具执行成功后 |
| `/api/hooks/PostToolUseFailure` | POST | 工具执行失败后 |
| `/api/hooks/Notification` | POST | Claude 发送通知 |
| `/api/hooks/InstructionsLoaded` | POST | 指令文件加载完成 |
| `/api/hooks/SubagentStart` | POST | 子代理启动 |
| `/api/hooks/SubagentStop` | POST | 子代理停止 |
| `/api/hooks/TeammateIdle` | POST | 团队成员空闲 |

### Git Hook 兼容端点

| 端点 | 方法 | 描述 |
|------|------|------|
| `/api/hooks/pre-commit` | POST | 预提交钩子 |
| `/api/hooks/post-commit` | POST | 提交后钩子 |
| `/api/hooks/pre-receive` | POST | 接收前钩子 |
| `/api/hooks/post-receive` | POST | 接收后钩子 |
| `/api/hooks/update` | POST | 引用更新钩子 |

### 配置和系统端点

| 端点 | 方法 | 签名 | 描述 |
|------|------|------|------|
| `/api/config` | GET | 需要 | 获取当前配置 |
| `/api/config/{hookType}` | PUT | 需要 | 更新指定 Hook 配置 |
| `/health` | GET | 不需要 | 健康检查 |
| `/` | GET | 不需要 | 服务信息 |

## 签名验证

`appsettings.json` 默认启用签名验证：

```json
{
  "Security": {
    "SecretToken": "mx-star",
    "SignatureHeader": "X-Hook-Signature",
    "EnableSignatureValidation": true
  }
}
```

受保护路径：

- `/api/hooks/*`
- `/api/config*`

公开路径：

- `/health`
- `/`

### 静态令牌方式

当前 `claude-hooks.json` 使用静态头，适合 Claude Code HTTP hook 配置：

```json
{
  "headers": {
    "X-Hook-Signature": "mx-star"
  }
}
```

请求示例：

```bash
curl -X POST http://localhost:5000/api/hooks/SessionStart \
  -H "Content-Type: application/json" \
  -H "X-Hook-Signature: mx-star" \
  -d '{}'
```

### HMAC-SHA256 方式

中间件也兼容 `sha256=<hex>` 签名，签名内容为原始请求体：

```bash
body='{}'
sig=$(python3 - <<'PY'
import hmac, hashlib
print(hmac.new(b'mx-star', b'{}', hashlib.sha256).hexdigest())
PY
)

printf '%s' "$body" | curl -X POST http://localhost:5000/api/hooks/SessionStart \
  -H "Content-Type: application/json" \
  -H "X-Hook-Signature: sha256=$sig" \
  --data-binary @-
```

## 请求格式

路由端点会补全 `eventType`，因此最小请求体可以是 `{}`：

```bash
curl -X POST http://localhost:5000/api/hooks/SessionStart \
  -H "Content-Type: application/json" \
  -H "X-Hook-Signature: mx-star" \
  -d '{}'
```

完整请求示例：

```json
{
  "requestId": "unique-request-id",
  "sessionId": "session-123",
  "eventType": "PreToolUse",
  "action": "PreToolUse",
  "toolName": "Bash",
  "userPrompt": "检查项目状态",
  "timestamp": "2026-06-01T10:00:00Z",
  "repository": {
    "name": "hooks",
    "url": "https://example.invalid/hooks",
    "branch": "main"
  },
  "payload": {
    "command": "dotnet build --no-restore"
  },
  "metadata": {
    "reason": "manual smoke test"
  }
}
```

字段说明：

- `eventType`：可选；未提供时由路由设置。
- `action`：可选；非空时优先作为 Hook 类型。
- `repository`、`payload`、`timestamp`：可选；处理器应按缺省数据安全处理。
- `repository.url`：可选；不再作为模型入口必填项。

## 响应格式

```json
{
  "success": true,
  "status": "approved",
  "message": "所有处理器验证通过",
  "data": null,
  "suggestions": [],
  "processedAt": "2026-06-01T10:00:05Z",
  "timestamp": "2026-06-01T10:00:05Z",
  "executionTime": 12,
  "handlersResults": [
    {
      "handlerName": "SessionStartHandler",
      "success": true,
      "message": "会话初始化完成",
      "executionTime": 10
    }
  ]
}
```

| `status` | `success` | HTTP 行为 | 含义 |
|----------|-----------|-----------|------|
| `approved` | `true` | 200 | 所有处理器通过 |
| `warning` | `true` | 200 | 通过，但返回建议 |
| `rejected` | `false` | 400 | 处理器拒绝、配置缺失或请求无效 |
| `timeout` | `false` | 400 | 处理器链超时 |
| `error` | `false` | 500/400 | 处理异常 |

## 配置匹配规则

`ConfigManager` 查找 Hook 配置时会规范化名称，兼容：

- 大小写差异：`SessionStart` / `sessionstart`
- 连字符和下划线差异：`pre-commit` / `PreCommit` / `pre_commit`
- 默认配置回退：`Default` / `default`

`BaseHookHandler.CanHandle` 也会兼容：

- `HookType`：例如 `SessionStart`
- handler 类名：例如 `SessionStartHandler`
- 去掉 `Handler` 后缀的类名：例如 `SessionStart`

因此以下配置都能匹配到对应处理器：

```json
{
  "Hooks": {
    "SessionStart": {
      "Enable": true,
      "TimeoutSeconds": 30,
      "Handlers": ["SessionStartHandler"]
    },
    "PreCommit": {
      "Enable": true,
      "TimeoutSeconds": 30,
      "Handlers": ["PreCommitHookHandler"]
    }
  }
}
```

## Claude Code 集成

当前项目根目录提供 `claude-hooks.json`，示例片段：

```json
{
  "hooks": {
    "SessionStart": [
      {
        "hooks": [
          {
            "type": "http",
            "url": "http://localhost:5000/api/hooks/SessionStart",
            "timeout": 30,
            "headers": {
              "X-Hook-Signature": "mx-star"
            }
          }
        ]
      }
    ]
  }
}
```

如需在 Claude Code 中启用，把相同结构合并到对应项目的 `.claude/settings.json` 或用户级设置中。

## 处理器开发

新增处理器需要：

1. 继承 `BaseHookHandler`
2. 实现 `HookType`、`Description` 和 `HandleAsync`
3. 在 `ServiceCollectionExtensions.cs` 注册
4. 在 `appsettings.json` 的对应 Hook 下添加 handler 名称

示例：

```csharp
public class CustomHandler : BaseHookHandler
{
    public override string HookType => "CustomEvent";
    public override string Description => "自定义处理器";

    public CustomHandler(ILogger<CustomHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(
        HookRequest request,
        CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("处理自定义事件");
        await Task.Delay(10, cancellationToken);
        return Success("处理完成");
    }
}
```

注册：

```csharp
services.AddScoped<IHookHandler, CustomHandler>();
```

配置：

```json
{
  "Hooks": {
    "CustomEvent": {
      "Enable": true,
      "TimeoutSeconds": 30,
      "Handlers": ["CustomHandler"]
    }
  }
}
```

## 验证命令

### 编译

```bash
dotnet build --no-restore
```

预期：`0` error，`0` warning。

### 冒烟测试

```bash
# 已签名 Hook 请求
printf '%s' '{}' | curl -s -i -X POST http://127.0.0.1:5000/api/hooks/SessionStart \
  -H 'Content-Type: application/json' \
  -H 'X-Hook-Signature: mx-star' \
  --data-binary @-

# 未签名 Hook 请求应返回 401
printf '%s' '{}' | curl -s -i -X POST http://127.0.0.1:5000/api/hooks/SessionStart \
  -H 'Content-Type: application/json' \
  --data-binary @-

# 健康检查不需要签名
curl -s -i http://127.0.0.1:5000/health
```

也可以运行项目自带脚本：

```bash
./test-api.sh
```

## 故障排查

### 返回 401 Unauthorized

- 检查是否访问 `/api/hooks/*` 或 `/api/config*`。
- 确认请求头包含 `X-Hook-Signature`。
- 静态令牌方式下，值必须与 `Security.SecretToken` 一致。
- HMAC 方式下，签名必须基于原始请求体计算。

### 返回“未找到 Hook 配置”

- 确认 `appsettings.json` 中存在对应 `Hooks` 配置。
- Git Hook 名称可写为 `pre-commit` 或 `PreCommit`，会自动规范化匹配。
- 没有匹配配置时会尝试 `Default` 回退。

### 返回“未找到处理器”

- 确认处理器已在 `ServiceCollectionExtensions.cs` 注册。
- `Handlers` 可写 handler 类名（如 `SessionStartHandler`）或 `HookType`（如 `SessionStart`）。

## 相关文档

- [CLAUDE-CODE-27-EVENTS.md](CLAUDE-CODE-27-EVENTS.md) - Claude Code 事件说明
- [COMPLETE-IMPLEMENTATION.md](COMPLETE-IMPLEMENTATION.md) - 实现和架构说明
---

**版本**: 2.0.0  
**.NET 版本**: .NET 10.0  
**最后更新**: 2026-06-01
