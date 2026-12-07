using HeThongNopBai.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongNopBai.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Assignment> Assignments => Set<Assignment>();

    public DbSet<Student> Students => Set<Student>();

    public DbSet<Submission> Submissions => Set<Submission>();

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

        modelBuilder.Entity<Student>(entity =>
        {
            entity.Property(student => student.StudentCode).HasMaxLength(50).IsRequired();
            entity.HasIndex(student => student.StudentCode).IsUnique();
        });

        modelBuilder.Entity<Submission>(entity =>
        {
            entity.Property(submission => submission.RepositoryUrl).HasMaxLength(2048).IsRequired();
            entity.Property(submission => submission.Status).HasConversion<string>().HasMaxLength(30);
            entity.HasOne(submission => submission.Assignment)
                .WithMany()
                .HasForeignKey(submission => submission.AssignmentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(submission => submission.Student)
                .WithMany()
                .HasForeignKey(submission => submission.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
