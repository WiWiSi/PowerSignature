namespace PowerSignature.Infrastructure.RabbitMq;

public sealed class RabbitMqOptions
{
    public string HostName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string QueueName { get; set; } = string.Empty;
    public string AnalysisRequestQueue { get; set; } = string.Empty;
    public string AnalysisResponseQueue { get; set; } = string.Empty;
    public string PatternsUpdateQueue { get; set; } = "patterns.update";
    public int ProcessTimeoutMs { get; set; }
    public int ProcessWindowCount { get; set; } = 100;
}
