using ClaudeCodeHooks.Models;

namespace ClaudeCodeHooks.Handlers;

/// <summary>
/// InstructionsLoaded Hook 处理器
/// 当 CLAUDE.md 或 memory 文件加载时触发
/// </summary>
public class InstructionsLoadedHandler : BaseHookHandler
{
    public override string HookType => "InstructionsLoaded";
    public override string Description => "指令加载处理器";

    public InstructionsLoadedHandler(ILogger<InstructionsLoadedHandler> logger) : base(logger)
    {
    }

    public override async Task<HookResponse> HandleAsync(HookRequest request, CancellationToken cancellationToken = default)
    {
        Logger.LogInformation("指令加载: {RequestId}", request.RequestId);

        var suggestions = new List<string>();

        if (request.Metadata != null)
        {
            if (request.Metadata.ContainsKey("files"))
            {
                var filesValue = request.Metadata["files"];
                if (filesValue is IEnumerable<object> files)
                {
                    var fileCount = files.Count();
                    suggestions.Add($"加载了 {fileCount} 个指令文件");
                    Logger.LogInformation("加载指令文件数量: {Count}", fileCount);

                    foreach (var file in files.Take(5))
                    {
                        Logger.LogDebug("指令文件: {File}", file);
                    }

                    if (fileCount > 5)
                    {
                        suggestions.Add($"... 还有 {fileCount - 5} 个文件");
                    }
                }
            }

            if (request.Metadata.ContainsKey("source"))
            {
                var source = request.Metadata["source"]?.ToString() ?? "";
                suggestions.Add($"来源: {source}");
            }
        }

        await Task.Delay(10, cancellationToken);

        return Success("指令加载完成", new Dictionary<string, object>
        {
            { "requestId", request.RequestId ?? Guid.NewGuid().ToString() },
            { "suggestions", suggestions }
        });
    }
}
