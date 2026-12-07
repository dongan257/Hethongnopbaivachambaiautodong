namespace HeThongNopBai.Api.Messaging;

public interface IGradingQueuePublisher
{
    Task PublishAsync(string messageId, string payload, CancellationToken cancellationToken);
}
