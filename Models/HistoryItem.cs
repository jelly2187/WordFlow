namespace WordFlow.Models;

public sealed class HistoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public AiOperation Operation { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string OperationLabel => Operation switch
    {
        AiOperation.Translate => "翻译",
        AiOperation.Explain => "解释",
        _ => "润色"
    };
    public string SourceText { get; set; } = "";
    public string ResultText { get; set; } = "";
    public string SourceLanguage { get; set; } = "";
    public string TargetLanguage { get; set; } = "";
    public string Model { get; set; } = "";
}
