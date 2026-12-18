using System.Text;
using EmailService_API.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SolaceSystems.Solclient.Messaging;
using SolaceSession = SolaceSystems.Solclient.Messaging.ISession;

namespace EmailService_API.Services
{
    public sealed class SolaceMessagePublisher : ISolaceMessagePublisher, IHostedService, IDisposable
    {
        private static readonly TimeSpan connectionRetryDelay = TimeSpan.FromSeconds(3);
        private readonly SolaceOptions options;
        private readonly ILogger<SolaceMessagePublisher> logger;
        private readonly object syncRoot = new();
        private IContext? context;
        private SolaceSession? session;
        private bool factoryInitialized;
        private bool sessionConnected;

        public SolaceMessagePublisher(IOptions<SolaceOptions> options, ILogger<SolaceMessagePublisher> logger)
        {
            this.options = options.Value;
            this.logger = logger;
        }

        public void Publish(EnqueueIncomingMessage message)
        {
            var payload = EmailMessagePayloadSerializer.Serialize(message);

            lock (syncRoot)
            {
                EnsureConnected();

                using var solaceMessage = ContextFactory.Instance.CreateMessage();
                solaceMessage.Destination = ContextFactory.Instance.CreateTopic(options.Topic);
                solaceMessage.DeliveryMode = MessageDeliveryMode.Persistent;
                solaceMessage.BinaryAttachment = Encoding.UTF8.GetBytes(payload);

                var result = session!.Send(solaceMessage);
                if (result != ReturnCode.SOLCLIENT_OK)
                {
                    session.Dispose();
                    session = null;
                    sessionConnected = false;
                    throw new InvalidOperationException($"Solace publish failed with return code {result}.");
                }
            }
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateOptions();

            while (true)
            {
                try
                {
                    lock (syncRoot)
                    {
                        EnsureConnected();
                    }

                    return;
                }
                catch (Exception ex) when (ex is OperationErrorException or SolaceConnectionException)
                {
                    logger.LogWarning(
                        ex,
                        "Solace connection attempt failed. Retrying in {RetryDelay}.",
                        connectionRetryDelay);
                }

                await Task.Delay(connectionRetryDelay, cancellationToken);
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        private void EnsureConnected()
        {
            ValidateOptions();

            if (sessionConnected)
            {
                return;
            }

            if (!factoryInitialized)
            {
                ContextFactory.Instance.Init(new ContextFactoryProperties
                {
                    SolClientLogLevel = SolLogLevel.Warning
                });
                factoryInitialized = true;
            }

            context ??= ContextFactory.Instance.CreateContext(new ContextProperties(), null);
            session?.Dispose();
            session = context.CreateSession(new SessionProperties
            {
                Host = options.Host,
                VPNName = options.VPNName,
                UserName = options.Username,
                Password = options.Password,
                ConnectRetries = 0,
                ReconnectRetries = -1,
                SSLValidateCertificate = true,
                SSLTrustStoreDir = options.TrustStoreDirectory
            }, null, OnSessionEvent);

            ReturnCode result;
            try
            {
                result = session.Connect();
            }
            catch
            {
                session.Dispose();
                session = null;
                throw;
            }

            if (result != ReturnCode.SOLCLIENT_OK)
            {
                session.Dispose();
                session = null;
                throw new SolaceConnectionException(result);
            }

            sessionConnected = true;
            logger.LogInformation("Connected to Solace broker.");
        }

        private void OnSessionEvent(object? sender, SessionEventArgs e)
        {
            switch (e.Event)
            {
                case SessionEvent.UpNotice:
                    logger.LogInformation("Solace session up.");
                    break;
                case SessionEvent.ConnectFailedError:
                    logger.LogWarning("Solace connect failed: {Info} (code {Code})", e.Info, e.ResponseCode);
                    break;
                case SessionEvent.DownError:
                    logger.LogError("Solace session down: {Info} (code {Code})", e.Info, e.ResponseCode);
                    break;
                case SessionEvent.Reconnecting:
                    logger.LogWarning("Solace reconnecting. {Info}", e.Info);
                    break;
                case SessionEvent.Reconnected:
                    logger.LogInformation("Solace session reconnected.");
                    break;
                default:
                    logger.LogDebug("Solace session event {Event}: {Info}", e.Event, e.Info);
                    break;
            }
        }

        private sealed class SolaceConnectionException(ReturnCode returnCode)
            : Exception($"Unable to connect to Solace; return code {returnCode}.")
        {
        }

        private void ValidateOptions()
        {
            if (string.IsNullOrWhiteSpace(options.Host) ||
                !options.Host.StartsWith("tcps://", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Solace:Host must be configured as a tcps:// URL.");
            }

            if (string.IsNullOrWhiteSpace(options.VPNName) ||
                string.IsNullOrWhiteSpace(options.Username) ||
                string.IsNullOrWhiteSpace(options.Topic))
            {
                throw new InvalidOperationException("Solace VPNName, Username, and Topic must be configured.");
            }

            if (string.IsNullOrWhiteSpace(options.TrustStoreDirectory) ||
                !Directory.Exists(options.TrustStoreDirectory))
            {
                throw new InvalidOperationException("Solace:TrustStoreDirectory must point to a directory containing trusted certificates.");
            }
        }

        public void Dispose()
        {
            lock (syncRoot)
            {
                session?.Dispose();
                session = null;
                sessionConnected = false;
                context?.Dispose();
                context = null;
                if (factoryInitialized)
                {
                    ContextFactory.Instance.Cleanup();
                    factoryInitialized = false;
                }
            }
        }
    }
}
