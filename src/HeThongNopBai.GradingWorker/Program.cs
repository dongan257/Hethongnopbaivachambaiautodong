using HeThongNopBai.GradingWorker.Grading;
using HeThongNopBai.GradingWorker.Messaging;
using HeThongNopBai.GradingWorker.Options;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<SimulatedGrader>();
builder.Services.AddHostedService<RabbitMqGradingWorker>();

var host = builder.Build();
host.Run();
