# CLAUDE Code Hooks HTTP 后端 - 完整实现文档

## 📋 文档概述

本文档详细介绍 CLAUDE Code Hooks HTTP 后端的完整实现，包括架构设计、核心组件、API 端点和配置系统。

## 🎯 项目目标

构建一个高性能的 HTTP Hook 后端服务，支持 **CLAUDE Code 全部 27 个 Hook 事件**，包括：

- **14 个主要 CLAUDE Code 事件**
- **5 个 Git Hook 事件**（保持兼容）
- **8 种工具 Matcher 组合**

## 🏗️ 系统架构

### 架构图

```
┌─────────────────────────────────────────────────────────┐
│                    CLAUDE Code CLI                      │
└──────────────────┬──────────────────────────────────────┘
                   │ HTTP POST
                   ▼
┌─────────────────────────────────────────────────────────┐
│              ASP.NET Core Web API                       │
│  ┌─────────────────────────────────────────────────┐    │
│  │           HooksController (22 endpoints)        │    │
│  └─────────────────────┬───────────────────────────┘    │
│                        │                                 │
│  ┌─────────────────────▼───────────────────────────┐    │
│  │              HookDispatcher                      │    │
│  │         (事件分发与负载均衡)                     │    │
│  └─────────────────────┬───────────────────────────┘    │
│                        │                                 │
│  ┌─────────────────────▼───────────────────────────┐    │
│  │           HookProcessor                          │    │
│  │         (处理器协调器)                           │    │
│  └─────────────────────┬───────────────────────────┘    │
│                        │                                 │
│  ┌─────────────────────▼───────────────────────────┐    │
│  │         Handler Chain (19 handlers)              │    │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐       │    │
│  │  │SessionStart│ │PreToolUse│  │PreCommit │  ...  │    │
│  │  └──────────┘  └──────────┘  └──────────┘       │    │
│  └─────────────────────────────────────────────────┘    │
│                                                          │
│  ┌─────────────────────────────────────────────────┐    │
│  │            Middleware Pipeline                    │    │
│  │  ┌─────────────────┐  ┌────────────────────┐     │    │
│  │  │RequestLogging   │  │SignatureValidation │     │    │
│  │  └─────────────────┘  └────────────────────┘     │    │
│  └─────────────────────────────────────────────────┘    │
│                                                          │
│  ┌─────────────────────────────────────────────────┐    │
│  │            ConfigManager                         │    │
│  │         (统一配置系统 appsettings.json)           │    │
│  └─────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────┘
```

## 📦 核心组件

### 1. 控制器层 (Controllers)

#### HooksController

**文件**: `Controllers/HooksController.cs`

**职责**:
- 接收和处理所有 Hook 请求
- 提供 22 个 REST API 端点
- 统一请求/响应处理

**API 端点**:

```csharp
[HttpPost("SessionStart")]           // 会话开始
[HttpPost("Stop")]                   // 会话停止
[HttpPost("StopFailure")]            // 停止失败
[HttpPost("UserPromptSubmit")]       // 用户提示提交
[HttpPost("PermissionRequest")]       // 权限请求
[HttpPost("PermissionDenied")]       // 权限拒绝
[HttpPost("PreToolUse")]             // 工具执行前
[HttpPost("PostToolUse")]            // 工具执行后
[HttpPost("PostToolUseFailure")]     // 工具执行失败
[HttpPost("Notification")]           // 通知
[HttpPost("InstructionsLoaded")]      // 指令加载
[HttpPost("SubagentStart")]          // 子代理开始
[HttpPost("SubagentStop")]           // 子代理停止
[HttpPost("TeammateIdle")]           // 团队成员空闲
[HttpPost("pre-commit")]             // 预提交
[HttpPost("post-commit")]            // 提交后
[HttpPost("pre-receive")]            // 接收前
[HttpPost("post-receive")]           // 接收后
[HttpPost("update")]                 // 引用更新
```

### 2. 服务层 (Services)

#### HookDispatcher

**文件**: `Services/HookDispatcher.cs`

**职责**:
- 根据 EventType 分发请求到正确的处理器
- 维护处理器注册表
- 动态处理器选择

**核心逻辑**:

```csharp
public async Task<HookResponse> DispatchAsync(HookRequest request)
{
    var handler = _serviceProvider.GetServices<IHookHandler>()
        .FirstOrDefault(h => h.HookType == request.EventType);
    
    if (handler == null)
    {
        return NotFound($"未找到处理器: {request.EventType}");
    }
    
    return await handler.HandleAsync(request);
}
```

#### HookProcessor

**文件**: `Services/HookProcessor.cs`

**职责**:
- 协调多个处理器执行
- 管理处理器链
- 收集执行结果

**核心逻辑**:

```csharp
public async Task<HookResponse> ProcessAsync(HookRequest request)
{
    var handlers = _handlers.Where(h => h.HookType == request.EventType);
    var results = new List<HandlerResult>();
    
    foreach (var handler in handlers)
    {
        var result = await ExecuteHandlerAsync(handler, request);
        results.Add(result);
        
        if (!result.Success && request.BlockOnFailure)
        {
            break;
        }
    }
    
    return AggregateResults(results);
}
```

#### ConfigManager

**文件**: `Services/ConfigManager.cs`

**职责**:
- 管理应用程序配置
- 支持配置热重载
- 提供强类型配置访问

**配置源**: `appsettings.json`（统一配置）

### 3. 处理器层 (Handlers)

#### 处理器基类

**文件**: `Handlers/BaseHookHandler.cs`

```csharp
public abstract class BaseHookHandler : IHookHandler
{
    public abstract string HookType { get; }
    public abstract string Description { get; }
    
    protected ILogger<BaseHookHandler> Logger { get; }
    
    public abstract Task<HookResponse> HandleAsync(
        HookRequest request,
        CancellationToken cancellationToken = default);
    
    protected HookResponse Success(string message, Dictionary<string, object>? data = null);
    protected HookResponse Failure(string message, Dictionary<string, object>? data = null);
    protected HookResponse Warning(string message, Dictionary<string, object>? data = null);
}
```

#### 处理器实现 (19个)

##### 会话生命周期事件 (3个)

1. **SessionStartHandler**
   - 检测会话恢复和上下文压缩
   - 加载项目上下文

2. **StopHandler**
   - 验证任务完成度
   - 运行测试
   - 生成总结

3. **StopFailureHandler**
   - 错误处理
   - 重试逻辑

##### 用户交互事件 (3个)

4. **UserPromptSubmitHandler**
   - 验证用户提示
   - 添加动态上下文

5. **PermissionRequestHandler**
   - 自动批准安全操作
   - 阻止危险权限请求

6. **PermissionDeniedHandler**
   - 记录权限拒绝事件
   - 安全审计

##### 工具执行事件 (3个)

7. **PreToolUseHandler**
   - 验证工具调用参数
   - 阻止危险操作
   - 检查文件路径

8. **PostToolUseHandler**
   - 运行格式化工具
   - 触发 linter
   - 记录文件变更

9. **PostToolUseFailureHandler**
   - 错误日志记录
   - 失败通知

##### 通知和上下文事件 (2个)

10. **NotificationHandler**
    - 处理系统通知
    - 用户提醒

11. **InstructionsLoadedHandler**
    - 加载项目指令
    - 缓存指令文件

##### 团队协作事件 (3个)

12. **SubagentStartHandler**
    - 初始化子代理上下文
    - 任务分配

13. **SubagentStopHandler**
    - 验证子代理结果
    - 触发后续操作

14. **TeammateIdleHandler**
    - 任务分配优化
    - 团队协作管理

##### Git Hook 事件 (5个)

15. **PreCommitHookHandler**
    - 代码检查
    - 格式验证

16. **PostCommitHandler**
    - 提交通知
    - CI 触发

17. **PreReceiveHandler**
    - 权限验证
    - 分支保护

18. **PostReceiveHandler**
    - 部署触发
    - 通知团队

19. **UpdateHandler**
    - 引用更新通知
    - 同步状态

### 4. 中间件层 (Middleware)

#### RequestLoggingMiddleware

**文件**: `Middleware/RequestLoggingMiddleware.cs`

**功能**:
- 记录所有 HTTP 请求
- 请求/响应耗时统计
- 请求上下文增强

#### SignatureValidationMiddleware

**文件**: `Middleware/SignatureValidationMiddleware.cs`

**功能**:
- 仅保护 `/api/hooks/*` 和 `/api/config*`，`/health` 与 `/` 保持公开
- 支持静态 `X-Hook-Signature` 令牌，兼容当前 Claude Code HTTP hook 配置
- 支持 `sha256=<hmac>` HMAC-SHA256 签名
- 使用固定时间比较并记录安全审计日志

### 5. 模型层 (Models)

#### HookModels

**文件**: `Models/HookModels.cs`

```csharp
public class HookRequest
{
    public string RequestId { get; set; }
    public string SessionId { get; set; }
    public string EventType { get; set; }
    public string Action { get; set; }
    public string ToolName { get; set; }
    public string UserPrompt { get; set; }
    public DateTime Timestamp { get; set; }
    public RepositoryInfo? Repository { get; set; }
    public Dictionary<string, object>? Payload { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

public class HookResponse
{
    public bool Success { get; set; }
    public string Status { get; set; }
    public string Message { get; set; }
    public Dictionary<string, object>? Data { get; set; }
    public DateTime ProcessedAt { get; set; }
    public long ExecutionTime { get; set; }
    public List<HandlerResult>? HandlersResults { get; set; }
}
```

#### ConfigModels

**文件**: `Models/ConfigModels.cs`

```csharp
public class AppConfig
{
    public ServerConfig Server { get; set; }
    public SecurityConfig Security { get; set; }
    public Dictionary<string, HookConfig> Hooks { get; set; }
    public LoggingConfig Logging { get; set; }
}

public class HookConfig
{
    public bool Enable { get; set; }
    public int TimeoutSeconds { get; set; }
    public List<string> Handlers { get; set; }
    public Dictionary<string, string> CustomSettings { get; set; }
}
```

## 🔌 API 设计

### RESTful API 设计原则

1. **资源导向**: 使用名词而非动词
2. **HTTP 方法**: GET (查询), POST (创建), PUT (更新)
3. **状态码**: 使用标准 HTTP 状态码
4. **版本控制**: URL 路径中包含版本号

### 请求/响应格式

#### 请求格式

```json
{
  "requestId": "unique-id",
  "sessionId": "session-123",
  "eventType": "PreToolUse",
  "toolName": "Write",
  "userPrompt": "Create a new feature",
  "timestamp": "2026-05-30T10:00:00Z",
  "repository": {
    "name": "my-project",
    "url": "https://github.com/user/my-project",
    "branch": "main"
  },
  "metadata": {
    "file_path": "src/main.cs"
  }
}
```

#### 响应格式

```json
{
  "success": true,
  "status": "approved",
  "message": "验证通过",
  "data": {
    "suggestions": ["使用新语法"]
  },
  "processedAt": "2026-05-30T10:00:05Z",
  "executionTime": 50
}
```

## ⚙️ 配置系统

### 统一配置架构

项目使用 **ASP.NET Core 标准配置系统**，所有配置统一在 `appsettings.json` 中管理。

### appsettings.json 结构

```json
{
  "Server": {
    "Host": "0.0.0.0",
    "Port": 5000,
    "TimeoutSeconds": 30
  },
  "Security": {
    "SecretToken": "your-secret-token",
    "SignatureHeader": "X-Hook-Signature",
    "EnableSignatureValidation": true
  },
  "Hooks": {
    "SessionStart": {
      "Enable": true,
      "TimeoutSeconds": 30,
      "Handlers": ["SessionStartHandler"]
    }
  },
  "Logging": {
    "Level": "Information",
    "Format": "json",
    "OutputPath": "logs/hooks-.log"
  }
}
```

### CLAUDE Code 集成配置

`claude-hooks.json` 用于 CLAUDE Code CLI 集成：

```json
{
  "name": "claude-code-hooks",
  "version": "2.0.0",
  "hooks": {
    "SessionStart": {
      "endpoint": "http://localhost:5000/api/hooks/SessionStart",
      "enabled": true,
      "timeout": 30000
    }
  }
}
```

## 🔒 安全特性

### 签名验证

1. **HMAC-SHA256 签名验证**
2. **请求来源验证**
3. **安全审计日志**

### 配置安全

1. **密钥管理**: 使用环境变量存储密钥
2. **HTTPS 支持**: 配置 HTTPS 终结点
3. **CORS 策略**: 配置跨域访问策略

## 📊 性能优化

### 异步处理

- 所有 I/O 操作使用异步方法
- 非阻塞请求处理
- 并发请求支持

### 内存优化

- 对象池化
- 连接池管理
- 缓存机制

### 日志优化

- 结构化日志
- 日志级别控制
- 文件轮转

## 🧪 测试策略

### 单元测试

```csharp
[Fact]
public async Task SessionStartHandler_ShouldReturnSuccess()
{
    var handler = new SessionStartHandler(_logger);
    var request = new HookRequest
    {
        EventType = "SessionStart",
        SessionId = "test-session"
    };
    
    var response = await handler.HandleAsync(request);
    
    Assert.True(response.Success);
    Assert.Equal("approved", response.Status);
}
```

### 集成测试

```csharp
[Fact]
public async Task ApiEndpoint_ShouldReturnOk()
{
    var client = _factory.CreateClient();
    var response = await client.PostAsJsonAsync("/api/hooks/SessionStart", 
        new HookRequest { EventType = "SessionStart" });
    
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
}
```

## 🚀 部署策略

### Docker 部署

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet build -c Release

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ClaudeCodeHooks.dll"]
```

### Kubernetes 部署

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: claude-code-hooks
spec:
  replicas: 3
  selector:
    matchLabels:
      app: claude-code-hooks
  template:
    metadata:
      labels:
        app: claude-code-hooks
    spec:
      containers:
      - name: claude-code-hooks
        image: claude-code-hooks:latest
        ports:
        - containerPort: 5000
```

## 📈 监控和日志

### Serilog 配置

```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/claude-code-hooks-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();
```

### 健康检查

```csharp
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries
        });
    }
});
```

## 🔧 扩展开发

### 添加自定义处理器

1. 创建处理器类

```csharp
public class CustomHandler : BaseHookHandler
{
    public override string HookType => "CustomEvent";
    public override string Description => "自定义处理器";
    
    public CustomHandler(ILogger<CustomHandler> logger) : base(logger) { }
    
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

2. 注册处理器

```csharp
// ServiceCollectionExtensions.cs
services.AddScoped<IHookHandler, CustomHandler>();
```

3. 添加 API 端点

```csharp
// HooksController.cs
[HttpPost("CustomEvent")]
public async Task<IActionResult> CustomEvent([FromBody] HookRequest request)
{
    request.EventType = "CustomEvent";
    return await ProcessHookAsync(request);
}
```

## 📚 相关文档

- [README.md](README.md) - 项目基础文档
- [CLAUDE-CODE-27-EVENTS.md](CLAUDE-CODE-27-EVENTS.md) - 27 个事件详解
- [UPGRADE-DOTNET10.md](UPGRADE-DOTNET10.md) - .NET 10 升级说明

## 🐛 故障排查

### 常见问题

1. **服务无法启动**
   - 检查端口占用
   - 验证配置文件
   - 查看日志

2. **Hook 请求失败**
   - 检查签名配置
   - 验证请求格式
   - 查看日志

3. **性能问题**
   - 监控资源使用
   - 优化日志级别
   - 调整超时配置

## 📄 许可证

MIT License

## 🙏 致谢

感谢 CLAUDE Code 官方文档和社区支持！

---

**版本**: 2.0.0  
**.NET 版本**: .NET 10.0  
**最后更新**: 2026-06-01
