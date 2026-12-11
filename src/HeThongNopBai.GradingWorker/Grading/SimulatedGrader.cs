using HeThongNopBai.Contracts;

namespace HeThongNopBai.GradingWorker.Grading;

public sealed class SimulatedGrader
{
    public const decimal SimulatedScore = 8m;

    public GradingCompletedMessage Grade(GradingRequestedMessage request)
    {
        return new GradingCompletedMessage(
            request.SubmissionId,
            request.AssignmentId,
            SimulatedScore,
            "Kết quả chấm mô phỏng: đạt yêu cầu cơ bản. Hệ thống không tải hoặc chạy mã nguồn.",
            nameof(SimulatedGrader),
            DateTime.UtcNow);
    }
}
