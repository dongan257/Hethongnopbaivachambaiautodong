using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HeThongNopBai.Api.Data;
using HeThongNopBai.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HeThongNopBai.Api.Tests;

public sealed class AssignmentApiTests
{
    [Fact]
    public async Task GetAssignmentsReturnsSeededAssignments()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/assignments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, document.RootElement.GetArrayLength());
        Assert.Equal("Bài tập C# cơ bản", document.RootElement[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task SubmitPersistsStudentAndSubmission()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/assignments/1/submissions",
            new
            {
                studentCode = " SV001 ",
                repositoryUrl = "https://github.com/example/student-assignment"
            });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var submissionId = document.RootElement.GetProperty("submissionId").GetGuid();
        Assert.Equal("Submitted", document.RootElement.GetProperty("status").GetString());
        Assert.Equal("Pending", document.RootElement.GetProperty("queueStatus").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var submission = await dbContext.Submissions.SingleAsync();
        var student = await dbContext.Students.SingleAsync();
        var outboxMessage = await dbContext.OutboxMessages.SingleAsync();

        Assert.Equal(submissionId, submission.Id);
        Assert.Equal(SubmissionStatus.Submitted, submission.Status);
        Assert.Equal("SV001", student.StudentCode);
        Assert.Equal(submission.Id, outboxMessage.SubmissionId);
        Assert.Null(outboxMessage.PublishedAtUtc);

        using var messagePayload = JsonDocument.Parse(outboxMessage.Payload);
        Assert.Equal(
            submissionId,
            messagePayload.RootElement.GetProperty("submissionId").GetGuid());
        Assert.Equal("https://github.com/example/student-assignment", submission.RepositoryUrl);
    }

    [Fact]
    public async Task SubmitRejectsNonHttpRepositoryUrls()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/assignments/1/submissions",
            new
            {
                studentCode = "SV001",
                repositoryUrl = "file:///C:/student-work"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await dbContext.Submissions.ToListAsync());
        Assert.Empty(await dbContext.OutboxMessages.ToListAsync());
    }

    [Fact]
    public async Task SubmitReturnsNotFoundForUnknownAssignment()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/assignments/999/submissions",
            new
            {
                studentCode = "SV001",
                repositoryUrl = "https://github.com/example/student-assignment"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
