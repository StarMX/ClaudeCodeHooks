using System.Security.Cryptography;
using System.Text;
using ClaudeCodeHooks.Services;

namespace ClaudeCodeHooks.Middleware;

/// <summary>
/// 签名验证中间件，用于验证 HTTP Hook 请求的签名或静态令牌
/// </summary>
public class SignatureValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfigManager _configManager;
    private readonly ILogger<SignatureValidationMiddleware> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="next">请求委托，用于调用管道中的下一个中间件</param>
    /// <param name="configManager">配置管理器实例，用于获取签名验证配置</param>
    /// <param name="logger">日志记录器实例</param>
    public SignatureValidationMiddleware(
        RequestDelegate next,
        IConfigManager configManager,
        ILogger<SignatureValidationMiddleware> logger)
    {
        _next = next;
        _configManager = configManager;
        _logger = logger;
    }

    /// <summary>
    /// 中间件执行方法，处理请求的签名验证
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>异步任务</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsProtectedPath(context.Request.Path))
        {
            await _next(context);
            return;
        }

        // 检查是否需要验证签名
        if (!_configManager.GetEnableSignatureValidation())
        {
            _logger.LogDebug("签名验证已禁用，跳过验证");
            await _next(context);
            return;
        }

        // 获取配置的签名头名称
        var signatureHeader = _configManager.GetSignatureHeader();

        // 记录请求信息
        _logger.LogInformation(
            "开始签名验证: {Method} {Path}, 签名头: {SignatureHeader}",
            context.Request.Method,
            context.Request.Path,
            signatureHeader);

        // 从请求头中获取签名值
        if (!context.Request.Headers.TryGetValue(signatureHeader, out var signatureValue))
        {
            // 安全警告：签名头不存在
            _logger.LogWarning(
                "安全警告: 请求缺少签名头 {SignatureHeader}，路径: {Path}",
                signatureHeader,
                context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized",
                message = "缺少签名验证头"
            });
            return;
        }

        var providedSignature = signatureValue.ToString();

        // 获取配置的密钥令牌
        var secretToken = _configManager.GetSecretToken();
        if (string.IsNullOrEmpty(secretToken))
        {
            _logger.LogError("配置错误: secretToken 为空，无法进行签名验证");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "InternalServerError",
                message = "服务器配置错误"
            });
            return;
        }

        // 读取请求体
        context.Request.EnableBuffering();
        string requestBody;
        using (var reader = new StreamReader(
            context.Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true))
        {
            requestBody = await reader.ReadToEndAsync(context.RequestAborted);
            context.Request.Body.Position = 0;
        }

        // 比较签名，兼容静态令牌和 HMAC-SHA256 十六进制签名
        if (!IsValidSignature(providedSignature, requestBody, secretToken))
        {
            // 安全警告：签名不匹配
            _logger.LogWarning(
                "安全警告: 签名验证失败，路径: {Path}，签名头: {SignatureHeader}",
                context.Request.Path,
                signatureHeader);

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized",
                message = "签名验证失败"
            });
            return;
        }

        // 签名验证成功
        _logger.LogInformation(
            "签名验证成功: {Method} {Path}",
            context.Request.Method,
            context.Request.Path);

        // 重置请求体流位置，以便后续处理可以读取
        context.Request.Body.Position = 0;

        // 调用管道中的下一个中间件
        await _next(context);
    }

    private static bool IsProtectedPath(PathString path)
    {
        return path.StartsWithSegments("/api/hooks", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/api/config", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsValidSignature(string providedSignature, string requestBody, string secretToken)
    {
        if (string.IsNullOrWhiteSpace(providedSignature))
        {
            return false;
        }

        var normalizedProvidedSignature = providedSignature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? providedSignature["sha256=".Length..]
            : providedSignature;

        var computedSignature = ComputeHmacSha256Signature(requestBody, secretToken);
        return FixedTimeEquals(normalizedProvidedSignature.ToLowerInvariant(), computedSignature)
            || FixedTimeEquals(providedSignature, secretToken);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length
            && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    /// <summary>
    /// 计算 HMAC-SHA256 签名
    /// </summary>
    /// <param name="payload">请求体内容</param>
    /// <param name="secretToken">密钥令牌</param>
    /// <returns>十六进制格式的签名字符串</returns>
    private static string ComputeHmacSha256Signature(string payload, string secretToken)
    {
        // 将密钥转换为 UTF-8 字节数组
        var secretKey = Encoding.UTF8.GetBytes(secretToken);

        // 将请求体转换为字节数组
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        // 创建 HMACSHA256 实例
        using var hmac = new HMACSHA256(secretKey);

        // 计算请求体的 HMAC-SHA256 哈希
        var hashBytes = hmac.ComputeHash(payloadBytes);

        // 将哈希转换为十六进制字符串
        var signatureBuilder = new StringBuilder(hashBytes.Length * 2);
        foreach (var b in hashBytes)
        {
            signatureBuilder.Append(b.ToString("x2"));
        }

        return signatureBuilder.ToString();
    }
}

/// <summary>
/// 签名验证中间件的扩展方法，用于注册中间件
/// </summary>
public static class SignatureValidationMiddlewareExtensions
{
    /// <summary>
    /// 将签名验证中间件添加到应用程序管道
    /// </summary>
    /// <param name="builder">应用程序构建器</param>
    /// <returns>应用程序构建器，用于链式调用</returns>
    public static IApplicationBuilder UseSignatureValidation(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SignatureValidationMiddleware>();
    }
}
