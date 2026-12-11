using HeThongNopBai.Contracts;
using HeThongNopBai.GradingWorker.Grading;

namespace HeThongNopBai.Api.Tests;

public sealed class SimulatedGraderTests
{
    [Fact]
    public void GradeReturnsAStableSimulatedResultForSubmission()
    {
        var submissionId = Guid.NewGuid();
        var request = new GradingRequestedMessage(
            submissionId,
            1,
            "SV001",
            "https://github.com/example/student-assignment",
            DateTime.UtcNow);
        var grader = new SimulatedGrader();

        var firstResult = grader.Grade(request);
        var retryResult = grader.Grade(request);

        Assert.Equal(submissionId, firstResult.SubmissionId);
        Assert.Equal(1, firstResult.AssignmentId);
        Assert.Equal(8m, firstResult.Score);
        Assert.Equal(firstResult.Score, retryResult.Score);
        Assert.Equal(firstResult.Feedback, retryResult.Feedback);
        Assert.Contains("không tải hoặc chạy mã nguồn", firstResult.Feedback);
        Assert.Equal(nameof(SimulatedGrader), firstResult.Grader);
    }
}
