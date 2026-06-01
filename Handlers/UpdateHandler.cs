using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// Update Hook 处理器
/// 当 Git 引用被更新时执行通知任务
/// </summary>
public class UpdateHandler : BaseHookHandler
{
    public override string HookType => "update";
    public override string Description => "引用更新通知处理器";

    public UpdateHandler(ILogger<UpdateHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation(
            "处理引用更新: {Repository}, Ref: {Ref}, Before: {Before}, After: {After}",
            request.Repository?.Name,
            request.Ref,
            request.Before,
            request.After);

        var suggestions = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.Ref))
        {
            if (request.Ref.Contains("heads"))
            {
                var branch = request.Ref.Replace("refs/heads/", "");
                Logger.LogInformation("分支 {Branch} 已更新", branch);
                suggestions.Add($"分支 {branch} 更新已记录");
            }
            else if (request.Ref.Contains("tags"))
            {
                var tag = request.Ref.Replace("refs/tags/", "");
                Logger.LogInformation("标签 {Tag} 已创建/更新", tag);
                suggestions.Add($"标签 {tag} 更新已记录");
            }
        }

        if (request.Sender != null)
        {
            Logger.LogInformation(
                "更新操作由 {Username} 执行",
                request.Sender.Username);
        }

        await Task.Delay(10, cancellationToken);

        return Success("引用更新处理完成", new Dictionary<string, object>
        {
            { "suggestions", suggestions }
        });
    }
}
