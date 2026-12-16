using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Services
{
    public sealed class EmailNotificationResult
    {
        public bool Delivered { get; private set; }
        public string DeliveryStatus { get; private set; }
        public string Diagnostic { get; private set; }

        internal EmailNotificationResult(bool delivered, string deliveryStatus, string diagnostic)
        {
            Delivered = delivered;
            DeliveryStatus = deliveryStatus;
            Diagnostic = diagnostic;
        }
    }

    public sealed class EmailNotificationService
    {
        private readonly FrontDeskRepository repository;
        private readonly IDictionary<string, string> configuration;

        public EmailNotificationService(FrontDeskRepository repository)
            : this(repository, LoadConfiguration())
        {
        }

        public EmailNotificationService(FrontDeskRepository repository, IDictionary<string, string> configuration)
        {
            this.repository = repository ?? throw new ArgumentNullException("repository");
            this.configuration = configuration ?? throw new ArgumentNullException("configuration");
        }

        public EmailNotificationResult SendCustomerEmail(int printOrderId, string recipientEmail, string subject, string message, string sentBy, int staffUserId, bool recordInLog)
        {
            if (printOrderId <= 0) throw new ArgumentOutOfRangeException("printOrderId");
            if (string.IsNullOrWhiteSpace(recipientEmail)) throw new ArgumentException("A recipient email address is required.", "recipientEmail");
            if (string.IsNullOrWhiteSpace(subject)) throw new ArgumentException("An email subject is required.", "subject");
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("An email message is required.", "message");

            var branchName = repository.GetBranchNameForStaff(staffUserId);
            var result = TrySendAsync(recipientEmail.Trim(), subject.Trim(), BuildHtml("Customer", branchName, "Order #" + printOrderId, message.Trim()), message.Trim()).GetAwaiter().GetResult();
            var delivered = result.Item1;
            var deliveryStatus = delivered ? "Sent via Gmail" : "Offline Queued";
            repository.LogProductionCustomerEmail(printOrderId, recipientEmail, subject, message, deliveryStatus, sentBy, staffUserId, recordInLog);
            return new EmailNotificationResult(delivered, deliveryStatus, result.Item2);
        }

        public async Task<EmailNotificationResult> SendFollowUpEmailAsync(int clientId, string clientName, string branchName, string reference, string recipientEmail, string subject, string details, string sentBy)
        {
            if (clientId <= 0) throw new ArgumentOutOfRangeException("clientId");
            if (string.IsNullOrWhiteSpace(clientName)) throw new ArgumentException("A client name is required.", "clientName");
            if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("A reference is required.", "reference");
            if (string.IsNullOrWhiteSpace(recipientEmail)) throw new ArgumentException("A recipient email address is required.", "recipientEmail");
            if (string.IsNullOrWhiteSpace(subject)) throw new ArgumentException("An email subject is required.", "subject");
            if (string.IsNullOrWhiteSpace(details)) throw new ArgumentException("Email details are required.", "details");

            var body = details.Trim();
            var result = await TrySendAsync(recipientEmail.Trim(), subject.Trim(), BuildHtml(clientName.Trim(), branchName, reference.Trim(), body), body).ConfigureAwait(false);
            var status = result.Item1 ? "Sent via Gmail" : "Offline Queued";
            repository.LogCustomerFollowUpEmail(clientId, reference.Trim(), clientName.Trim(), recipientEmail.Trim(), subject.Trim(), body, status, sentBy);
            return new EmailNotificationResult(result.Item1, status, result.Item2);
        }

        private async Task<Tuple<bool, string>> TrySendAsync(string recipientEmail, string subject, string htmlBody, string textBody)
        {
            var host = GetSetting("EmailSettings:SmtpHost");
            var portValue = GetSetting("EmailSettings:SmtpPort");
            var senderEmail = GetSetting("EmailSettings:SenderEmail");
            var senderName = GetSetting("EmailSettings:SenderName");
            var appPassword = GetSetting("EmailSettings:AppPassword");
            bool enableSsl;
            int port;
            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(appPassword))
                return Tuple.Create(false, "Gmail SMTP settings are incomplete.");
            if (!int.TryParse(portValue, out port) || port < 1 || port > 65535 || !bool.TryParse(GetSetting("EmailSettings:EnableSsl"), out enableSsl))
                return Tuple.Create(false, "Gmail SMTP port or SSL setting is invalid.");

            try
            {
                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(senderEmail.Trim(), string.IsNullOrWhiteSpace(senderName) ? "PrintCraft" : senderName.Trim());
                    mail.To.Add(new MailAddress(recipientEmail));
                    mail.Subject = subject;
                    mail.Body = htmlBody;
                    mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(textBody, null, "text/plain"));
                    mail.IsBodyHtml = true;
                    using (var client = new SmtpClient(host.Trim(), port))
                    {
                        client.EnableSsl = enableSsl;
                        client.Timeout = 10000;
                        client.DeliveryMethod = SmtpDeliveryMethod.Network;
                        client.UseDefaultCredentials = false;
                        client.Credentials = new NetworkCredential(senderEmail.Trim(), appPassword.Replace(" ", string.Empty));
                        await client.SendMailAsync(mail).ConfigureAwait(false);
                    }
                }
                return Tuple.Create(true, string.Empty);
            }
            catch (SmtpException exception) { return Tuple.Create(false, exception.Message); }
            catch (WebException exception) { return Tuple.Create(false, exception.Message); }
            catch (IOException exception) { return Tuple.Create(false, exception.Message); }
            catch (SocketException exception) { return Tuple.Create(false, exception.Message); }
            catch (FormatException exception) { return Tuple.Create(false, exception.Message); }
        }

        private static string BuildHtml(string clientName, string branchName, string reference, string details)
        {
            var safeBranch = string.IsNullOrWhiteSpace(branchName) ? "PrintCraft" : branchName.Trim();
            var safeTenant = TenantContext.CurrentTenantName;
            var safeDetails = WebUtility.HtmlEncode(details).Replace("\r\n", "<br />").Replace("\n", "<br />");
            return "<html><body style='margin:0;background:#f1f5f9;font-family:Arial,sans-serif;color:#0f172a'><div style='max-width:640px;margin:24px auto;background:#fff;border:1px solid #e2e8f0;border-radius:10px;overflow:hidden'><div style='padding:20px 24px;background:#0f172a;color:#fff;font-size:20px;font-weight:bold'>PrintCraft</div><div style='padding:24px'><p>Hello " + WebUtility.HtmlEncode(clientName) + ",</p><p>" + safeDetails + "</p><div style='margin-top:20px;padding:14px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px'><strong>Reference:</strong> " + WebUtility.HtmlEncode(reference) + "<br /><strong>Tenant:</strong> " + WebUtility.HtmlEncode(safeTenant) + "<br /><strong>Branch:</strong> " + WebUtility.HtmlEncode(safeBranch) + "</div><p style='margin-top:24px;color:#64748b'>Thank you,<br />" + WebUtility.HtmlEncode(safeBranch) + "</p></div></div></body></html>";
        }

        private static IDictionary<string, string> LoadConfiguration()
        {
            var settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.Development.json");
            if (!File.Exists(path)) return settings;

            var root = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                .DeserializeObject(File.ReadAllText(path)) as IDictionary<string, object>;
            object emailSettingsValue;
            if (root == null || !root.TryGetValue("EmailSettings", out emailSettingsValue)) return settings;
            var emailSettings = emailSettingsValue as IDictionary<string, object>;
            if (emailSettings == null) return settings;

            foreach (var setting in emailSettings)
                settings["EmailSettings:" + setting.Key] = Convert.ToString(setting.Value, CultureInfo.InvariantCulture);
            return settings;
        }

        private string GetSetting(string key)
        {
            string value;
            return configuration.TryGetValue(key, out value) ? value : null;
        }
    }

    public enum AuthenticationStatus
    {
        Succeeded,
        InvalidCredentials,
        Suspended,
        SubscriptionInactive,
        TenantSelectionRequired
    }

    public sealed class AuthenticationResult
    {
        public AuthenticationStatus Status { get; private set; }
        public System.Data.DataRow User { get; private set; }
        public string Role { get; private set; }

        public AuthenticationResult(AuthenticationStatus status, System.Data.DataRow user, string role)
        {
            Status = status;
            User = user;
            Role = role;
        }
    }

    public sealed class AuthService
    {
        private readonly FrontDeskRepository repository;

        public AuthService(FrontDeskRepository repository)
        {
            this.repository = repository ?? throw new ArgumentNullException("repository");
        }

        public Task<AuthenticationResult> AuthenticateAsync(string usernameOrEmail, string password)
        {
            return Task.Run(() => Authenticate(usernameOrEmail, password));
        }

        private AuthenticationResult Authenticate(string usernameOrEmail, string password)
        {
            string enteredName = (usernameOrEmail ?? string.Empty).Trim();
            if (enteredName.Length == 0 || string.IsNullOrEmpty(password))
                return new AuthenticationResult(AuthenticationStatus.InvalidCredentials, null, null);

            string username = enteredName;
            string requestedTenantId = null;
            int separator = enteredName.IndexOf('\\');
            if (separator > 0)
            {
                requestedTenantId = ParseTenantPrefix(enteredName.Substring(0, separator));
                if (requestedTenantId == null || separator == enteredName.Length - 1)
                    return new AuthenticationResult(AuthenticationStatus.InvalidCredentials, null, null);
                username = enteredName.Substring(separator + 1).Trim();
                if (username.Length == 0)
                    return new AuthenticationResult(AuthenticationStatus.InvalidCredentials, null, null);
                if (requestedTenantId == "TenantB")
                {
                    if (string.Equals(username, "admin", StringComparison.OrdinalIgnoreCase)) username = "admin_b";
                    else if (string.Equals(username, "manager", StringComparison.OrdinalIgnoreCase)) username = "manager_b";
                }
                else if (requestedTenantId == "TenantC")
                {
                    if (string.Equals(username, "admin", StringComparison.OrdinalIgnoreCase)) username = "admin_c";
                    else if (string.Equals(username, "manager", StringComparison.OrdinalIgnoreCase)) username = "manager_c";
                }
            }

            System.Data.DataTable matchedUser = null;
            string matchedTenantId = null;
            if (IsMasterUsername(username))
            {
                if (requestedTenantId != null)
                {
                    TenantContext.SetCurrentTenant(requestedTenantId);
                    repository.LogFailedLogin(username);
                    return new AuthenticationResult(AuthenticationStatus.InvalidCredentials, null, null);
                }
                matchedUser = repository.GetMasterSuperAdmin(username, password);
                if (matchedUser.Rows.Count > 0) matchedTenantId = "Master";
                else
                {
                    TenantContext.SetCurrentTenant("TenantA");
                    repository.LogFailedLogin(username);
                    return new AuthenticationResult(AuthenticationStatus.InvalidCredentials, null, null);
                }
            }

            string unavailableReason = string.Empty;
            bool ambiguous = false;
            if (matchedTenantId == null)
            {
                TenantCandidateInfo[] candidates = requestedTenantId == null
                    ? new[] { TenantCandidate("TenantA"), TenantCandidate("TenantB"), TenantCandidate("TenantC") }
                    : new[] { TenantCandidate(requestedTenantId) };
                foreach (TenantCandidateInfo tenant in candidates)
                {
                    System.Data.DataTable candidate = repository.GetStaffUserForTenant(tenant.Database, tenant.CompanyId, username, password);
                    if (candidate.Rows.Count > 0)
                    {
                        if (matchedTenantId != null)
                        {
                            ambiguous = true;
                            continue;
                        }
                        matchedUser = candidate;
                        matchedTenantId = tenant.Id;
                    }
                    string reason = repository.GetStaffUserUnavailableReasonForTenant(tenant.Database, username, password);
                    if (string.IsNullOrEmpty(unavailableReason) && reason != "invalid") unavailableReason = reason;
                }
            }

            if (ambiguous)
                return new AuthenticationResult(AuthenticationStatus.TenantSelectionRequired, null, null);
            if (matchedTenantId == null || matchedUser == null || matchedUser.Rows.Count == 0)
            {
                TenantContext.SetCurrentTenant("TenantA");
                repository.LogFailedLogin(username);
                AuthenticationStatus status = unavailableReason == "suspended"
                    ? AuthenticationStatus.Suspended
                    : unavailableReason == "subscription"
                        ? AuthenticationStatus.SubscriptionInactive
                        : AuthenticationStatus.InvalidCredentials;
                return new AuthenticationResult(status, null, null);
            }

            System.Data.DataRow user = matchedUser.Rows[0];
            string role = NormalizeRole(Convert.ToString(user["Role"]));
            if (role == null)
                return new AuthenticationResult(AuthenticationStatus.InvalidCredentials, null, null);

            TenantContext.SetCurrentTenant(matchedTenantId);
            repository.LogSuccessfulLogin(Convert.ToString(user["Username"]), role);
            return new AuthenticationResult(AuthenticationStatus.Succeeded, user, role);
        }

        private static bool IsMasterUsername(string username)
        {
            return string.Equals(username, "superadmin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(username, "superadmin1", StringComparison.OrdinalIgnoreCase);
        }

        private static string ParseTenantPrefix(string prefix)
        {
            if (string.Equals(prefix, "tenantA", StringComparison.OrdinalIgnoreCase)) return "TenantA";
            if (string.Equals(prefix, "tenantB", StringComparison.OrdinalIgnoreCase)) return "TenantB";
            if (string.Equals(prefix, "tenantC", StringComparison.OrdinalIgnoreCase)) return "TenantC";
            return null;
        }

        private static TenantCandidateInfo TenantCandidate(string tenantId)
        {
            if (tenantId == "TenantA") return new TenantCandidateInfo("TenantA", "tenantA_local", 1);
            if (tenantId == "TenantB") return new TenantCandidateInfo("TenantB", "tenantB_local", 2);
            return new TenantCandidateInfo("TenantC", "tenantC_local", 3);
        }

        private static string NormalizeRole(string role)
        {
            string normalized = (role ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
            if (normalized == "frontdesk") return "Front Desk";
            if (normalized == "production") return "Production";
            if (normalized == "manager" || normalized == "branchmanager") return "Manager";
            if (normalized == "admin") return "Admin";
            if (normalized == "superadmin") return "Super Admin";
            return null;
        }

        private sealed class TenantCandidateInfo
        {
            public string Id { get; private set; }
            public string Database { get; private set; }
            public int CompanyId { get; private set; }

            public TenantCandidateInfo(string id, string database, int companyId)
            {
                Id = id;
                Database = database;
                CompanyId = companyId;
            }
        }
    }
}
