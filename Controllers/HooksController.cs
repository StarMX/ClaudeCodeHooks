using Microsoft.AspNetCore.Mvc;
using ClaudeCodeHooks.Models;
using ClaudeCodeHooks.Services;

namespace ClaudeCodeHooks.Controllers;

/// <summary>
/// Hooks 控制器
/// 提供 CLAUDE Code Hook 事件的 HTTP API 端点
/// </summary>
[ApiController]
[Route("api/hooks")]
[Produces("application/json")]
public class HooksController : ControllerBase
{
    private readonly IHookProcessor _hookProcessor;
    private readonly IConfigManager _configManager;
    private readonly ILogger<HooksController> _logger;

    public HooksController(
        IHookProcessor hookProcessor,
        IConfigManager configManager,
        ILogger<HooksController> logger)
    {
        _hookProcessor = hookProcessor;
        _configManager = configManager;
        _logger = logger;
    }

    #region 会话生命周期事件

    /// <summary>
    /// SessionStart Hook
    /// 当会话开始、恢复或上下文压缩时触发
    /// </summary>
    [HttpPost("SessionStart")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SessionStart([FromBody] HookRequest request)
    {
        request.EventType = "SessionStart";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// Stop Hook
    /// 当 Claude 完成响应时触发（可以阻止）
    /// </summary>
    [HttpPost("Stop")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Stop([FromBody] HookRequest request)
    {
        request.EventType = "Stop";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// StopFailure Hook
    /// 当轮次因 API 错误结束时触发
    /// </summary>
    [HttpPost("StopFailure")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> StopFailure([FromBody] HookRequest request)
    {
        request.EventType = "StopFailure";
        return await ProcessHookAsync(request);
    }

    #endregion

    #region 用户交互事件

    /// <summary>
    /// UserPromptSubmit Hook
    /// 当用户提交提示时触发（可以阻止）
    /// </summary>
    [HttpPost("UserPromptSubmit")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UserPromptSubmit([FromBody] HookRequest request)
    {
        request.EventType = "UserPromptSubmit";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// PermissionRequest Hook
    /// 当权限对话框出现时触发（可以阻止）
    /// </summary>
    [HttpPost("PermissionRequest")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PermissionRequest([FromBody] HookRequest request)
    {
        request.EventType = "PermissionRequest";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// PermissionDenied Hook
    /// 当工具被自动模式分类器拒绝时触发
    /// </summary>
    [HttpPost("PermissionDenied")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PermissionDenied([FromBody] HookRequest request)
    {
        request.EventType = "PermissionDenied";
        return await ProcessHookAsync(request);
    }

    #endregion

    #region 工具执行事件

    /// <summary>
    /// PreToolUse Hook
    /// 在工具执行前触发（可以阻止）
    /// </summary>
    [HttpPost("PreToolUse")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PreToolUse([FromBody] HookRequest request)
    {
        request.EventType = "PreToolUse";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// PostToolUse Hook
    /// 在工具执行成功后触发
    /// </summary>
    [HttpPost("PostToolUse")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PostToolUse([FromBody] HookRequest request)
    {
        request.EventType = "PostToolUse";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// PostToolUseFailure Hook
    /// 在工具执行失败后触发
    /// </summary>
    [HttpPost("PostToolUseFailure")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PostToolUseFailure([FromBody] HookRequest request)
    {
        request.EventType = "PostToolUseFailure";
        return await ProcessHookAsync(request);
    }

    #endregion

    #region 通知和上下文事件

    /// <summary>
    /// Notification Hook
    /// 当 Claude 发送通知时触发
    /// </summary>
    [HttpPost("Notification")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Notification([FromBody] HookRequest request)
    {
        request.EventType = "Notification";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// InstructionsLoaded Hook
    /// 当 CLAUDE.md 或 memory 文件加载时触发
    /// </summary>
    [HttpPost("InstructionsLoaded")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> InstructionsLoaded([FromBody] HookRequest request)
    {
        request.EventType = "InstructionsLoaded";
        return await ProcessHookAsync(request);
    }

    #endregion

    #region 子代理和团队协作事件

    /// <summary>
    /// SubagentStart Hook
    /// 当子代理启动时触发
    /// </summary>
    [HttpPost("SubagentStart")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SubagentStart([FromBody] HookRequest request)
    {
        request.EventType = "SubagentStart";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// SubagentStop Hook
    /// 当子代理停止时触发（可以阻止）
    /// </summary>
    [HttpPost("SubagentStop")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SubagentStop([FromBody] HookRequest request)
    {
        request.EventType = "SubagentStop";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// TeammateIdle Hook
    /// 当代理团队成员空闲时触发
    /// </summary>
    [HttpPost("TeammateIdle")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> TeammateIdle([FromBody] HookRequest request)
    {
        request.EventType = "TeammateIdle";
        return await ProcessHookAsync(request);
    }

    #endregion

    #region Git Hook 事件 (保持兼容)

    /// <summary>
    /// Pre-Commit Hook
    /// 在提交前触发
    /// </summary>
    [HttpPost("pre-commit")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PreCommit([FromBody] HookRequest request)
    {
        request.EventType = "pre-commit";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// Post-Commit Hook
    /// 在提交后触发
    /// </summary>
    [HttpPost("post-commit")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PostCommit([FromBody] HookRequest request)
    {
        request.EventType = "post-commit";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// Pre-Receive Hook
    /// 在接收前触发
    /// </summary>
    [HttpPost("pre-receive")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PreReceive([FromBody] HookRequest request)
    {
        request.EventType = "pre-receive";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// Post-Receive Hook
    /// 在接收后触发
    /// </summary>
    [HttpPost("post-receive")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PostReceive([FromBody] HookRequest request)
    {
        request.EventType = "post-receive";
        return await ProcessHookAsync(request);
    }

    /// <summary>
    /// Update Hook
    /// 当引用更新时触发
    /// </summary>
    [HttpPost("update")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update([FromBody] HookRequest request)
    {
        request.EventType = "update";
        return await ProcessHookAsync(request);
    }

    #endregion

    #region 配置管理

    /// <summary>
    /// 获取当前 Hook 配置
    /// </summary>
    /// <returns>所有 Hook 配置</returns>
    [HttpGet("~/api/config")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetConfig()
    {
        try
        {
            var config = _configManager.GetConfig();
            return Ok(new
            {
                success = true,
                data = config,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取配置失败");
            return StatusCode(500, new HookResponse
            {
                Success = false,
                Status = "error",
                Message = $"获取配置失败: {ex.Message}"
            });
        }
    }

    /// <summary>
    /// 更新 Hook 配置
    /// </summary>
    /// <param name="hookType">Hook 类型</param>
    /// <param name="config">新的 Hook 配置</param>
    /// <returns>更新结果</returns>
    [HttpPut("~/api/config/{hookType}")]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HookResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateConfig(string hookType, [FromBody] HookConfig config)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(hookType))
            {
                return BadRequest(new HookResponse
                {
                    Success = false,
                    Status = "error",
                    Message = "Hook 类型不能为空"
                });
            }

            await _configManager.UpdateHookConfigAsync(hookType, config);
            
            return Ok(new HookResponse
            {
                Success = true,
                Status = "approved",
                Message = $"Hook 配置 '{hookType}' 已更新"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更新配置失败: {HookType}", hookType);
            return StatusCode(500, new HookResponse
            {
                Success = false,
                Status = "error",
                Message = $"更新配置失败: {ex.Message}"
            });
        }
    }

    #endregion

    #region 私有方法

    /// <summary>
    /// 处理 Hook 请求的通用方法
    /// </summary>
    /// <param name="request">Hook 请求对象</param>
    /// <returns>HTTP 响应</returns>
    private async Task<IActionResult> ProcessHookAsync(HookRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.EventType))
            {
                return BadRequest(new HookResponse
                {
                    Success = false,
                    Status = "error",
                    Message = "EventType 不能为空"
                });
            }

            _logger.LogInformation(
                "收到 Hook 请求: {EventType}, RequestId: {RequestId}",
                request.EventType,
                request.RequestId);

            var response = await _hookProcessor.ProcessAsync(request, HttpContext.RequestAborted);

            if (response.Success)
            {
                return Ok(response);
            }

            return StatusCode(400, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理 Hook 请求失败: {EventType}", request.EventType);
            return StatusCode(500, new HookResponse
            {
                Success = false,
                Status = "error",
                Message = $"处理失败: {ex.Message}",
                ProcessedAt = DateTime.UtcNow,
                ExecutionTime = 0
            });
        }
    }

    #endregion
}
