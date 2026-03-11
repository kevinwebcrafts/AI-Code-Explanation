namespace AiExplanationApp.Models;

public class CodeExplanation
{
    public int Id { get; set; }
    public string Language { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string AiResponse { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
