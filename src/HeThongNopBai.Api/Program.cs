var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "Hệ thống nộp bài", status = "Đang hoạt động" }));
app.Run();

public partial class Program { }
