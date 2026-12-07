using HeThongNopBai.Api.Data;
using HeThongNopBai.Api.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace HeThongNopBai.Api.Messaging;

public sealed class SubmissionOutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IGradingQueuePublisher queuePublisher,
    IOptions<RabbitMqOptions> options,
    ILogger<SubmissionOutboxPublisher> logger) : BackgroundService
{
    private readonly RabbitMqOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var hasPendingMessages = await PublishPendingMessagesAsync(stoppingToken);
                if (!hasPendingMessages)
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(Math.Max(1, _options.PollIntervalSeconds)),
                        stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Không thể xử lý hàng đợi outbox; sẽ thử lại sau.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> PublishPendingMessagesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var messages = await dbContext.OutboxMessages
            .Where(message => message.PublishedAtUtc == null)
            .OrderBy(message => message.CreatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            return false;
        }

        foreach (var message in messages)
        {
            try
            {
                await queuePublisher.PublishAsync(
                    message.Id.ToString(),
                    message.Payload,
                    cancellationToken);

                message.PublishedAtUtc = DateTime.UtcNow;
                message.AttemptCount++;
                message.LastError = null;
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                message.AttemptCount++;
                message.LastError = exception.GetType().Name;
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogError(
                    exception,
                    "Không thể gửi yêu cầu chấm của submission {SubmissionId} lên RabbitMQ.",
                    message.SubmissionId);

                var delaySeconds = Math.Min(message.AttemptCount, 30);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
                break;
            }
        }

        return true;
    }
}
