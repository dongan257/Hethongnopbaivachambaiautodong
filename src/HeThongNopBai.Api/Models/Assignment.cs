namespace HeThongNopBai.Api.Models;

public sealed class Assignment
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public DateTime DueAtUtc { get; set; }

    public decimal MaxScore { get; set; }

    public bool IsActive { get; set; } = true;
}
