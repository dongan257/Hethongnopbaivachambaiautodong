namespace HeThongNopBai.Api.Contracts;

public sealed record GradingRequestedMessage(
    Guid SubmissionId,
    int AssignmentId,
    string StudentCode,
    string RepositoryUrl,
    DateTime SubmittedAtUtc);
