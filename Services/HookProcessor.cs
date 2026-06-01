using System.Diagnostics;
using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Services;

/// <summary>
/// Hook 处理器实现类，负责协调多个处理器执行 Hook 请求
/// 支持超时控制、处理器链式执行、结果聚合和错误处理
/// </summary>
public class HookProcessor : IHookProcessor
{
    /// <summary>
    /// 所有已注册的 Hook 处理器集合
    /// </summary>
    private readonly IEnumerable<IHookHandler> _handlers;

    /// <summary>
    /// 配置管理器，用于获取 Hook 类型对应的配置信息
    /// </summary>
    private readonly IConfigManager _configManager;

    /// <summary>
    /// 日志记录器，用于记录处理过程中的详细信息
    /// </summary>
    private readonly ILogger<HookProcessor> _logger;

    /// <summary>
    /// 初始化 HookProcessor 实例
    /// </summary>
    /// <param name="handlers">已注册的处理器集合</param>
    /// <param name="configManager">配置管理器实例</param>
    /// <param name="logger">日志记录器实例</param>
    public HookProcessor(
        IEnumerable<IHookHandler> handlers,
        IConfigManager configManager,
        ILogger<HookProcessor> logger)
    {
        _handlers = handlers ?? throw new ArgumentNullException(nameof(handlers));
        _configManager = configManager ?? throw new ArgumentNullException(nameof(configManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 验证 Hook 请求的有效性
    /// </summary>
    /// <param name="request">要验证的 Hook 请求</param>
    /// <returns>如果请求有效返回 true，否则返回 false</returns>
    public bool ValidateRequest(HookRequest request)
    {
        if (request == null)
        {
            _logger.LogWarning("Hook 请求验证失败: 请求对象为空");
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.EventType) && string.IsNullOrWhiteSpace(request.Action))
        {
            _logger.LogWarning("Hook 请求验证失败: EventType 和 Action 均为空");
            return false;
        }

        _logger.LogDebug("Hook 请求验证通过: EventType={EventType}, Action={Action}", request.EventType, request.Action);
        return true;
    }

    /// <summary>
    /// 异步处理 Hook 请求，使用默认超时时间（30秒）
    /// </summary>
    /// <param name="request">Hook 请求数据</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理后的响应对象</returns>
    public async Task<HookResponse> ProcessAsync(
        HookRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return CreateResponse(
                "rejected",
                "Hook 请求无效: 请求对象不能为空",
                new List<HandlerResult>(),
                0);
        }

        var hookType = !string.IsNullOrWhiteSpace(request.Action)
            ? request.Action
            : request.EventType;
        var defaultTimeout = _configManager.GetConfig().Server.TimeoutSeconds;
        return await ProcessAsync(hookType, request, defaultTimeout, cancellationToken);
    }

    /// <summary>
    /// 异步处理 Hook 请求，使用默认超时时间（30秒）
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <param name="request">Hook 请求数据</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理后的响应对象</returns>
    public async Task<HookResponse> ProcessAsync(
        string hookType,
        HookRequest request,
        CancellationToken cancellationToken = default)
    {
        var defaultTimeout = _configManager.GetConfig().Server.TimeoutSeconds;
        return await ProcessAsync(hookType, request, defaultTimeout, cancellationToken);
    }

    /// <summary>
    /// 异步处理 Hook 请求，支持自定义超时时间
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <param name="request">Hook 请求数据</param>
    /// <param name="timeoutSeconds">自定义超时时间（秒）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理后的响应对象</returns>
    public async Task<HookResponse> ProcessAsync(
        string hookType,
        HookRequest request,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        if (!ValidateRequest(request) || string.IsNullOrWhiteSpace(hookType))
        {
            return CreateResponse(
                "rejected",
                "Hook 请求无效: EventType 或 Action 不能为空",
                new List<HandlerResult>(),
                stopwatch.ElapsedMilliseconds);
        }

        _logger.LogInformation(
            "开始处理 Hook 请求: 类型={HookType}, 请求ID={RequestId}, 超时时间={TimeoutSeconds}秒",
            hookType, request.EventType, timeoutSeconds);

        var hookConfig = _configManager.GetHookConfig(hookType);

        if (hookConfig == null)
        {
            _logger.LogWarning("未找到 Hook 配置: {HookType}", hookType);
            return CreateResponse(
                "rejected",
                $"未找到 Hook 配置: {hookType}",
                new List<HandlerResult>(),
                stopwatch.ElapsedMilliseconds);
        }

        if (!hookConfig.Enable)
        {
            _logger.LogInformation("Hook 已禁用: {HookType}", hookType);
            return CreateResponse(
                "approved",
                $"Hook 已禁用: {hookType}",
                new List<HandlerResult>(),
                stopwatch.ElapsedMilliseconds);
        }

        var effectiveTimeout = timeoutSeconds > 0 ? timeoutSeconds : hookConfig.TimeoutSeconds;
        effectiveTimeout = Math.Max(1, Math.Min(effectiveTimeout, 300));

        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(effectiveTimeout));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, timeoutCts.Token);

        var handlersResults = new List<HandlerResult>();
        var allSuggestions = new List<string>();
        var hasWarning = false;
        var isRejected = false;

        try
        {
            if (hookConfig.Handlers == null || hookConfig.Handlers.Count == 0)
            {
                _logger.LogWarning("Hook 配置中没有定义处理器: {HookType}", hookType);
                return CreateResponse(
                    "approved",
                    "Hook 配置中没有定义处理器",
                    handlersResults,
                    stopwatch.ElapsedMilliseconds);
            }

            _logger.LogInformation(
                "开始执行处理器链: 处理器数量={HandlerCount}, Hook类型={HookType}",
                hookConfig.Handlers.Count, hookType);

            foreach (var handlerName in hookConfig.Handlers)
            {
                var handlerStopwatch = Stopwatch.StartNew();

                try
                {
                    var handler = _handlers.FirstOrDefault(h => h.CanHandle(handlerName));

                    if (handler == null)
                    {
                        _logger.LogWarning(
                            "未找到处理器: 处理器名称={HandlerName}, Hook类型={HookType}",
                            handlerName, hookType);

                        handlersResults.Add(new HandlerResult
                        {
                            HandlerName = handlerName,
                            Success = false,
                            Message = $"未找到处理器: {handlerName}",
                            ExecutionTime = handlerStopwatch.ElapsedMilliseconds
                        });
                        return CreateResponse(
                            "rejected",
                            $"未找到处理器: {handlerName}",
                            handlersResults,
                            stopwatch.ElapsedMilliseconds);
                    }

                    _logger.LogDebug(
                        "执行处理器: 处理器名称={HandlerName}, Hook类型={HookType}",
                        handlerName, hookType);

                    var handlerResponse = await handler.HandleAsync(request, linkedCts.Token);

                    handlerStopwatch.Stop();

                    var handlerResult = new HandlerResult
                    {
                        HandlerName = handlerName,
                        Success = handlerResponse.Success,
                        Message = handlerResponse.Message,
                        ExecutionTime = handlerStopwatch.ElapsedMilliseconds
                    };

                    handlersResults.Add(handlerResult);

                    _logger.LogInformation(
                        "处理器执行完成: 处理器名称={HandlerName}, 执行结果={Success}, 执行时间={ExecutionTime}ms, Hook类型={HookType}",
                        handlerName, handlerResponse.Success, handlerStopwatch.ElapsedMilliseconds, hookType);

                    if (!handlerResponse.Success)
                    {
                        isRejected = true;
                        _logger.LogWarning(
                            "处理器拒绝请求: 处理器名称={HandlerName}, 拒绝原因={Reason}, Hook类型={HookType}",
                            handlerName, handlerResponse.Message, hookType);

                        return CreateResponse(
                            "rejected",
                            $"处理器 {handlerName} 拒绝请求: {handlerResponse.Message}",
                            handlersResults,
                            stopwatch.ElapsedMilliseconds);
                    }

                    if (handlerResponse.Suggestions != null && handlerResponse.Suggestions.Count > 0)
                    {
                        allSuggestions.AddRange(handlerResponse.Suggestions);
                        hasWarning = true;
                    }
                }
                catch (OperationCanceledException)
                {
                    if (timeoutCts.IsCancellationRequested)
                    {
                        _logger.LogError(
                            "Hook 处理超时: 类型={HookType}, 超时时间={TimeoutSeconds}秒, 处理器={HandlerName}",
                            hookType, effectiveTimeout, handlerName);

                        return CreateResponse(
                            "timeout",
                            $"Hook 处理超时，已执行 {handlersResults.Count} 个处理器",
                            handlersResults,
                            stopwatch.ElapsedMilliseconds);
                    }

                    _logger.LogWarning("Hook 处理被取消: 类型={HookType}", hookType);
                    throw;
                }
                catch (Exception ex)
                {
                    handlerStopwatch.Stop();

                    _logger.LogError(ex,
                        "处理器执行异常: 处理器名称={HandlerName}, 异常信息={Error}, Hook类型={HookType}",
                        handlerName, ex.Message, hookType);

                    handlersResults.Add(new HandlerResult
                    {
                        HandlerName = handlerName,
                        Success = false,
                        Message = $"处理器执行异常: {ex.Message}",
                        ExecutionTime = handlerStopwatch.ElapsedMilliseconds
                    });

                    return CreateResponse(
                        "rejected",
                        $"处理器 {handlerName} 执行异常: {ex.Message}",
                        handlersResults,
                        stopwatch.ElapsedMilliseconds);
                }
            }

            stopwatch.Stop();

            if (isRejected)
            {
                return CreateResponse(
                    "rejected",
                    "一个或多个处理器拒绝请求",
                    handlersResults,
                    stopwatch.ElapsedMilliseconds);
            }

            if (hasWarning)
            {
                _logger.LogInformation(
                    "Hook 处理完成（带警告）: 类型={HookType}, 处理器数量={HandlerCount}, 建议数量={SuggestionCount}, 总执行时间={TotalTime}ms",
                    hookType, handlersResults.Count, allSuggestions.Count, stopwatch.ElapsedMilliseconds);

                return CreateResponse(
                    "warning",
                    "Hook 处理完成，但存在改进建议",
                    handlersResults,
                    stopwatch.ElapsedMilliseconds,
                    allSuggestions);
            }

            _logger.LogInformation(
                "Hook 处理完成（批准）: 类型={HookType}, 处理器数量={HandlerCount}, 总执行时间={TotalTime}ms",
                hookType, handlersResults.Count, stopwatch.ElapsedMilliseconds);

            return CreateResponse(
                "approved",
                "所有处理器验证通过",
                handlersResults,
                stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            _logger.LogWarning("Hook 处理被取消: 类型={HookType}", hookType);

            return CreateResponse(
                "rejected",
                "Hook 处理被用户取消",
                handlersResults,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex,
                "Hook 处理异常: 类型={HookType}, 异常信息={Error}",
                hookType, ex.Message);

            return CreateResponse(
                "rejected",
                $"Hook 处理异常: {ex.Message}",
                handlersResults,
                stopwatch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// 创建统一的 Hook 响应对象
    /// </summary>
    /// <param name="status">响应状态：approved、rejected、warning、timeout</param>
    /// <param name="message">响应消息</param>
    /// <param name="handlersResults">各处理器的执行结果列表</param>
    /// <param name="executionTime">总执行时间（毫秒）</param>
    /// <param name="suggestions">改进建议列表（可选）</param>
    /// <returns>构造完成的 HookResponse 对象</returns>
    private HookResponse CreateResponse(
        string status,
        string message,
        List<HandlerResult> handlersResults,
        long executionTime,
        List<string>? suggestions = null)
    {
        var now = DateTime.UtcNow;
        return new HookResponse
        {
            Success = IsSuccessfulStatus(status),
            Status = status,
            Message = message,
            ProcessedAt = now,
            Timestamp = now,
            ExecutionTime = executionTime,
            HandlersResults = handlersResults,
            Suggestions = suggestions ?? new List<string>()
        };
    }

    private static bool IsSuccessfulStatus(string status)
    {
        return string.Equals(status, "approved", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "warning", StringComparison.OrdinalIgnoreCase);
    }
}
