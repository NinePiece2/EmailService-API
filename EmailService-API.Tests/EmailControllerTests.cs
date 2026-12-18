using EmailService_API.Controllers;
using EmailService_API.Models;
using EmailService_API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EmailService_API.Tests;

public class EmailControllerTests
{
    [Fact]
    public void SendEmail_PublishesMessageAndReturnsOk()
    {
        var publisher = new RecordingPublisher();
        var logger = new RecordingLogger<EmailController>();
        var controller = CreateController(publisher, logger);
        var message = new EnqueueIncomingMessage
        {
            UserName = "mail-user",
            Title = "Hello",
            IdempotencyKey = "request-123"
        };

        var result = controller.SendEmail(message);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Email Queued.", okResult.Value);
        Assert.Same(message, publisher.PublishedMessage);
        Assert.Contains(logger.Messages, log => log.Contains("request-123", StringComparison.Ordinal));
    }

    [Fact]
    public void SendEmail_WithoutIdempotencyKey_LogsSuccessfulPublish()
    {
        var logger = new RecordingLogger<EmailController>();
        var controller = CreateController(new RecordingPublisher(), logger);

        var result = controller.SendEmail(new EnqueueIncomingMessage());

        Assert.IsType<OkObjectResult>(result);
        Assert.Contains("Published email request to Solace.", logger.Messages);
    }

    [Fact]
    public void SendEmail_WhenPublishingFails_ReturnsServerError()
    {
        var publisher = new RecordingPublisher
        {
            ExceptionToThrow = new InvalidOperationException("broker unavailable")
        };
        var controller = CreateController(publisher);

        var result = controller.SendEmail(new EnqueueIncomingMessage());

        var errorResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
        Assert.Equal("Failed to send email.", errorResult.Value);
    }

    [Fact]
    public void StatusCheck_ReturnsOk()
    {
        var controller = CreateController(new RecordingPublisher());

        var result = controller.StatusCheck();

        Assert.IsType<OkResult>(result);
    }

    private static EmailController CreateController(
        ISolaceMessagePublisher publisher,
        ILogger<EmailController>? logger = null) =>
        new(publisher, logger ?? NullLogger<EmailController>.Instance);

    private sealed class RecordingPublisher : ISolaceMessagePublisher
    {
        public EnqueueIncomingMessage? PublishedMessage { get; private set; }
        public Exception? ExceptionToThrow { get; init; }

        public void Publish(EnqueueIncomingMessage message)
        {
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            PublishedMessage = message;
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
