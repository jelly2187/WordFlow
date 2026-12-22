using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class AiClientService(ProtectedSecretService secrets, HttpMessageHandler? handler = null) : IDisposable
{
    private readonly HttpClient _httpClient = new(handler ?? new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(45)
    };

    public void Dispose() => _httpClient.Dispose();

    public static bool TryEndpoint(string? address, out string endpoint)
    {
        endpoint = "";
        if (!Uri.TryCreate(address?.Trim(), UriKind.Absolute, out var uri)
            || !(uri.Scheme == "https" || uri.Scheme == "http" && uri.IsLoopback)
            || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
            return false;
        endpoint = uri.AbsoluteUri.TrimEnd('/');
        if (!endpoint.EndsWith("/chat/completions", StringComparison.Ordinal))
            endpoint += "/chat/completions";
        return true;
    }

    public async Task<string> RunAsync(AiOperation operation, string text, AppSettings settings, CancellationToken cancellationToken)
    {
        if (!TryEndpoint(settings.BaseUrl, out var endpoint))
            throw new InvalidOperationException("请在设置中填写有效的 HTTPS 地址。");
        var key = secrets.Unprotect(settings.KeysByEndpoint.GetValueOrDefault(endpoint) ?? "");
        if (string.IsNullOrWhiteSpace(key) && !new Uri(endpoint).IsLoopback)
            throw new InvalidOperationException("请先在设置中填写当前服务的 API Key。");
        if (string.IsNullOrWhiteSpace(text) || text.Length > 12000)
            throw new InvalidOperationException("原文长度应为 1 至 12000 个字符。");

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        if (key.Length != 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        var payload = new
        {
            model = settings.Model,
            messages = new[]
            {
                new { role = "system", content = BuildSystemPrompt(operation, settings) },
                new { role = "user", content = text }
            }
        };

        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException((int)response.StatusCode switch
            {
                401 or 403 => "服务拒绝访问，请检查 API Key 和模型权限。",
                402 => "服务余额不足，请检查账户。",
                404 => "找不到接口或模型，请检查地址与模型名称。",
                429 => "请求过于频繁或额度不足，请稍后重试。",
                var code => $"服务请求失败（HTTP {code}），请检查服务与模型设置。"
            });
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0 || choices[0].ValueKind != JsonValueKind.Object ||
            !choices[0].TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object ||
            !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(content.GetString()))
            throw new InvalidOperationException("未收到有效文本，请检查模型是否支持 Chat Completions。");
        return content.GetString()!.Trim();
    }

    private static string BuildSystemPrompt(AiOperation operation, AppSettings settings)
    {
        return operation switch
        {
            AiOperation.Translate =>
                $"你是 WordFlow 的翻译助手。请把用户文本翻译成{settings.TargetLanguage}，源语言为{settings.SourceLanguage}。只输出译文。译文要自然、口语化、通俗易懂，符合日常表达习惯，不要逐字硬翻。",
            AiOperation.Explain =>
                $"你是 WordFlow 的解释助手。请用{settings.TargetLanguage}简明解释用户文本。用清楚、短句、少术语的方式说明含义；必要时给一个日常例子。",
            AiOperation.Polish =>
                $"你是 WordFlow 的润色助手。请把用户文本润色为自然、清楚、得体的{settings.TargetLanguage}表达。只输出润色后的文本。",
            _ => "请处理用户文本。"
        };
    }
}
