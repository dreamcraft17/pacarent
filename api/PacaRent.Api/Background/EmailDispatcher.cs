using PacaRent.Infra.Services;

namespace PacaRent.Api.Background;

/// <summary>Drains <see cref="IEmailQueue"/> and sends via <see cref="IEmailService"/>, with a
/// couple of retries. Failures are logged, never surfaced to the request that enqueued.
/// In-memory queue: mails still queued on shutdown are lost — acceptable for notifications/OTP
/// (the user can request a new code); switch to a DB outbox if that ever matters.</summary>
public class EmailDispatcher(IEmailQueue queue, IServiceProvider services, ILogger<EmailDispatcher> logger) : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    await using var scope = services.CreateAsyncScope();
                    var email = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    await email.SendAsync(message.To, message.Subject, message.Body, stoppingToken);
                    break;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex) when (attempt < RetryDelays.Length)
                {
                    logger.LogWarning(ex, "Email send failed (attempt {Attempt}), retrying", attempt + 1);
                    await Task.Delay(RetryDelays[attempt], stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Email to {To} ({Subject}) dropped after retries", message.To, message.Subject);
                    break;
                }
            }
        }
    }
}
