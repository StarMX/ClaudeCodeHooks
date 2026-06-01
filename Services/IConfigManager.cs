using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Services;

/// <summary>
/// 配置管理器接口，提供应用程序配置访问功能
/// </summary>
public interface IConfigManager
{
    /// <summary>
    /// 获取当前应用程序配置
    /// </summary>
    /// <returns>应用程序配置对象</returns>
    AppConfig GetConfig();

    /// <summary>
    /// 获取所有 Hook 配置
    /// </summary>
    /// <returns>所有 Hook 配置的字典</returns>
    Dictionary<string, HookConfig> GetAllHookConfigs();

    /// <summary>
    /// 根据 Hook 类型获取对应的配置
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <returns>对应的 Hook 配置，如果不存在则返回 null</returns>
    HookConfig? GetHookConfig(string hookType);

    /// <summary>
    /// 更新整个应用程序配置
    /// </summary>
    /// <param name="config">新的应用程序配置对象</param>
    void UpdateConfig(AppConfig config);

    /// <summary>
    /// 更新指定 Hook 类型的配置
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <param name="config">新的 Hook 配置对象</param>
    void UpdateHookConfig(string hookType, HookConfig config);

    /// <summary>
    /// 异步更新指定 Hook 类型的配置
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <param name="config">新的 Hook 配置对象</param>
    Task UpdateHookConfigAsync(string hookType, HookConfig config);

    /// <summary>
    /// 异步重新加载配置文件
    /// </summary>
    /// <returns>表示异步操作的任务</returns>
    Task ReloadConfigAsync();

    /// <summary>
    /// 保存当前配置到文件
    /// </summary>
    /// <returns>如果保存成功返回 true，否则返回 false</returns>
    bool SaveConfig();

    /// <summary>
    /// 配置变更事件，当配置被更新或重新加载时触发
    /// </summary>
    event EventHandler<AppConfig>? ConfigChanged;

    /// <summary>
    /// 获取是否启用签名验证
    /// </summary>
    /// <returns>如果启用签名验证则返回 true，否则返回 false</returns>
    bool GetEnableSignatureValidation();

    /// <summary>
    /// 获取签名验证头名称
    /// </summary>
    /// <returns>签名头名称，默认值为 "X-Hook-Signature"</returns>
    string GetSignatureHeader();

    /// <summary>
    /// 获取密钥令牌
    /// </summary>
    /// <returns>用于验证签名的密钥令牌</returns>
    string GetSecretToken();
}
