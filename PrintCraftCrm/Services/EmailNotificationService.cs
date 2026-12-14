using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Xml;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Services
{
    public sealed class EmailNotificationResult
    {
        public bool Delivered { get; private set; }
        public string DeliveryStatus { get; private set; }

        internal EmailNotificationResult(bool delivered, string deliveryStatus)
        {
            Delivered = delivered;
            DeliveryStatus = deliveryStatus;
        }
    }

    public sealed class EmailNotificationService
    {
        private readonly FrontDeskRepository repository;

        public EmailNotificationService(FrontDeskRepository repository)
        {
            this.repository = repository ?? throw new ArgumentNullException("repository");
        }

        public EmailNotificationResult SendCustomerEmail(int printOrderId, string recipientEmail, string subject, string message, string sentBy, int staffUserId, bool recordInLog)
        {
            if (printOrderId <= 0) throw new ArgumentOutOfRangeException("printOrderId");
            if (string.IsNullOrWhiteSpace(recipientEmail)) throw new ArgumentException("A recipient email address is required.", "recipientEmail");
            if (string.IsNullOrWhiteSpace(subject)) throw new ArgumentException("An email subject is required.", "subject");
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("An email message is required.", "message");

            var host = Setting("SmtpHost", "smtp.gmail.com");
            var portValue = Setting("SmtpPort", "587");
            int port;
            if (!int.TryParse(portValue, out port) || port < 1 || port > 65535) throw new InvalidOperationException("SmtpPort must be a valid TCP port number.");
            var user = Setting("SmtpUser", string.Empty);
            var password = Setting("SmtpPass", string.Empty);
            var delivered = false;

            if (!string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(password))
            {
                try
                {
                    using (var mail = new MailMessage())
                    {
                        mail.From = new MailAddress(user.Trim());
                        mail.To.Add(new MailAddress(recipientEmail.Trim()));
                        mail.Subject = subject.Trim();
                        mail.Body = message.Trim();
                        mail.IsBodyHtml = false;
                        using (var client = new SmtpClient(host, port))
                        {
                            client.EnableSsl = true;
                            client.DeliveryMethod = SmtpDeliveryMethod.Network;
                            client.UseDefaultCredentials = false;
                            client.Credentials = new NetworkCredential(user, password);
                            client.Send(mail);
                        }
                    }
                    delivered = true;
                }
                catch (SmtpException)
                {
                    delivered = false;
                }
            }

            var deliveryStatus = delivered ? "Sent" : "Logged (Offline/Demo)";
            repository.LogProductionCustomerEmail(printOrderId, recipientEmail, subject, message, deliveryStatus, sentBy, staffUserId, recordInLog);
            return new EmailNotificationResult(delivered, deliveryStatus);
        }

        private static string Setting(string key, string defaultValue)
        {
            var configurationFile = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
            if (string.IsNullOrWhiteSpace(configurationFile) || !File.Exists(configurationFile)) return defaultValue;
            var document = new XmlDocument();
            document.Load(configurationFile);
            var setting = document.SelectSingleNode("/configuration/appSettings/add[@key='" + key + "']");
            var value = setting == null || setting.Attributes == null || setting.Attributes["value"] == null ? null : setting.Attributes["value"].Value;
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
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
