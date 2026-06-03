namespace WordFlow.Models;

public sealed class AiProviderPreset
{
    public AiProviderPreset(string id, string displayName, string baseUrl, string model)
    {
        Id = id;
        DisplayName = displayName;
        BaseUrl = baseUrl;
        Model = model;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string BaseUrl { get; }
    public string Model { get; }

    public override string ToString() => DisplayName;
}
