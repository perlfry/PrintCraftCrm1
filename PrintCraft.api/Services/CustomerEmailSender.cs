using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;

namespace PrintCraft.api.Services;

public sealed class CustomerEmailSender
{
    private readonly IConfiguration configuration;

    public CustomerEmailSender(IConfiguration configuration)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public async Task<bool> SendAsync(string recipient, string subject, string clientName, string branchName, string reference, string details, CancellationToken cancellationToken)
    {
        var host = configuration["EmailSettings:SmtpHost"];
        var senderEmail = configuration["EmailSettings:SenderEmail"];
        var senderName = configuration["EmailSettings:SenderName"];
        var appPassword = configuration["EmailSettings:AppPassword"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(appPassword)) return false;
        if (!int.TryParse(configuration["EmailSettings:SmtpPort"], out var port) || port < 1 || port > 65535) return false;
        if (!bool.TryParse(configuration["EmailSettings:EnableSsl"], out var enableSsl)) return false;

        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(senderEmail.Trim(), string.IsNullOrWhiteSpace(senderName) ? "PrintCraft" : senderName.Trim()),
                Subject = subject,
                Body = BuildHtml(clientName, branchName, reference, details),
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
            mail.To.Add(new MailAddress(recipient.Trim()));
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(details, Encoding.UTF8, "text/plain"));
            using var client = new SmtpClient(host.Trim(), port)
            {
                EnableSsl = enableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(senderEmail.Trim(), appPassword.Replace(" ", string.Empty))
            };
            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(mail, cancellationToken);
            return true;
        }
        catch (SmtpException) { return false; }
        catch (WebException) { return false; }
        catch (IOException) { return false; }
        catch (SocketException) { return false; }
    }

    private static string BuildHtml(string clientName, string branchName, string reference, string details)
    {
        static string Encode(string value) => WebUtility.HtmlEncode(value ?? string.Empty);
        var safeDetails = Encode(details).Replace("\r\n", "<br />").Replace("\n", "<br />");
        var safeBranch = string.IsNullOrWhiteSpace(branchName) ? "PrintCraft CRM" : branchName.Trim();
        return "<html><body style='margin:0;background:#f1f5f9;font-family:Arial,sans-serif;color:#0f172a'><div style='max-width:640px;margin:24px auto;background:#fff;border:1px solid #e2e8f0;border-radius:10px;overflow:hidden'><div style='padding:20px 24px;background:#0f172a;color:#fff;font-size:20px;font-weight:bold'>PrintCraft</div><div style='padding:24px'><p>Hello " + Encode(clientName) + ",</p><p>" + safeDetails + "</p><div style='margin-top:20px;padding:14px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px'><strong>Reference:</strong> " + Encode(reference) + "<br /><strong>Tenant:</strong> PrintCraft CRM<br /><strong>Branch:</strong> " + Encode(safeBranch) + "</div><p style='margin-top:24px;color:#64748b'>Thank you,<br />" + Encode(safeBranch) + "</p></div></div></body></html>";
    }
}
