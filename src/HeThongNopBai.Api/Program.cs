using System.Text.Json.Serialization;
using HeThongNopBai.Api.Data;
using HeThongNopBai.Api.Endpoints;
using HeThongNopBai.Api.Messaging;
using HeThongNopBai.Api.Options;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IGradingQueuePublisher, RabbitMqQueuePublisher>();

if (builder.Configuration.GetValue("Outbox:Enabled", true))
{
    builder.Services.AddHostedService<SubmissionOutboxPublisher>();
}

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services, app.Lifetime.ApplicationStopping);

app.MapGet("/", () => Results.Ok(new { service = "Hệ thống nộp bài", status = "Đang hoạt động" }));
app.MapAssignmentEndpoints();
app.MapSubmissionEndpoints();
app.Run();

public partial class Program { }
