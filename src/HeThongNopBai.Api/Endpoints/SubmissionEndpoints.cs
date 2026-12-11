using System.Text.Json;
using HeThongNopBai.Contracts;
using HeThongNopBai.Api.Contracts;
using HeThongNopBai.Api.Data;
using HeThongNopBai.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongNopBai.Api.Endpoints;

public static class SubmissionEndpoints
{
    private static readonly JsonSerializerOptions MessageJsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapSubmissionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
            "/assignments/{id:int}/submissions",
            async Task<IResult> (
                int id,
                CreateSubmissionRequest request,
                AppDbContext dbContext,
                CancellationToken cancellationToken) =>
            {
                var validationErrors = Validate(request);
                if (validationErrors.Count > 0)
                {
                    return Results.ValidationProblem(validationErrors);
                }

                var assignment = await dbContext.Assignments
                    .SingleOrDefaultAsync(
                        item => item.Id == id && item.IsActive,
                        cancellationToken);

                if (assignment is null)
                {
                    return Results.NotFound(new { error = "Không tìm thấy bài tập đang mở." });
                }

                var studentCode = request.StudentCode!.Trim();
                var repositoryUrl = request.RepositoryUrl!.Trim();
                var student = await dbContext.Students
                    .SingleOrDefaultAsync(item => item.StudentCode == studentCode, cancellationToken);

                if (student is null)
                {
                    student = new Student { StudentCode = studentCode };
                    dbContext.Students.Add(student);
                }

                await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

                var submission = new Submission
                {
                    Id = Guid.NewGuid(),
                    AssignmentId = assignment.Id,
                    Student = student,
                    RepositoryUrl = repositoryUrl,
                    SubmittedAtUtc = DateTime.UtcNow,
                    Status = SubmissionStatus.Submitted
                };
                var gradingRequest = new GradingRequestedMessage(
                    submission.Id,
                    assignment.Id,
                    studentCode,
                    repositoryUrl,
                    submission.SubmittedAtUtc);
                var outboxMessage = new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    SubmissionId = submission.Id,
                    Type = nameof(GradingRequestedMessage),
                    Payload = JsonSerializer.Serialize(gradingRequest, MessageJsonOptions),
                    CreatedAtUtc = DateTime.UtcNow
                };

                dbContext.Submissions.Add(submission);
                dbContext.OutboxMessages.Add(outboxMessage);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return Results.Accepted(
                    value: new SubmissionAcceptedResponse(submission.Id, SubmissionStatus.Submitted, "Pending"));
            });

        return endpoints;
    }

    private static Dictionary<string, string[]> Validate(CreateSubmissionRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var studentCode = request.StudentCode?.Trim();
        var repositoryUrl = request.RepositoryUrl?.Trim();

        if (string.IsNullOrWhiteSpace(studentCode) || studentCode.Length > 50)
        {
            errors[nameof(request.StudentCode)] =
                ["Mã sinh viên là bắt buộc và không được vượt quá 50 ký tự."];
        }

        if (string.IsNullOrWhiteSpace(repositoryUrl)
            || repositoryUrl.Length > 2048
            || !Uri.TryCreate(repositoryUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.UserInfo))
        {
            errors[nameof(request.RepositoryUrl)] =
                ["Đường dẫn bài nộp phải là URL HTTP hoặc HTTPS hợp lệ, không chứa thông tin đăng nhập."];
        }

        return errors;
    }
}
