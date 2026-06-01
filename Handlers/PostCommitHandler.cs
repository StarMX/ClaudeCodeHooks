using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// Post-Commit Hook 处理器
/// 在代码提交后执行通知任务
/// </summary>
public class PostCommitHandler : BaseHookHandler
{
    public override string HookType => "post-commit";
    public override string Description => "提交后通知处理器";

    public PostCommitHandler(ILogger<PostCommitHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("处理提交后通知: {Repository}", request.Repository?.Name);

        var suggestions = new List<string>();

        if (request.Commits != null && request.Commits.Any())
        {
            var commitCount = request.Commits.Count;
            suggestions.Add($"本次提交包含 {commitCount} 个提交");

            foreach (var commit in request.Commits.Take(3))
            {
                Logger.LogInformation(
                    "提交信息 - ID: {CommitId}, 作者: {Author}, 消息: {Message}",
                    commit.Id,
                    commit.Author,
                    commit.Message);
            }

            if (commitCount > 3)
            {
                suggestions.Add($"还有 {commitCount - 3} 个提交未显示");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("提交后处理完成", new Dictionary<string, object>
        {
            { "suggestions", suggestions }
        });
    }
}
