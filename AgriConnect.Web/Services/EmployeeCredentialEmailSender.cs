using System.Net;
using System.Net.Mail;
using AgriConnect.Web.Models;

namespace AgriConnect.Web.Services;

public interface IEmployeeCredentialEmailSender
{
    bool IsConfigured { get; }

    Task SendInitialCredentialsAsync(
        ApplicationUser user,
        string role,
        string temporaryPassword,
        string loginPath,
        CancellationToken cancellationToken);
}

public sealed class EmployeeCredentialEmailSender(IConfiguration configuration) : IEmployeeCredentialEmailSender
{
    public bool IsConfigured => TryGetSettings(out _);

    public async Task SendInitialCredentialsAsync(
        ApplicationUser user,
        string role,
        string temporaryPassword,
        string loginPath,
        CancellationToken cancellationToken)
    {
        if (!TryGetSettings(out var settings))
        {
            throw new InvalidOperationException("Employee email delivery is not configured.");
        }

        if (!loginPath.StartsWith("/", StringComparison.Ordinal) || loginPath.StartsWith("//", StringComparison.Ordinal))
        {
            throw new ArgumentException("The employee sign-in path must be application-relative.", nameof(loginPath));
        }

        var loginUrl = new Uri(
            new Uri(settings.PublicBaseUrl.TrimEnd('/') + "/", UriKind.Absolute),
            loginPath.TrimStart('/')).AbsoluteUri;
        using var message = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = "Your AgriConnect employee account",
            IsBodyHtml = false,
            Body = $"Hello {user.FullName},\n\n" +
                $"Your AgriConnect {role} account has been created.\n\n" +
                $"Sign-in page: {loginUrl}\n" +
                $"Email: {user.Email}\n" +
                $"Temporary password: {temporaryPassword}\n\n" +
                "After signing in, you will be required to set a new password. " +
                "Do not forward or share this message."
        };
        message.To.Add(new MailAddress(user.Email!));

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(settings.UserName, settings.Password),
            Timeout = 20000
        };

        await client.SendMailAsync(message, cancellationToken);
    }

    private bool TryGetSettings(out EmailSettings settings)
    {
        var section = configuration.GetSection("EmployeeEmail");
        var host = section["Host"];
        var fromAddress = section["FromAddress"];
        var fromName = section["FromName"];
        var publicBaseUrl = section["PublicBaseUrl"];
        var userName = section["UserName"];
        var password = section["Password"];
        var enableSsl = section.GetValue<bool>("EnableSsl");
        var port = section.GetValue<int>("Port");

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(fromAddress) ||
            !Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var publicAddress) ||
            publicAddress.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(publicAddress.UserInfo) ||
            string.IsNullOrWhiteSpace(userName) ||
            string.IsNullOrWhiteSpace(password) ||
            !enableSsl ||
            port is < 1 or > 65535)
        {
            settings = default!;
            return false;
        }

        try
        {
            _ = new MailAddress(fromAddress);
        }
        catch (FormatException)
        {
            settings = default!;
            return false;
        }

        settings = new EmailSettings(host, port, fromAddress, fromName ?? "AgriConnect", publicBaseUrl!, userName, password);
        return true;
    }

    private sealed record EmailSettings(
        string Host,
        int Port,
        string FromAddress,
        string FromName,
        string PublicBaseUrl,
        string UserName,
        string Password);
}
