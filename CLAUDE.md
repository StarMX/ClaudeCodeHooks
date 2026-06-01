# CLAUDE.md

## 项目概览

这是 .NET 10.0 ASP.NET Core HTTP Hook 后端，负责接收 Claude Code Hook 和兼容 Git Hook 事件。主工作目录是 `/data/projects/hooks`。

## 常用命令

```bash
# 编译验证
dotnet build --no-restore

# 启动服务
dotnet run

# 冒烟测试（服务启动后）
./test-api.sh
```

服务默认监听 `http://localhost:5000`。

## 关键约定

- `/api/hooks/*` 和 `/api/config*` 默认需要 `X-Hook-Signature`。
- `/health` 和 `/` 不需要签名，供探活和服务发现使用。
- 当前开发配置的静态 token 是 `mx-star`；生产环境必须更换 `Security.SecretToken`。
- Hook 路由方法会补全 `request.EventType`，不要重新把 `eventType` 设为模型入口必填项。
- `HookProcessor` 解析 Hook 类型时，只有 `Action` 非空才优先使用，否则回退到 `EventType`。
- Handler 必须实现 `HandleAsync(HookRequest request, CancellationToken cancellationToken = default)`，并把 token 传给可取消操作。
- Handler 配置可写 `HookType` 或类名，例如 `SessionStart` / `SessionStartHandler`。
- Hook 配置名匹配会忽略大小写、连字符和下划线，例如 `pre-commit` 可匹配 `PreCommit`。

## 重要文件

| 文件 | 用途 |
|------|------|
| `Program.cs` | ASP.NET Core 启动、middleware 顺序、健康检查 |
| `Controllers/HooksController.cs` | 22 个 Hook/config API 端点 |
| `Services/HookProcessor.cs` | Hook 配置查找、handler 链执行、超时和响应聚合 |
| `Services/ConfigManager.cs` | appsettings 读取、Hook 配置规范化匹配 |
| `Handlers/BaseHookHandler.cs` | handler 匹配、统一 Success/Failure 响应 |
| `Middleware/SignatureValidationMiddleware.cs` | 静态 token 和 HMAC-SHA256 签名验证 |
| `appsettings.json` | 服务、签名、Hook 和日志配置 |
| `claude-hooks.json` | 当前 Claude Code HTTP hook 示例配置 |
| `docs/integration-guide.md` | 外部接入指南 |
| `docs/runbook.md` | 运维与验证手册 |

## 验证清单

修改 Hook 请求、签名、handler 或配置匹配逻辑后至少运行：

```bash
dotnet build --no-restore
```

如改动影响 HTTP 行为，启动服务后运行：

```bash
./test-api.sh
```
