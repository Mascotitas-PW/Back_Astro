namespace back.Services.Auth;

public interface IEmailSender
{
    Task EnviarAsync(string destinatario, string asunto, string html, CancellationToken cancellationToken = default);
}
