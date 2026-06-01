using ClaudeCodeHooks.Handlers;
using ClaudeCodeHooks.Services;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// 服务集合扩展方法类
/// 提供 ClaudeCodeHooks 服务的依赖注入配置
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 添加 ClaudeCodeHooks 服务到依赖注入容器
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <returns>服务集合（支持链式调用）</returns>
    public static IServiceCollection AddClaudeCodeHooks(this IServiceCollection services)
    {
        // 注册所有 Hook 处理器 (14 个主要事件)
        
        // 会话生命周期事件
        services.AddScoped<IHookHandler, SessionStartHandler>();
        services.AddScoped<IHookHandler, StopHandler>();
        services.AddScoped<IHookHandler, StopFailureHandler>();
        
        // 用户交互事件
        services.AddScoped<IHookHandler, UserPromptSubmitHandler>();
        services.AddScoped<IHookHandler, PermissionRequestHandler>();
        services.AddScoped<IHookHandler, PermissionDeniedHandler>();
        
        // 工具执行事件
        services.AddScoped<IHookHandler, PreToolUseHandler>();
        services.AddScoped<IHookHandler, PostToolUseHandler>();
        services.AddScoped<IHookHandler, PostToolUseFailureHandler>();
        
        // 通知和上下文事件
        services.AddScoped<IHookHandler, NotificationHandler>();
        services.AddScoped<IHookHandler, InstructionsLoadedHandler>();
        
        // 子代理和团队协作事件
        services.AddScoped<IHookHandler, SubagentStartHandler>();
        services.AddScoped<IHookHandler, SubagentStopHandler>();
        services.AddScoped<IHookHandler, TeammateIdleHandler>();
        
        // 原有 Git Hook 事件 (保持兼容)
        services.AddScoped<IHookHandler, PreCommitHookHandler>();
        services.AddScoped<IHookHandler, PostCommitHandler>();
        services.AddScoped<IHookHandler, PreReceiveHandler>();
        services.AddScoped<IHookHandler, PostReceiveHandler>();
        services.AddScoped<IHookHandler, UpdateHandler>();

        // 注册 Hook 分发器
        services.AddScoped<HookDispatcher>();

        // 注册配置管理器（单例）
        services.AddSingleton<IConfigManager, ConfigManager>();

        // 注册 Hook 处理器协调器
        services.AddScoped<IHookProcessor, HookProcessor>();

        return services;
    }
}
