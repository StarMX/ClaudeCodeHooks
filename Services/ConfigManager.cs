using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ClaudeCodeHooks.Models;
using Microsoft.Extensions.Configuration;

namespace ClaudeCodeHooks.Services;

/// <summary>
/// 配置管理器实现类，负责配置的加载、保存和更新
/// 提供线程安全的配置访问和变更通知机制
/// 使用 ASP.NET Core 标准配置系统
/// </summary>
public class ConfigManager : IConfigManager
{
    /// <summary>
    /// 配置文件路径
    /// </summary>
    private readonly string _configPath;

    /// <summary>
    /// 日志记录器实例
    /// </summary>
    private readonly ILogger<ConfigManager> _logger;

    /// <summary>
    /// 用于保证线程安全的信号量
    /// </summary>
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// 当前应用程序配置对象
    /// </summary>
    private AppConfig _config;

    /// <summary>
    /// 配置变更事件，当配置被更新或重新加载时触发
    /// </summary>
    public event EventHandler<AppConfig>? ConfigChanged;

    /// <summary>
    /// 构造函数，初始化配置管理器
    /// </summary>
    /// <param name="configuration">ASP.NET Core 配置系统</param>
    /// <param name="logger">日志记录器实例</param>
    public ConfigManager(IConfiguration configuration, ILogger<ConfigManager> logger)
    {
        _configPath = "appsettings.json";
        _logger = logger ?? LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<ConfigManager>();
        _config = new AppConfig();

        // 从配置系统加载配置
        LoadConfigFromConfiguration(configuration);
    }

    /// <summary>
    /// 从 ASP.NET Core 配置系统加载配置
    /// </summary>
    /// <param name="configuration">配置系统实例</param>
    private void LoadConfigFromConfiguration(IConfiguration configuration)
    {
        try
        {
            _logger.LogInformation("正在从配置系统加载配置");

            // 绑定 Server 配置
            var serverSection = configuration.GetSection("Server");
            _config.Server = serverSection.Exists()
                ? serverSection.Get<ServerConfig>() ?? new ServerConfig()
                : new ServerConfig();

            // 绑定 Security 配置
            var securitySection = configuration.GetSection("Security");
            if (securitySection.Exists())
            {
                var enableSignatureValidationValue = securitySection["EnableSignatureValidation"];
                _config.Security = new SecurityConfig
                {
                    SecretToken = securitySection["SecretToken"] ?? "",
                    SignatureHeader = securitySection["SignatureHeader"] ?? "X-Hook-Signature",
                    EnableSignatureValidation = string.IsNullOrWhiteSpace(enableSignatureValidationValue)
                        || bool.TryParse(enableSignatureValidationValue, out var enabled) && enabled
                };
            }

            // 绑定 Hooks 配置
            var hooksSection = configuration.GetSection("Hooks");
            if (hooksSection.Exists())
            {
                _config.Hooks = new Dictionary<string, HookConfig>();
                foreach (var childSection in hooksSection.GetChildren())
                {
                    var hookConfig = new HookConfig
                    {
                        Enable = bool.TryParse(childSection["Enable"], out var enabled) && enabled,
                        TimeoutSeconds = int.TryParse(childSection["TimeoutSeconds"], out var timeout) ? timeout : 30,
                        Handlers = new List<string>(),
                        CustomSettings = new Dictionary<string, string>()
                    };

                    var handlersSection = childSection.GetSection("Handlers");
                    if (handlersSection.Exists())
                    {
                        hookConfig.Handlers = handlersSection.Get<List<string>>() ?? new List<string>();
                    }

                    _config.Hooks[childSection.Key] = hookConfig;
                }
            }

            // 绑定 Logging 配置
            var loggingSection = configuration.GetSection("Logging");
            if (loggingSection.Exists())
            {
                _config.Logging = new LoggingConfig
                {
                    Level = loggingSection["Level"] ?? "Information",
                    Format = loggingSection["Format"] ?? "json",
                    OutputPath = loggingSection["OutputPath"] ?? "logs/hooks-.log"
                };
            }

            _logger.LogInformation("配置加载成功");

            // 验证配置有效性
            if (ValidateConfig(_config))
            {
                _logger.LogInformation("配置验证通过");
            }
            else
            {
                _logger.LogWarning("配置验证失败，使用默认配置");
                _config = GetDefaultConfig();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载配置时发生错误");
            _logger.LogInformation("使用默认配置");
            _config = GetDefaultConfig();
        }
    }

    /// <summary>
    /// 获取当前应用程序配置
    /// 使用锁保证线程安全
    /// </summary>
    /// <returns>应用程序配置对象</returns>
    public AppConfig GetConfig()
    {
        _lock.Wait();
        try
        {
            return _config;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 根据 Hook 类型获取对应的配置
    /// 支持默认配置回退机制
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <returns>对应的 Hook 配置，如果不存在则返回 null</returns>
    public HookConfig? GetHookConfig(string hookType)
    {
        _lock.Wait();
        try
        {
            // 尝试从配置中查找指定类型的 Hook 配置，兼容大小写、连字符和下划线差异
            if (_config.Hooks != null && TryGetHookConfig(_config.Hooks, hookType, out var hookConfig))
            {
                return hookConfig;
            }

            // 如果找不到指定类型，尝试使用默认配置
            if (_config.Hooks != null && TryGetHookConfig(_config.Hooks, "default", out var defaultConfig))
            {
                _logger.LogDebug("未找到 {HookType} 配置，使用默认配置", hookType);
                return defaultConfig;
            }

            _logger.LogWarning("未找到 Hook 配置: {HookType}", hookType);
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 更新整个应用程序配置
    /// 验证配置有效性，保存配置并触发配置变更事件
    /// </summary>
    /// <param name="config">新的应用程序配置对象</param>
    public void UpdateConfig(AppConfig config)
    {
        _lock.Wait();
        try
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config), "配置对象不能为空");
            }

            _logger.LogInformation("正在更新应用程序配置");

            // 验证配置有效性
            if (!ValidateConfig(config))
            {
                throw new ArgumentException("配置验证失败，请检查配置项的有效性", nameof(config));
            }

            _config = config;

            // 保存配置到文件
            if (SaveConfig())
            {
                _logger.LogInformation("配置更新成功并已保存");

                // 触发配置变更事件
                ConfigChanged?.Invoke(this, _config);
            }
            else
            {
                _logger.LogWarning("配置更新成功但保存失败");
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 更新指定 Hook 类型的配置
    /// 如果 Hook 类型不存在，则添加新配置
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <param name="config">新的 Hook 配置对象</param>
    public void UpdateHookConfig(string hookType, HookConfig config)
    {
        _lock.Wait();
        try
        {
            if (string.IsNullOrWhiteSpace(hookType))
            {
                throw new ArgumentException("Hook 类型不能为空", nameof(hookType));
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config), "Hook 配置对象不能为空");
            }

            _logger.LogInformation("正在更新 Hook 配置: {HookType}", hookType);

            // 确保 Hooks 字典已初始化
            if (_config.Hooks == null)
            {
                _config.Hooks = new Dictionary<string, HookConfig>();
            }

            // 添加或更新 Hook 配置
            _config.Hooks[hookType] = config;

            // 保存配置到文件
            if (SaveConfig())
            {
                _logger.LogInformation("Hook 配置更新成功: {HookType}", hookType);

                // 触发配置变更事件
                ConfigChanged?.Invoke(this, _config);
            }
            else
            {
                _logger.LogWarning("Hook 配置更新成功但保存失败: {HookType}", hookType);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 异步更新指定 Hook 类型的配置
    /// 如果 Hook 类型不存在，则添加新配置
    /// </summary>
    /// <param name="hookType">Hook 类型标识符</param>
    /// <param name="config">新的 Hook 配置对象</param>
    public async Task UpdateHookConfigAsync(string hookType, HookConfig config)
    {
        await Task.Run(() => UpdateHookConfig(hookType, config));
    }

    /// <summary>
    /// 获取所有 Hook 配置
    /// 使用锁保证线程安全
    /// </summary>
    /// <returns>所有 Hook 配置的字典</returns>
    public Dictionary<string, HookConfig> GetAllHookConfigs()
    {
        _lock.Wait();
        try
        {
            return _config.Hooks ?? new Dictionary<string, HookConfig>();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 异步重新加载配置文件
    /// 使用锁保证线程安全
    /// 触发配置变更事件
    /// </summary>
    /// <returns>表示异步操作的任务</returns>
    public async Task ReloadConfigAsync()
    {
        await _lock.WaitAsync();
        try
        {
            _logger.LogInformation("正在重新加载配置文件");

            // 重新加载 appsettings.json
            if (File.Exists(_configPath))
            {
                var json = await File.ReadAllTextAsync(_configPath);
                var appConfig = JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (appConfig != null)
                {
                    _config = appConfig;
                    _logger.LogInformation("配置文件重新加载成功");
                }
            }
            else
            {
                _logger.LogWarning("配置文件不存在: {ConfigPath}", _configPath);
            }

            // 触发配置变更事件
            ConfigChanged?.Invoke(this, _config);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重新加载配置文件时发生错误");
            throw;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 保存当前配置到文件
    /// 使用 System.Text.Json 进行序列化
    /// </summary>
    /// <returns>如果保存成功返回 true，否则返回 false</returns>
    public bool SaveConfig()
    {
        try
        {
            _logger.LogInformation("正在保存配置到文件: {ConfigPath}", _configPath);

            // 确保目录存在
            var directory = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                _logger.LogInformation("已创建配置目录: {Directory}", directory);
            }

            // 序列化为 JSON 格式
            var json = JsonSerializer.Serialize(_config, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = null
            });

            // 写入文件
            File.WriteAllText(_configPath, json);

            _logger.LogInformation("配置保存成功");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存配置文件时发生错误: {ConfigPath}", _configPath);
            return false;
        }
    }

    /// <summary>
    /// 获取是否启用签名验证
    /// </summary>
    /// <returns>如果启用签名验证则返回 true，否则返回 false</returns>
    public bool GetEnableSignatureValidation()
    {
        _lock.Wait();
        try
        {
            return _config.Security?.EnableSignatureValidation ?? false;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 获取签名验证头名称
    /// </summary>
    /// <returns>签名头名称，默认值为 "X-Hook-Signature"</returns>
    public string GetSignatureHeader()
    {
        _lock.Wait();
        try
        {
            return _config.Security?.SignatureHeader ?? "X-Hook-Signature";
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 获取密钥令牌
    /// </summary>
    /// <returns>用于验证签名的密钥令牌</returns>
    public string GetSecretToken()
    {
        _lock.Wait();
        try
        {
            return _config.Security?.SecretToken ?? string.Empty;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// 验证配置的有效性
    /// 检查必需的字段和值的范围
    /// </summary>
    /// <param name="config">要验证的配置对象</param>
    /// <returns>如果配置有效返回 true，否则返回 false</returns>
    private bool ValidateConfig(AppConfig config)
    {
        if (config == null)
        {
            _logger.LogWarning("配置对象为空");
            return false;
        }

        // 验证服务器配置
        if (config.Server == null)
        {
            _logger.LogWarning("服务器配置为空");
            return false;
        }

        if (config.Server.Port < 1 || config.Server.Port > 65535)
        {
            _logger.LogWarning("服务器端口无效: {Port}", config.Server.Port);
            return false;
        }

        if (config.Server.TimeoutSeconds < 1 || config.Server.TimeoutSeconds > 300)
        {
            _logger.LogWarning("服务器超时时间无效: {TimeoutSeconds}", config.Server.TimeoutSeconds);
            return false;
        }

        // 验证安全配置
        if (config.Security == null)
        {
            _logger.LogWarning("安全配置为空");
            return false;
        }

        // 验证日志配置
        if (config.Logging == null)
        {
            _logger.LogWarning("日志配置为空");
            return false;
        }

        // 验证 Hooks 配置
        if (config.Hooks == null)
        {
            _logger.LogWarning("Hooks 配置为空");
            return false;
        }

        // 使用数据注解进行验证
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(config);

        if (!Validator.TryValidateObject(config, validationContext, validationResults, true))
        {
            foreach (var error in validationResults)
            {
                _logger.LogWarning("配置验证错误: {Error}", error.ErrorMessage);
            }
            return false;
        }

        return true;
    }

    private static bool TryGetHookConfig(
        Dictionary<string, HookConfig> hooks,
        string hookType,
        out HookConfig hookConfig)
    {
        if (hooks.TryGetValue(hookType, out hookConfig!))
        {
            return true;
        }

        var normalizedHookType = NormalizeHookType(hookType);
        var match = hooks.FirstOrDefault(pair => NormalizeHookType(pair.Key) == normalizedHookType);
        if (!string.IsNullOrEmpty(match.Key))
        {
            hookConfig = match.Value;
            return true;
        }

        hookConfig = null!;
        return false;
    }

    private static string NormalizeHookType(string value)
    {
        return new string((value ?? string.Empty)
            .Where(char.IsLetterOrDigit)
            .Select(char.ToLowerInvariant)
            .ToArray());
    }

    /// <summary>
    /// 获取默认配置
    /// 定义应用程序的默认配置值
    /// </summary>
    /// <returns>默认的应用程序配置对象</returns>
    private AppConfig GetDefaultConfig()
    {
        return new AppConfig
        {
            Server = new ServerConfig
            {
                Host = "0.0.0.0",
                Port = 5000,
                TimeoutSeconds = 30
            },
            Security = new SecurityConfig
            {
                SecretToken = "",
                SignatureHeader = "X-Hook-Signature",
                EnableSignatureValidation = true
            },
            Hooks = new Dictionary<string, HookConfig>
            {
                ["default"] = new HookConfig
                {
                    Enable = true,
                    TimeoutSeconds = 30,
                    Handlers = new List<string>(),
                    CustomSettings = new Dictionary<string, string>()
                },
                ["pre-commit"] = new HookConfig
                {
                    Enable = true,
                    TimeoutSeconds = 30,
                    Handlers = new List<string>(),
                    CustomSettings = new Dictionary<string, string>()
                },
                ["post-commit"] = new HookConfig
                {
                    Enable = true,
                    TimeoutSeconds = 30,
                    Handlers = new List<string>(),
                    CustomSettings = new Dictionary<string, string>()
                },
                ["pre-receive"] = new HookConfig
                {
                    Enable = true,
                    TimeoutSeconds = 30,
                    Handlers = new List<string>(),
                    CustomSettings = new Dictionary<string, string>()
                },
                ["post-receive"] = new HookConfig
                {
                    Enable = true,
                    TimeoutSeconds = 30,
                    Handlers = new List<string>(),
                    CustomSettings = new Dictionary<string, string>()
                },
                ["update"] = new HookConfig
                {
                    Enable = true,
                    TimeoutSeconds = 30,
                    Handlers = new List<string>(),
                    CustomSettings = new Dictionary<string, string>()
                }
            },
            Logging = new LoggingConfig
            {
                Level = "Information",
                Format = "json",
                OutputPath = "logs/hooks-.log"
            }
        };
    }
}
