using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WordFlow.Models;

namespace WordFlow.Services;

public sealed class AiClientService
{
    private readonly SettingsService _settingsService;
    private readonly ProtectedSecretService _secretService;
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(45) };

    public AiClientService(SettingsService settingsService, ProtectedSecretService secretService)
    {
        _settingsService = settingsService;
        _secretService = secretService;
    }

    public async Task<string> RunAsync(AiOperation operation, string text, CancellationToken cancellationToken)
    {
        var settings = _settingsService.Current;
        var apiKey = _secretService.Unprotect(settings.ApiKeyProtected);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("请先在设置中填写 API Key。");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("没有可处理的文本。");
        }

        if (text.Length > 12000)
        {
            throw new InvalidOperationException("选中文本过长，请缩短后再试。");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, BuildChatCompletionsUrl(settings.BaseUrl));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            model = settings.Model,
            temperature = operation == AiOperation.Explain ? 0.2 : 0.4,
            messages = new[]
            {
                new { role = "system", content = BuildSystemPrompt(operation, settings) },
                new { role = "user", content = text }
            }
        };

        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"AI 请求失败：{(int)response.StatusCode} {response.ReasonPhrase}\n{TrimForMessage(json)}");
        }

        using var doc = JsonDocument.Parse(json);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return string.IsNullOrWhiteSpace(content) ? "AI 没有返回内容。" : content.Trim();
    }

    private static string BuildChatCompletionsUrl(string baseUrl)
    {
        var normalized = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.openai.com/v1" : baseUrl.Trim().TrimEnd('/');
        return normalized.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? normalized
            : $"{normalized}/chat/completions";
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

    private static string TrimForMessage(string value)
    {
        return value.Length <= 500 ? value : value[..500] + "...";
    }
}
