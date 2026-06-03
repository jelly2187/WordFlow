namespace WordFlow.Models;

public sealed class HistoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public AiOperation Operation { get; set; }
    public string SourceText { get; set; } = "";
    public string ResultText { get; set; } = "";
    public string SourceLanguage { get; set; } = "";
    public string TargetLanguage { get; set; } = "";
    public string Model { get; set; } = "";
}
