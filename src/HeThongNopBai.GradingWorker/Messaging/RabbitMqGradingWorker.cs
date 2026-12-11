using System.Text.Json;
using HeThongNopBai.Contracts;
using HeThongNopBai.GradingWorker.Grading;
using HeThongNopBai.GradingWorker.Options;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace HeThongNopBai.GradingWorker.Messaging;

public sealed class RabbitMqGradingWorker(
    IOptions<RabbitMqOptions> options,
    SimulatedGrader grader,
    ILogger<RabbitMqGradingWorker> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions MessageJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly RabbitMqOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new InvalidOperationException(
                "RabbitMQ chưa được cấu hình mật khẩu qua biến môi trường RabbitMq__Password.");
        }

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            ClientProvidedName = "HeThongNopBai.GradingWorker"
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            stoppingToken);

        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            queue: _options.ResultQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            queue: _options.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
            await ProcessDeliveryAsync(channel, delivery, stoppingToken);

        await channel.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Worker đang nhận yêu cầu từ {QueueName} và gửi kết quả vào {ResultQueueName}.",
            _options.QueueName,
            _options.ResultQueueName);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ProcessDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        var body = delivery.Body.ToArray();
        GradingRequestedMessage request;
        try
        {
            request = JsonSerializer.Deserialize<GradingRequestedMessage>(body, MessageJsonOptions)
                ?? throw new JsonException("Thông điệp yêu cầu chấm không có nội dung.");
            ValidateRequest(request);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            logger.LogError(
                exception,
                "Thông điệp RabbitMQ {MessageId} không hợp lệ; chuyển vào hàng đợi lỗi.",
                delivery.BasicProperties.MessageId);
            try
            {
                await PublishAsync(
                    channel,
                    _options.DeadLetterQueueName,
                    delivery.BasicProperties.MessageId,
                    body,
                    cancellationToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception deadLetterException)
            {
                logger.LogError(
                    deadLetterException,
                    "Không thể chuyển thông điệp {MessageId} vào hàng đợi lỗi; sẽ thử lại.",
                    delivery.BasicProperties.MessageId);
                await channel.BasicNackAsync(
                    delivery.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken);
            }

            return;
        }

        try
        {
            var result = grader.Grade(request);
            var resultBody = JsonSerializer.SerializeToUtf8Bytes(result, MessageJsonOptions);
            await PublishAsync(
                channel,
                _options.ResultQueueName,
                request.SubmissionId.ToString(),
                resultBody,
                cancellationToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);

            logger.LogInformation(
                "Đã chấm mô phỏng submission {SubmissionId} với điểm {Score}.",
                result.SubmissionId,
                result.Score);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Không thể xử lý submission {SubmissionId}; yêu cầu được đưa lại vào hàng đợi.",
                request.SubmissionId);
            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: true,
                cancellationToken);
        }
    }

    private static void ValidateRequest(GradingRequestedMessage request)
    {
        if (request.SubmissionId == Guid.Empty
            || request.AssignmentId <= 0
            || string.IsNullOrWhiteSpace(request.StudentCode)
            || !Uri.TryCreate(request.RepositoryUrl, UriKind.Absolute, out var repositoryUri)
            || (repositoryUri.Scheme != Uri.UriSchemeHttp && repositoryUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidDataException("Thông điệp yêu cầu chấm chứa dữ liệu không hợp lệ.");
        }
    }

    private static async Task PublishAsync(
        IChannel channel,
        string queueName,
        string? messageId,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken)
    {
        var properties = new BasicProperties
        {
            MessageId = messageId,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: queueName,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}
