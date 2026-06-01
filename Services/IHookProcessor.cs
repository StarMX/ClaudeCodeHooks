using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Services;

/// <summary>
/// Hook 处理器接口，定义处理 Hook 请求的核心方法
/// 负责协调多个处理器执行，处理超时控制，并生成统一的响应结果
/// </summary>
public interface IHookProcessor
{
    /// <summary>
    /// 验证 Hook 请求的有效性
    /// </summary>
    /// <param name="request">要验证的 Hook 请求</param>
    /// <returns>如果请求有效返回 true，否则返回 false</returns>
    bool ValidateRequest(HookRequest request);

    /// <summary>
    /// 异步处理 Hook 请求，使用默认超时时间（30秒）
    /// </summary>
    /// <param name="request">Hook 请求数据，包含事件类型、时间戳、仓库信息等</param>
    /// <param name="cancellationToken">取消令牌，用于支持请求取消和超时控制</param>
    /// <returns>返回处理后的 HookResponse 响应对象</returns>
    Task<HookResponse> ProcessAsync(
        HookRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 异步处理 Hook 请求，使用默认超时时间（30秒）
    /// </summary>
    /// <param name="hookType">Hook 类型标识符，用于匹配对应的配置和处理器</param>
    /// <param name="request">Hook 请求数据，包含事件类型、时间戳、仓库信息等</param>
    /// <param name="cancellationToken">取消令牌，用于支持请求取消和超时控制</param>
    /// <returns>返回处理后的 HookResponse 响应对象</returns>
    Task<HookResponse> ProcessAsync(
        string hookType,
        HookRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 异步处理 Hook 请求，支持自定义超时时间
    /// </summary>
    /// <param name="hookType">Hook 类型标识符，用于匹配对应的配置和处理器</param>
    /// <param name="request">Hook 请求数据，包含事件类型、时间戳、仓库信息等</param>
    /// <param name="timeoutSeconds">自定义超时时间（秒），覆盖配置中的默认超时设置</param>
    /// <param name="cancellationToken">取消令牌，用于支持请求取消和超时控制</param>
    /// <returns>返回处理后的 HookResponse 响应对象</returns>
    Task<HookResponse> ProcessAsync(
        string hookType,
        HookRequest request,
        int timeoutSeconds,
        CancellationToken cancellationToken = default);
}
