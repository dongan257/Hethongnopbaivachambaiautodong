using HeThongNopBai.Api.Models;

namespace HeThongNopBai.Api.Contracts;

public sealed record SubmissionAcceptedResponse(
    Guid SubmissionId,
    SubmissionStatus Status,
    string QueueStatus);
