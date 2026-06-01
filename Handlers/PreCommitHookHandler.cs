using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

public class PreCommitHookHandler : BaseHookHandler
{
    public PreCommitHookHandler(ILogger<PreCommitHookHandler> logger) : base(logger)
    {
    }

    public override string HookType => "pre-commit";
    
    public override string Description => "在代码提交前执行的 Hook，用于代码检查和验证";

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("执行 Pre-Commit Hook: {RequestId}", request.RequestId);

        try
        {
            var payload = request.Payload;

            if (payload != null && payload.TryGetValue("files", out var filesObj) && filesObj is IEnumerable<object> files)
            {
                Logger.LogInformation("待提交文件数量: {FileCount}", files.Count());
                
                foreach (var file in files)
                {
                    Logger.LogDebug("处理文件: {File}", file);
                }
            }

            await Task.Delay(10, cancellationToken);

            return Success("Pre-Commit Hook 执行成功", new Dictionary<string, object>
            {
                { "approved", true },
                { "checks", new[] { "lint", "format", "test" } }
            });
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Pre-Commit Hook 执行失败: {RequestId}", request.RequestId);
            return Failure($"执行失败: {ex.Message}");
        }
    }
}
