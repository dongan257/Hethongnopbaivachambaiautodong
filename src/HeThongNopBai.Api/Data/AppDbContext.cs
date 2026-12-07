using HeThongNopBai.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongNopBai.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Assignment> Assignments => Set<Assignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assignment>(entity =>
        {
            entity.Property(assignment => assignment.Title).HasMaxLength(200).IsRequired();
            entity.Property(assignment => assignment.Description).HasMaxLength(2000).IsRequired();
            entity.Property(assignment => assignment.MaxScore).HasPrecision(6, 2);
            entity.HasData(
                new Assignment
                {
                    Id = 1,
                    Title = "Bài tập C# cơ bản",
                    Description = "Viết chương trình xử lý danh sách số nguyên.",
                    DueAtUtc = new DateTime(2027, 1, 15, 23, 59, 0, DateTimeKind.Utc),
                    MaxScore = 10,
                    IsActive = true
                },
                new Assignment
                {
                    Id = 2,
                    Title = "Xây dựng API quản lý sách",
                    Description = "Tạo các API cơ bản để quản lý thông tin sách.",
                    DueAtUtc = new DateTime(2027, 1, 22, 23, 59, 0, DateTimeKind.Utc),
                    MaxScore = 10,
                    IsActive = true
                });
        });
    }
}
