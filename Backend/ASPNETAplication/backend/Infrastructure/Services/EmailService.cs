using System.Globalization;
using System.Net.Sockets;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Services;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Backend.Infrastructure.Services;

internal sealed class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(EmailSettings settings, ILogger<EmailService> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _logger = logger;
    }

    public async Task SendConfirmationCodeAsync(string email, int code, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        using var message = CreateConfirmationMessage(email, code);

        await using var client = new SmtpClient();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));
        var token = timeoutCts.Token;

        var security = _settings.UseSslOnConnect
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        var stage = "Connect";
        try
        {
            await client.ConnectAsync(_settings.Host, _settings.Port, security, token);
            stage = "Authenticate";
            await client.AuthenticateAsync(_settings.Username, _settings.Password, token);
            stage = "Send";
            await client.SendAsync(new SendRequest(message), token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && timeoutCts.IsCancellationRequested)
        {
            _logger.LogWarning("SMTP operation timed out. Stage: {Stage}", stage);
            throw CreateSendException();
        }
        catch (Exception ex) when (IsExpectedSmtpError(ex))
        {
            ct.ThrowIfCancellationRequested();
            _logger.LogWarning("SMTP operation failed. Stage: {Stage}; Exception: {ExceptionType}; Cause: {CauseType}",
                stage, ex.GetType().FullName, ex.GetBaseException().GetType().FullName);
            throw CreateSendException();
        }
        
        try
        {
            await client.DisconnectAsync(quit: true, cancellationToken: token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && timeoutCts.IsCancellationRequested)
        {
            _logger.LogWarning("SMTP disconnect timed out after sending the message");
        }
        catch (Exception ex) when (IsExpectedSmtpError(ex))
        {
            ct.ThrowIfCancellationRequested();
            _logger.LogWarning("SMTP disconnect failed after sending the message. Exception: {ExceptionType}; Cause: {CauseType}",
                ex.GetType().FullName, ex.GetBaseException().GetType().FullName);
        }
    }

    private static bool IsExpectedSmtpError(Exception ex)
    {
        return ex is SocketException
            || ex is IOException
            || ex is TimeoutException
            || ex is MailKit.Security.AuthenticationException
            || ex is SaslException
            || ex is SslHandshakeException
            || ex is CommandException
            || ex is ProtocolException
            || ex is ServiceNotConnectedException
            || ex is ServiceNotAuthenticatedException
            || ex is NotSupportedException;
    }

    private static RequestException CreateSendException()
    {
        return new RequestException(
            RequestError.ServiceUnavailable,
            "Не удалось отправить код подтверждения. Попробуйте позже",
            title: "Не удалось отправить код подтверждения");
    }

    internal MimeMessage CreateConfirmationMessage(string email, int code)
    {
        var recipient = MailboxAddress.Parse(email);
        var sender = new MailboxAddress(_settings.SenderName, _settings.SenderEmail);
        var message = new MimeMessage();

        message.From.Add(sender);
        message.To.Add(recipient);
        message.Subject = "AC Stats — подтверждение регистрации";
        message.Body = new TextPart("plain")
        {
            Text = $"Здравствуйте!\r\n\r\nВаш код подтверждения регистрации: {code.ToString(CultureInfo.InvariantCulture)}",
        };

        return message;
    }
}