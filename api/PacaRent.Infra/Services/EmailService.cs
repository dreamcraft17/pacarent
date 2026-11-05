using System.Net;
using System.Net.Mail;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PacaRent.Core.Options;

namespace PacaRent.Infra.Services;

public record EmailMessage(string To, string Subject, string Body);

public interface IEmailService
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

/// <summary>
/// Request handlers never talk to SMTP directly: they enqueue, and a background
/// dispatcher (PacaRent.Api.Background.EmailDispatcher) sends. A slow or failing SMTP
/// server therefore can't turn an already-committed request into a 500.
/// </summary>
public interface IEmailQueue
{
    bool Enqueue(EmailMessage message);
    ChannelReader<EmailMessage> Reader { get; }
}

public sealed class EmailQueue : IEmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public bool Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);
    public ChannelReader<EmailMessage> Reader => _channel.Reader;
}

public class EmailService(IOptions<SmtpSettings> options, ILogger<EmailService> logger) : IEmailService
{
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var smtp = options.Value;
        if (smtp.UseMock)
        {
            logger.LogInformation("[Email mock] To={To} Subject={Subject} Body={Body}", to, subject, body);
            return;
        }

        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            logger.LogError("Smtp:Host is empty — email to {To} ({Subject}) dropped. Configure Smtp__Host.", to, subject);
            return;
        }

        using var client = new SmtpClient(smtp.Host, smtp.Port)
        {
            EnableSsl = smtp.Port is 465 or 587,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15_000,
        };
        if (!string.IsNullOrWhiteSpace(smtp.User))
        {
            client.Credentials = new NetworkCredential(smtp.User, smtp.Password);
        }

        using var message = new MailMessage(smtp.From, to, subject, body);
        await client.SendMailAsync(message, ct);
    }
}
