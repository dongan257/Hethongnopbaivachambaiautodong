namespace HeThongNopBai.Api.Models;

public sealed class Submission
{
    public Guid Id { get; set; }

    public int AssignmentId { get; set; }

    public Assignment Assignment { get; set; } = null!;

    public int StudentId { get; set; }

    public Student Student { get; set; } = null!;

    public required string RepositoryUrl { get; set; }

    public DateTime SubmittedAtUtc { get; set; }

    public SubmissionStatus? Status { get; set; }
}
