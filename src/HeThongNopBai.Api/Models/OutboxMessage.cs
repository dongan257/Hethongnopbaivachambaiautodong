namespace HeThongNopBai.Api.Models;

public sealed class OutboxMessage
{
    public Guid Id { get; set; }

    public Guid SubmissionId { get; set; }

    public required string Type { get; set; }

    public required string Payload { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public int AttemptCount { get; set; }

    public string? LastError { get; set; }
}
