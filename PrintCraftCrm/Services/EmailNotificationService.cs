using System;
using System.IO;
using System.Net;
using System.Net.Mail;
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
}
