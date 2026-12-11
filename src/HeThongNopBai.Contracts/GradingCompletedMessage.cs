namespace HeThongNopBai.Contracts;

public sealed record GradingCompletedMessage(
    Guid SubmissionId,
    int AssignmentId,
    decimal Score,
    string Feedback,
    string Grader,
    DateTime GradedAtUtc);
