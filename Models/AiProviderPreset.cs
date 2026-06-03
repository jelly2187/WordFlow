namespace WordFlow.Models;

public sealed class AiProviderPreset
{
    public AiProviderPreset(string id, string displayName, string baseUrl, IReadOnlyList<string> models)
    {
        Id = id;
        DisplayName = displayName;
        BaseUrl = baseUrl;
        Models = models;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string BaseUrl { get; }
    public IReadOnlyList<string> Models { get; }

    public override string ToString() => DisplayName;
}
