namespace HeThongNopBai.Api.Options;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "edu-submit";

    public string Password { get; set; } = string.Empty;

    public string VirtualHost { get; set; } = "/";

    public string QueueName { get; set; } = "grading.submissions";

    public int PollIntervalSeconds { get; set; } = 2;
}
