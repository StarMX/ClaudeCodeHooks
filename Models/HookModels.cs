using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ClaudeCodeHooks.Models
{
    /// <summary>
    /// Hook 请求模型，表示从 Git 仓库或 CLAUDE Code 接收到的 Hook 事件请求
    /// </summary>
    public class HookRequest
    {
        /// <summary>
        /// 请求唯一标识符
        /// </summary>
        [JsonPropertyName("requestId")]
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// 会话 ID（用于会话生命周期事件）
        /// </summary>
        [JsonPropertyName("sessionId")]
        public string SessionId { get; set; } = string.Empty;

        /// <summary>
        /// Hook 类型，如 SessionStart, PreToolUse, post-commit 等
        /// </summary>
        [JsonPropertyName("eventType")]
        public string EventType { get; set; } = string.Empty;

        /// <summary>
        /// Hook 操作类型（用于内部处理）
        /// </summary>
        [JsonPropertyName("action")]
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// 工具名称（用于工具执行事件）
        /// </summary>
        [JsonPropertyName("toolName")]
        public string ToolName { get; set; } = string.Empty;

        /// <summary>
        /// 用户提示内容（用于 UserPromptSubmit 事件）
        /// </summary>
        [JsonPropertyName("userPrompt")]
        public string UserPrompt { get; set; } = string.Empty;

        /// <summary>
        /// 事件发生的时间戳
        /// </summary>
        [Required(ErrorMessage = "Timestamp 是必需字段")]
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// 仓库信息
        /// </summary>
        [JsonPropertyName("repository")]
        public RepositoryInfo? Repository { get; set; }

        /// <summary>
        /// Hook 负载数据，包含具体的 Hook 类型相关数据
        /// </summary>
        [JsonPropertyName("payload")]
        public Dictionary<string, object>? Payload { get; set; }

        /// <summary>
        /// 可选的元数据信息，用于传递额外的上下文信息
        /// </summary>
        [JsonPropertyName("metadata")]
        public Dictionary<string, object>? Metadata { get; set; }

        /// <summary>
        /// 提交通知列表，用于传递提交相关信息
        /// </summary>
        [JsonPropertyName("commits")]
        public List<CommitInfo>? Commits { get; set; }

        /// <summary>
        /// Git 引用，如 refs/heads/main
        /// </summary>
        [JsonPropertyName("ref")]
        public string Ref { get; set; } = string.Empty;

        /// <summary>
        /// 变更前的 Git SHA
        /// </summary>
        [JsonPropertyName("before")]
        public string Before { get; set; } = string.Empty;

        /// <summary>
        /// 变更后的 Git SHA
        /// </summary>
        [JsonPropertyName("after")]
        public string After { get; set; } = string.Empty;

        /// <summary>
        /// 触发 Hook 的用户信息
        /// </summary>
        [JsonPropertyName("sender")]
        public UserInfo? Sender { get; set; }
    }

    /// <summary>
    /// Hook 响应模型，表示处理 Hook 事件后的响应结果
    /// </summary>
    public class HookResponse
    {
        /// <summary>
        /// 操作是否成功
        /// </summary>
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>
        /// 响应状态：approved（批准）、rejected（拒绝）、warning（警告）
        /// </summary>
        [Required(ErrorMessage = "Status 是必需字段")]
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// 响应消息，描述处理结果或拒绝原因
        /// </summary>
        [Required(ErrorMessage = "Message 是必需字段")]
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// 响应数据，包含额外的信息
        /// </summary>
        [JsonPropertyName("data")]
        public Dictionary<string, object>? Data { get; set; }

        /// <summary>
        /// 建议列表，提供改进建议或替代方案
        /// </summary>
        [JsonPropertyName("suggestions")]
        public List<string>? Suggestions { get; set; }

        /// <summary>
        /// 处理完成时间
        /// </summary>
        [Required(ErrorMessage = "ProcessedAt 是必需字段")]
        [JsonPropertyName("processedAt")]
        public DateTime ProcessedAt { get; set; }

        /// <summary>
        /// 时间戳（兼容旧版本）
        /// </summary>
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// 执行耗时（毫秒）
        /// </summary>
        [JsonPropertyName("executionTime")]
        public long ExecutionTime { get; set; }

        /// <summary>
        /// 各处理器执行结果列表
        /// </summary>
        [JsonPropertyName("handlersResults")]
        public List<HandlerResult>? HandlersResults { get; set; }
    }

    /// <summary>
    /// 仓库信息模型，包含仓库的基本信息
    /// </summary>
    public class RepositoryInfo
    {
        /// <summary>
        /// 仓库名称
        /// </summary>
        [Required(ErrorMessage = "Name 是必需字段")]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 仓库 URL 地址
        /// </summary>
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// 当前分支名称
        /// </summary>
        [JsonPropertyName("branch")]
        public string Branch { get; set; } = string.Empty;
    }

    /// <summary>
    /// 提交信息模型，包含单个提交的详细信息
    /// </summary>
    public class CommitInfo
    {
        /// <summary>
        /// 提交的 SHA 标识符
        /// </summary>
        [Required(ErrorMessage = "Id 是必需字段")]
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// 提交消息描述
        /// </summary>
        [Required(ErrorMessage = "Message 是必需字段")]
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// 提交作者信息
        /// </summary>
        [Required(ErrorMessage = "Author 是必需字段")]
        [JsonPropertyName("author")]
        public string Author { get; set; } = string.Empty;

        /// <summary>
        /// 提交时间戳
        /// </summary>
        [Required(ErrorMessage = "Timestamp 是必需字段")]
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }
    }

    /// <summary>
    /// 用户信息模型，包含用户的基本信息
    /// </summary>
    public class UserInfo
    {
        /// <summary>
        /// 用户名
        /// </summary>
        [Required(ErrorMessage = "Username 是必需字段")]
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// 用户邮箱
        /// </summary>
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// 处理器结果模型，表示单个处理器的执行结果
    /// </summary>
    public class HandlerResult
    {
        /// <summary>
        /// 处理器名称
        /// </summary>
        [Required(ErrorMessage = "HandlerName 是必需字段")]
        [JsonPropertyName("handlerName")]
        public string HandlerName { get; set; } = string.Empty;

        /// <summary>
        /// 执行是否成功
        /// </summary>
        [Required(ErrorMessage = "Success 是必需字段")]
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>
        /// 执行结果消息或错误信息
        /// </summary>
        [Required(ErrorMessage = "Message 是必需字段")]
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// 执行耗时（毫秒）
        /// </summary>
        [JsonPropertyName("executionTime")]
        public long ExecutionTime { get; set; }
    }
}
