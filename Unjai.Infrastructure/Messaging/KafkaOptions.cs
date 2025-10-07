namespace Unjai.Infrastructure.Messaging;

public class KafkaOptions
{
    public string BootstrapServers { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Acks { get; set; } = "All";
    public bool EnableIdempotence { get; set; } = true;
    public int LingerMs { get; set; } = 10;
    public int BatchSize { get; set; } = 64 * 1024;
    public string CompressionType { get; set; } = "Snappy";
    public int QueueBufferingMaxMessages { get; set; } = 100000;
    public int MaxInFlight { get; set; } = 5;
    public int MessageTimeoutMs { get; set; } = 10000;
}
