using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ClaudeCodeHooks.Models
{
    /// <summary>
    /// 根配置模型，包含应用程序的所有配置项
    /// </summary>
    public class AppConfig
    {
        /// <summary>
        /// 服务器配置
        /// </summary>
        [Required(ErrorMessage = "Server 配置是必需的")]
        [JsonPropertyName("server")]
        public ServerConfig Server { get; set; } = new();

        /// <summary>
        /// 安全配置
        /// </summary>
        [Required(ErrorMessage = "Security 配置是必需的")]
        [JsonPropertyName("security")]
        public SecurityConfig Security { get; set; } = new();

        /// <summary>
        /// Hook 配置字典，键为 Hook 类型
        /// </summary>
        [JsonPropertyName("hooks")]
        public Dictionary<string, HookConfig> Hooks { get; set; } = [];

        /// <summary>
        /// 日志配置
        /// </summary>
        [Required(ErrorMessage = "Logging 配置是必需的")]
        [JsonPropertyName("logging")]
        public LoggingConfig Logging { get; set; } = new();
    }

    /// <summary>
    /// 服务器配置模型，包含 HTTP 服务器的设置
    /// </summary>
    public class ServerConfig
    {
        /// <summary>
        /// 服务器监听地址，默认 "0.0.0.0" 表示监听所有网络接口
        /// </summary>
        [JsonPropertyName("host")]
        public string Host { get; set; } = "0.0.0.0";

        /// <summary>
        /// 服务器监听端口，默认 5000
        /// </summary>
        [Range(1, 65535, ErrorMessage = "Port 必须在 1-65535 范围内")]
        [JsonPropertyName("port")]
        public int Port { get; set; } = 5000;

        /// <summary>
        /// 请求超时时间（秒），默认 30 秒
        /// </summary>
        [Range(1, 300, ErrorMessage = "TimeoutSeconds 必须在 1-300 范围内")]
        [JsonPropertyName("timeoutSeconds")]
        public int TimeoutSeconds { get; set; } = 30;
    }

    /// <summary>
    /// 安全配置模型，包含身份验证和授权相关的设置
    /// </summary>
    public class SecurityConfig
    {
        /// <summary>
        /// 用于验证 Hook 请求的密钥令牌
        /// </summary>
        [Required(ErrorMessage = "SecretToken 是必需的安全配置项")]
        [JsonPropertyName("secretToken")]
        public string SecretToken { get; set; } = string.Empty;

        /// <summary>
        /// 签名验证头名称，默认 "X-Hook-Signature"
        /// </summary>
        [JsonPropertyName("signatureHeader")]
        public string SignatureHeader { get; set; } = "X-Hook-Signature";

        /// <summary>
        /// 是否启用签名验证，默认 true
        /// </summary>
        [JsonPropertyName("enableSignatureValidation")]
        public bool EnableSignatureValidation { get; set; } = true;
    }

    /// <summary>
    /// Hook 配置模型，包含特定 Hook 类型的配置
    /// </summary>
    public class HookConfig
    {
        /// <summary>
        /// 是否启用该 Hook 类型，默认 true
        /// </summary>
        [JsonPropertyName("enable")]
        public bool Enable { get; set; } = true;

        /// <summary>
        /// Hook 执行超时时间（秒），默认 30 秒
        /// </summary>
        [Range(1, 300, ErrorMessage = "TimeoutSeconds 必须在 1-300 范围内")]
        [JsonPropertyName("timeoutSeconds")]
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// 处理器名称列表，用于指定该 Hook 类型要调用的处理器
        /// </summary>
        [JsonPropertyName("handlers")]
        public List<string> Handlers { get; set; } = [];

        /// <summary>
        /// 自定义设置字典，用于传递特定处理器的配置参数
        /// </summary>
        [JsonPropertyName("customSettings")]
        public Dictionary<string, string> CustomSettings { get; set; } = [];
    }

    /// <summary>
    /// 日志配置模型，包含日志记录的设置
    /// </summary>
    public class LoggingConfig
    {
        /// <summary>
        /// 日志级别，可选值：Trace, Debug, Information, Warning, Error, Critical，默认 "Information"
        /// </summary>
        [JsonPropertyName("level")]
        public string Level { get; set; } = "Information";

        /// <summary>
        /// 日志输出格式，可选值：json, text，默认 "json"
        /// </summary>
        [JsonPropertyName("format")]
        public string Format { get; set; } = "json";

        /// <summary>
        /// 日志文件输出路径，默认 "logs/hooks-.log"，支持日期格式替换
        /// </summary>
        [JsonPropertyName("outputPath")]
        public string OutputPath { get; set; } = "logs/hooks-.log";
    }
}
