using EmailService_API.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EmailService_API.Tests;

public class SolaceMessagePublisherStartupTests
{
    [Fact]
    public async Task StartAsync_WithInvalidConfiguration_FailsStartup()
    {
        var publisher = new SolaceMessagePublisher(
            Options.Create(new SolaceOptions()),
            NullLogger<SolaceMessagePublisher>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => publisher.StartAsync(CancellationToken.None));

        Assert.Contains("tcps://", exception.Message);
        publisher.Dispose();
    }
}
