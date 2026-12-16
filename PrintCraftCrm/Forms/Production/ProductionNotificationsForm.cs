using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;

namespace PrintCraftCrm.Forms.Production
{
    public sealed class ProductionNotificationsForm : ProductionFormBase
    {
        private List<ProductionTicketDto> tickets = new List<ProductionTicketDto>();
        private DataGridView notificationsGrid;
        private TextBox search;
        private readonly int initialTicketId;

        public ProductionNotificationsForm(DataRow user, LoginForm loginForm) : this(user, loginForm, 0) { }

        internal ProductionNotificationsForm(DataRow user, LoginForm loginForm, int selectedTicketId) : base(user, loginForm, "Customer Notifications")
        {
            initialTicketId = selectedTicketId;
            BuildPage();
            LoadTickets();
            LoadNotifications();
            StartAutoRefresh(RefreshLiveDataAsync, "The customer alert log could not be refreshed.");
            if (initialTicketId > 0) Shown += delegate { try { ShowNotificationDialog(initialTicketId); } finally { Close(); } };
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var send = ActionButton("+ Send Email Alert", true); send.Size = new Size(190, 36); send.Click += delegate { ShowNotificationDialog(0); };
            layout.Controls.Add(PageHeading("WORKSPACE / CUSTOMER NOTIFICATIONS", "Customer Notifications", send), 0, 0);
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            search = new TextBox { Width = 370, Height = 36, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = Padding.Empty }; SetPlaceholder(search, "Search ticket, client, or email..."); search.TextChanged += delegate { LoadNotifications(); };
            toolbar.Controls.Add(search); layout.Controls.Add(toolbar, 0, 1);
            var logCard = Card("Customer Alert Log", out var logBody); notificationsGrid = CreateGrid(48);
            notificationsGrid.Columns.Add(TextColumn("Ticket", "TicketNumber", "TICKET #", 110, 82)); notificationsGrid.Columns.Add(TextColumn("Client", "ClientName", "CLIENT NAME", 130, 100)); notificationsGrid.Columns.Add(TextColumn("RecipientEmail", "RecipientEmail", "RECIPIENT EMAIL", 145, 110)); notificationsGrid.Columns.Add(TextColumn("Subject", "DisplaySubject", "SUBJECT / MESSAGE", 180, 130)); notificationsGrid.Columns.Add(TextColumn("SentBy", "SentBy", "SENT BY", 95, 78)); notificationsGrid.Columns.Add(TextColumn("SentDate", "SentDate", "SENT DATE", 130, 100)); notificationsGrid.Columns.Add(TextColumn("Status", "DeliveryStatus", "EMAIL SENT", 92, 82));
            notificationsGrid.CellPainting += PaintStatus; logBody.Controls.Add(notificationsGrid); layout.Controls.Add(logCard, 0, 2); PageHost.Controls.Add(layout);
        }

        private void LoadTickets()
        {
            try
            {
                tickets = ApiGet<List<ProductionTicketDto>>("api/production/tickets?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)) ?? new List<ProductionTicketDto>();
            }
            catch (Exception exception) { ShowError(this, "The production ticket list could not be loaded.", exception); }
        }

        private void LoadNotifications()
        {
            if (notificationsGrid == null || notificationsGrid.IsDisposed) return;
            try
            {
                var query = search == null ? string.Empty : search.Text.Trim();
                var response = ApiGet<List<ProductionNotificationDto>>("api/production/notifications?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture) + "&search=" + Uri.EscapeDataString(query));
                ApplyNotifications(response);
            }
            catch (Exception exception) { ShowError(this, "The customer alert log could not be loaded.", exception); }
        }

        private async Task RefreshLiveDataAsync()
        {
            var suffix = "?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var query = search == null ? string.Empty : search.Text.Trim();
            var snapshot = await Task.Run(() => Tuple.Create(
                ApiGet<List<ProductionTicketDto>>("api/production/tickets" + suffix) ?? new List<ProductionTicketDto>(),
                ApiGet<List<ProductionNotificationDto>>("api/production/notifications" + suffix + "&search=" + Uri.EscapeDataString(query)) ?? new List<ProductionNotificationDto>()));
            if (IsDisposed || !Visible) return;
            tickets = snapshot.Item1;
            if (!string.Equals(search.Text.Trim(), query, StringComparison.Ordinal)) return;
            ApplyNotifications(snapshot.Item2);
        }

        private void ApplyNotifications(List<ProductionNotificationDto> response)
        {
            var table = new DataTable(); table.Columns.Add("NotificationId", typeof(int)); table.Columns.Add("TicketNumber", typeof(string)); table.Columns.Add("ClientName", typeof(string)); table.Columns.Add("RecipientEmail", typeof(string)); table.Columns.Add("DisplaySubject", typeof(string)); table.Columns.Add("SentBy", typeof(string)); table.Columns.Add("SentDate", typeof(string)); table.Columns.Add("DeliveryStatus", typeof(string));
            foreach (var item in response ?? new List<ProductionNotificationDto>()) table.Rows.Add(item.NotificationId, item.TicketNumber ?? string.Empty, item.ClientName ?? string.Empty, item.RecipientEmail ?? string.Empty, string.IsNullOrWhiteSpace(item.Subject) ? item.Message : item.Subject, item.SentBy ?? string.Empty, item.SentAt.HasValue ? item.SentAt.Value.ToLocalTime().ToString("dd MMM yyyy  h:mm tt") : "Not available", item.DeliveryStatus ?? string.Empty);
            BindGridPreservingState(notificationsGrid, table, "NotificationId");
        }

        private void ShowNotificationDialog(int selectedPrintOrderId)
        {
            if (tickets == null || tickets.Count == 0) { MessageBox.Show(this, "There are no active tickets to email.", "Customer email", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var dialog = new Form { Text = "Send Customer Email Notification", ClientSize = new Size(620, 540), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var shell = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 10, BackColor = Color.White, BorderColor = Border, Padding = new Padding(22), Margin = new Padding(10) };
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 0, 8) };
                header.Controls.Add(new Label { Text = "Send Customer Email Notification", AutoSize = true, Location = new Point(0, 2), ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), UseMnemonic = false });
                header.Controls.Add(new Label { Text = "Choose an order and send an update to its customer", AutoSize = true, Location = new Point(0, 34), ForeColor = Muted, Font = new Font("Segoe UI", 9F), UseMnemonic = false });
                var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 11, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
                var ticketLabel = FieldLabel("SELECT TICKET"); content.Controls.Add(ticketLabel, 0, 0);
                var ticket = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 0, 0, 4) };
                var options = new DataTable(); options.Columns.Add("PrintOrderId", typeof(int)); options.Columns.Add("Display", typeof(string)); options.Columns.Add("ClientEmail", typeof(string)); options.Columns.Add("ClientName", typeof(string)); options.Columns.Add("TicketNumber", typeof(string));
                foreach (var item in tickets) options.Rows.Add(item.PrintOrderId, item.TicketNumber + " · " + item.ClientName, item.ClientEmail, item.ClientName, item.TicketNumber);
                ticket.DataSource = options; ticket.DisplayMember = "Display"; ticket.ValueMember = "PrintOrderId"; content.Controls.Add(ticket, 0, 1);
                content.Controls.Add(FieldLabel("RECIPIENT EMAIL"), 0, 2);
                var recipient = new TextBox { Dock = DockStyle.Fill, MaxLength = 150, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 4) }; SetPlaceholder(recipient, "Enter recipient email..."); content.Controls.Add(recipient, 0, 3);
                content.Controls.Add(FieldLabel("QUICK EMAIL TEMPLATES"), 0, 4);
                var templatesRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; content.Controls.Add(templatesRow, 0, 5);
                content.Controls.Add(FieldLabel("EMAIL SUBJECT"), 0, 6);
                var subject = new TextBox { Dock = DockStyle.Fill, MaxLength = 150, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 4) }; SetPlaceholder(subject, "Enter email subject..."); content.Controls.Add(subject, 0, 7);
                content.Controls.Add(FieldLabel("EMAIL MESSAGE"), 0, 8);
                var message = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 4000, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 4) }; SetPlaceholder(message, "Type your message to the customer..."); content.Controls.Add(message, 0, 9);
                var recordLog = new CheckBox { Text = "Record in Customer Email Log & Audit Trail", Checked = true, Enabled = false, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), UseMnemonic = false, Margin = new Padding(0, 6, 0, 0) }; content.Controls.Add(recordLog, 0, 10);
                var templates = new[] { new[] { "Order Ready for Pickup", "Your print order is ready for pickup", "Hello {client}, your print order {ticket} is ready for pickup. Please contact our team to arrange collection." }, new[] { "Printing in Progress", "Your print order is in progress", "Hello {client}, your print order {ticket} is now in production. We will email you when it is ready." }, new[] { "Artwork Issue — Action Needed", "Action needed: artwork issue", "Hello {client}, we need an updated artwork file for print order {ticket}. Please contact our team so production can continue." } };
                for (var index = 0; index < templates.Length; index++)
                {
                    var template = templates[index]; var chip = ActionButton(template[0], false); chip.Font = new Font("Segoe UI", 7F, FontStyle.Bold); chip.Size = new Size(170, 34); chip.Margin = new Padding(0, 0, 6, 0);
                    chip.Click += delegate
                    {
                        var selected = ticket.SelectedItem as DataRowView; if (selected == null) return;
                        subject.Text = template[1]; message.Text = template[2].Replace("{client}", Convert.ToString(selected["ClientName"])).Replace("{ticket}", Convert.ToString(selected["TicketNumber"]));
                    };
                    templatesRow.Controls.Add(chip);
                }
                var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.FromArgb(248, 250, 252), Margin = Padding.Empty, Padding = new Padding(0, 10, 0, 0) };
                var cancel = ActionButton("Cancel", false); cancel.Size = new Size(96, 38); cancel.Margin = new Padding(0, 0, 0, 0); cancel.DialogResult = DialogResult.Cancel;
                var send = ActionButton("Send Email", true); send.Size = new Size(128, 38); send.Margin = new Padding(0, 0, 10, 0);
                send.Click += async delegate
                {
                    if (ticket.SelectedValue == null || string.IsNullOrWhiteSpace(recipient.Text) || !Regex.IsMatch(recipient.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant) || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text)) { MessageBox.Show(dialog, "Select a ticket and provide a valid recipient email, subject, and message.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    var ticketId = Convert.ToInt32(ticket.SelectedValue); if (MessageBox.Show(dialog, "Send this email to " + recipient.Text.Trim() + " and save its delivery status?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        var selectedTicket = tickets.FirstOrDefault(item => item.PrintOrderId == ticketId);
                        if (selectedTicket == null) throw new InvalidOperationException("The selected production ticket is no longer available.");
                        var repository = new FrontDeskRepository();
                        var details = message.Text.Trim();
                        var result = await new EmailNotificationService(repository).SendFollowUpEmailAsync(selectedTicket.ClientId, selectedTicket.ClientName, repository.GetBranchNameForStaff(StaffUserId), selectedTicket.TicketNumber, recipient.Text.Trim(), subject.Text.Trim(), details, Username);
                        var resultText = result.Delivered ? "Sent via Gmail" : "Offline Queued";
                        if (!result.Delivered && !string.IsNullOrWhiteSpace(result.Diagnostic)) resultText += Environment.NewLine + result.Diagnostic;
                        MessageBox.Show(dialog, resultText, "Customer email", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK; dialog.Close();
                    }
                    catch (Exception exception) { ShowError(dialog, "The customer email could not be processed.", exception); }
                };
                footer.Controls.Add(cancel); footer.Controls.Add(send);
                layout.Controls.Add(header, 0, 0); layout.Controls.Add(content, 0, 1); layout.Controls.Add(footer, 0, 2); shell.Controls.Add(layout); dialog.Controls.Add(shell);
                ticket.SelectedIndexChanged += delegate { var selected = ticket.SelectedItem as DataRowView; if (selected != null) recipient.Text = Convert.ToString(selected["ClientEmail"]); };
                if (selectedPrintOrderId > 0) ticket.SelectedValue = selectedPrintOrderId;
                else if (ticket.Items.Count > 0) ticket.SelectedIndex = 0;
                var initial = ticket.SelectedItem as DataRowView; if (initial != null) recipient.Text = Convert.ToString(initial["ClientEmail"]);
                dialog.AcceptButton = send; dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadNotifications();
            }
        }

        private static Label FieldLabel(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft, Margin = Padding.Empty };
        }

        private void PaintStatus(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || notificationsGrid.Columns[e.ColumnIndex].Name != "Status") return;
            e.PaintBackground(e.CellBounds, true); var status = Convert.ToString(e.FormattedValue); var fill = ColorTranslator.FromHtml("#DCFCE7"); var fore = ColorTranslator.FromHtml("#16A34A");
            if (!string.Equals(status, "Sent", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#D97706"); }
            using (var font = new Font("Segoe UI", 7.2F, FontStyle.Bold)) PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + Math.Max(4, (e.CellBounds.Height - 22) / 2), Math.Max(1, e.CellBounds.Width - 10), 22), status, font, fill, fore); e.Handled = true;
        }
    }
}