using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms.FrontDesk
{
    public sealed class FrontDeskDashboardForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 41, 59);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color GridSelection = Color.FromArgb(239, 246, 255);
        private readonly DataRow user;
        private readonly LoginForm loginForm;
        private readonly int companyId;
        private readonly List<Button> navigationButtons = new List<Button>();
        private readonly Dictionary<string, DashboardKpiCard> dashboardKpiCards = new Dictionary<string, DashboardKpiCard>(StringComparer.Ordinal);
        private readonly System.Windows.Forms.Timer dashboardRefreshTimer = new System.Windows.Forms.Timer { Interval = 15000 };
        private Panel pageHostPanel;
        private Button activeNavButton;
        private DataView dashboardOrdersView;
        private DataGridView dashboardOrdersGrid;
        private Label dashboardQueueTitle;
        private Label dashboardQueueSubtitle;
        private DateTimePicker dashboardFromDatePicker;
        private DateTimePicker dashboardToDatePicker;
        private DateTime dashboardFromDate = DateTime.Today;
        private DateTime dashboardToDate = DateTime.Today;
        private bool syncingDashboardDateRange;
        private bool dashboardRefreshInProgress;
        private bool dashboardRefreshRequested;

        public FrontDeskDashboardForm(DataRow user, LoginForm loginForm)
        {
            this.user = user;
            this.loginForm = loginForm;
            companyId = GetCompanyId(user);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Front Desk";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            BuildShell();
            ShowDashboard();
            SaaSThemeHelper.FrontDeskTheme.Apply(this);
            dashboardRefreshTimer.Tick += DashboardRefreshTimer_Tick;
            FormClosed += delegate
            {
                dashboardRefreshTimer.Stop();
                dashboardRefreshTimer.Dispose();
            };
            dashboardRefreshTimer.Start();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SaaSThemeHelper.ApplyUnifiedGridStyles(this);
        }

        private void BuildShell()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = Padding.Empty };
            var sidebarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            sidebarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

            var brand = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            var logo = new Panel { Location = new Point(16, 20), Size = new Size(40, 40), BackColor = Color.White };
            logo.Paint += Logo_Paint;
            brand.Controls.Add(logo);
            brand.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            brand.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false });

            var workspace = new Label { Text = "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            AddNavButton(nav, "Dashboard");
            AddNavButton(nav, "Client Profiles");
            AddNavButton(nav, "Inquiries & Quotes");
            AddNavButton(nav, "Print Orders");
            AddNavButton(nav, "Invoices & Payments");
            AddNavButton(nav, "Feedback & Complaints");
            nav.Resize += delegate { foreach (Control button in nav.Controls) button.Width = Math.Max(150, nav.ClientSize.Width - 16); };

            var footer = new Label { Text = "PRINTCRAFT / FRONT DESK\nFront Desk workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            sidebarLayout.Controls.Add(brand, 0, 0);
            sidebarLayout.Controls.Add(workspace, 0, 1);
            sidebarLayout.Controls.Add(nav, 0, 2);
            sidebarLayout.Controls.Add(footer, 0, 3);
            sidebar.Controls.Add(sidebarLayout);

            var rightShell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rightShell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var topBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            var operatorName = SaaSThemeHelper.FrontDeskTheme.GetOperatorName(user);
            var badge = new RoundedDashboardPanel { Size = new Size(258, 34), Radius = 18, FillColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 15) };
            var lblUserBadge = new Label { Text = operatorName + " · Front Desk", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, UseCompatibleTextRendering = false, BackColor = Color.Transparent };
            SaaSThemeHelper.FrontDeskTheme.ProtectOperatorBadge(this, lblUserBadge);
            badge.Controls.Add(lblUserBadge);
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Padding = Padding.Empty };
            signOut.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            signOut.FlatAppearance.BorderSize = 1;
            signOut.Click += delegate { SignOut(); };
            var dateLabel = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy").ToUpperInvariant() + "  |  PrintCraft - Main Branch", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            topBar.Controls.Add(badge);
            topBar.Controls.Add(signOut);
            topBar.Controls.Add(dateLabel);
            topBar.Resize += delegate
            {
                signOut.Left = topBar.ClientSize.Width - signOut.Width - 20;
                badge.Left = signOut.Left - badge.Width - 10;
                dateLabel.Left = Math.Max(20, badge.Left - dateLabel.Width - 24);
            };
            pageHostPanel = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            rightShell.Controls.Add(topBar, 0, 0);
            rightShell.Controls.Add(pageHostPanel, 0, 1);
            root.Controls.Add(sidebar, 0, 0);
            root.Controls.Add(rightShell, 1, 0);
            Controls.Add(root);
        }

        private void AddNavButton(Control parent, string text)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += NavButton_Paint;
            button.Click += delegate { OnNavigationClicked(button); };
            navigationButtons.Add(button);
            parent.Controls.Add(button);
            if (activeNavButton == null) activeNavButton = button;
        }

        private void OnNavigationClicked(Button button)
        {
            var destination = button.Text.Trim();
            if (string.Equals(destination, "Dashboard", StringComparison.OrdinalIgnoreCase))
            {
                SetActiveNavigation(button);
                ActivateDashboard();
                return;
            }
            NavigateTo(destination);
        }

        public void ActivateDashboard()
        {
            var dashboardButton = navigationButtons.FirstOrDefault(button => string.Equals(button.Text.Trim(), "Dashboard", StringComparison.OrdinalIgnoreCase));
            if (dashboardButton != null) SetActiveNavigation(dashboardButton);
            Show();
            WindowState = FormWindowState.Maximized;
            BringToFront();
            Activate();
            _ = RefreshDashboardDataAsync();
        }

        private void SetActiveNavigation(Button button)
        {
            if (button == null || activeNavButton == button) return;
            if (activeNavButton != null) activeNavButton.Invalidate();
            activeNavButton = button;
            activeNavButton.Invalidate();
        }

        private void NavButton_Paint(object sender, PaintEventArgs e)
        {
            var button = (Button)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(2, 2, button.Width - 5, button.Height - 5);
            using (var path = RoundedPath(rect, 9))
            using (var brush = new SolidBrush(button == activeNavButton ? Blue : button.BackColor))
            {
                e.Graphics.FillPath(brush, path);
                if (button == activeNavButton)
                {
                    using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
                }
            }
            TextRenderer.DrawText(e.Graphics, button.Text, button.Font, new Rectangle(14, 0, button.Width - 22, button.Height), button.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void Logo_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, Math.Max(1, ((Control)sender).Width - 1), Math.Max(1, ((Control)sender).Height - 1));
            using (var path = RoundedPath(bounds, 8))
            using (var brush = new SolidBrush(Color.White))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.SetClip(path);
                using (var pFont = new Font("Segoe UI", 31F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var cFont = new Font("Segoe UI", 25F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var orange = new SolidBrush(Orange))
                using (var navy = new SolidBrush(Blue))
                {
                    e.Graphics.DrawString("P", pFont, orange, new PointF(3, 1));
                    e.Graphics.DrawString("C", cFont, navy, new PointF(15, 9));
                }
                e.Graphics.ResetClip();
            }
        }

        private void NavigateTo(string destination)
        {
            if (string.Equals(destination, "Dashboard", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsDisposed) ActivateDashboard();
                return;
            }

            var candidates = FormTypeNames(destination);
            Form target = null;
            foreach (Form openForm in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (openForm == null || openForm.IsDisposed) continue;
                if (candidates.Contains(openForm.GetType().Name))
                {
                    target = openForm;
                    break;
                }
            }

            if (target == null)
            {
                Type targetType = null;
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                foreach (var typeName in candidates)
                {
                    targetType = assembly.GetType("PrintCraftCrm.Forms.FrontDesk." + typeName, false);
                    if (targetType != null) break;
                }
                if (targetType == null || !typeof(Form).IsAssignableFrom(targetType))
                {
                    MessageBox.Show(this, "The " + destination + " page is not available yet.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    target = (Form)Activator.CreateInstance(targetType, new object[] { user, loginForm });
                }
                catch (Exception exception)
                {
                    var cause = exception is System.Reflection.TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                    MessageBox.Show(this, "The " + destination + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            if (target == null || target.IsDisposed) return;
            target.Show();
            target.WindowState = FormWindowState.Maximized;
            target.BringToFront();
            target.Activate();
            if (!IsDisposed) Hide();
        }

        private void SignOut()
        {
            var frontDeskForms = Application.OpenForms.Cast<Form>().Where(form =>
                form != null && form != loginForm &&
                form.GetType().Namespace != null &&
                form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.FrontDesk", StringComparison.Ordinal)).ToArray();
            foreach (var form in frontDeskForms)
                if (!form.IsDisposed) form.Close();
            if (!IsDisposed) Close();
            if (loginForm != null && !loginForm.IsDisposed)
            {
                if (loginForm.WindowState == FormWindowState.Minimized) loginForm.WindowState = FormWindowState.Normal;
                loginForm.Show();
                loginForm.BringToFront();
                loginForm.Activate();
            }
        }

        private static string[] FormTypeNames(string destination)
        {
            if (destination == "Client Profiles") return new[] { "ManageClientProfilesForm", "FrontDeskClientProfilesForm", "FrontDeskClientsForm" };
            if (destination == "Inquiries & Quotes") return new[] { "InquiriesQuotesForm", "FrontDeskInquiriesQuotesForm", "FrontDeskInquiriesForm" };
            if (destination == "Print Orders") return new[] { "PrintOrdersForm", "FrontDeskPrintOrdersForm", "FrontDeskOrdersForm" };
            if (destination == "Invoices & Payments") return new[] { "InvoicesPaymentsForm", "FrontDeskInvoicesPaymentsForm", "FrontDeskPaymentsForm" };
            if (destination == "Feedback & Complaints") return new[] { "LogFeedbackComplaintsForm", "FrontDeskFeedbackComplaintsForm", "FrontDeskFeedbackForm" };
            return new string[0];
        }

        private static int GetCompanyId(DataRow currentUser)
        {
            if (currentUser == null || currentUser.Table == null || !currentUser.Table.Columns.Contains("CompanyId") || currentUser.IsNull("CompanyId")) return 1;
            int companyId;
            return int.TryParse(Convert.ToString(currentUser["CompanyId"]), out companyId) && companyId > 0 ? companyId : 1;
        }

        private static int GetStaffUserId(DataRow currentUser)
        {
            if (currentUser == null || currentUser.Table == null || !currentUser.Table.Columns.Contains("StaffUserId") || currentUser.IsNull("StaffUserId")) return 0;
            int staffUserId;
            return int.TryParse(Convert.ToString(currentUser["StaffUserId"], CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out staffUserId) ? staffUserId : 0;
        }

        private T SendApiRequest<T>(string method, string relativeUrl, object body)
        {
            var baseUri = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, relativeUrl.TrimStart('/')));
            request.Method = method;
            request.Accept = "application/json";
            request.ContentType = "application/json; charset=utf-8";
            request.Headers["X-Company-Id"] = companyId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            request.Headers["X-Staff-User-Id"] = GetStaffUserId(user).ToString(System.Globalization.CultureInfo.InvariantCulture);
            request.Timeout = 20000;
            request.ReadWriteTimeout = 20000;
            if (body != null)
            {
                var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(body);
                var bytes = Encoding.UTF8.GetBytes(json);
                request.ContentLength = bytes.Length;
                using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            }

            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<T>(reader.ReadToEnd());
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null) throw new InvalidOperationException("The PrintCraft API request failed: " + exception.Message, exception);
                using (response)
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                {
                    var detail = reader.ReadToEnd();
                    throw new InvalidOperationException("PrintCraft API returned HTTP " + (int)response.StatusCode + " " + response.StatusDescription + (string.IsNullOrWhiteSpace(detail) ? string.Empty : ": " + detail), exception);
                }
            }
        }

        private static DataTable ToOrderTable(IList<DashboardOrder> orders)
        {
            var table = new DataTable();
            table.Columns.Add("PrintOrderId", typeof(int));
            table.Columns.Add("TicketNumber", typeof(string));
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("MaterialId", typeof(int));
            table.Columns.Add("ClientName", typeof(string));
            table.Columns.Add("MaterialType", typeof(string));
            table.Columns.Add("ProductCategory", typeof(string));
            table.Columns.Add("Quantity", typeof(int));
            table.Columns.Add("ArtworkNotes", typeof(string));
            table.Columns.Add("Status", typeof(string));
            table.Columns.Add("Subtotal", typeof(decimal));
            table.Columns.Add("DiscountAmount", typeof(decimal));
            table.Columns.Add("TotalAmount", typeof(decimal));
            table.Columns.Add("PaymentStatus", typeof(string));
            table.Columns.Add("DueDate", typeof(DateTime));
            table.Columns.Add("CreatedAt", typeof(DateTime));
            table.Columns.Add("LastPaidAt", typeof(DateTime));
            table.Columns.Add("WidthInches", typeof(decimal));
            table.Columns.Add("HeightInches", typeof(decimal));
            if (orders == null) return table;
            foreach (var order in orders)
                table.Rows.Add(order.PrintOrderId, order.TicketNumber ?? string.Empty, order.ClientId, order.MaterialId, order.ClientName ?? string.Empty, order.MaterialType ?? string.Empty,
                    order.ProductCategory ?? string.Empty, order.Quantity, order.ArtworkNotes ?? string.Empty, order.Status ?? string.Empty, order.Subtotal, order.DiscountAmount, order.TotalAmount,
                    order.PaymentStatus ?? string.Empty, order.DueDate.HasValue ? (object)order.DueDate.Value : DBNull.Value, order.CreatedAt.HasValue ? (object)order.CreatedAt.Value : DBNull.Value,
                    order.LastPaidAt.HasValue ? (object)order.LastPaidAt.Value : DBNull.Value,
                    order.WidthInches, order.HeightInches);
            return table;
        }

        private void ShowDashboard()
        {
            DashboardResponse data;
            try
            {
                data = SendApiRequest<DashboardResponse>("GET", DashboardDateRangeUrl(dashboardFromDate, dashboardToDate), null);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The dashboard could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Padding = Padding.Empty, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(0, 0, 0, 6) };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  DASHBOARD", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = "Front Desk Overview", AutoSize = true, Location = new Point(0, 19), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var dateFilters = new Panel { Width = 420, Height = 58, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 4), BackColor = Canvas };
            dateFilters.Controls.Add(new Label { Text = "From", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            dashboardFromDatePicker = new DateTimePicker { Name = "dtpFrom", Width = 128, Height = 30, Format = DateTimePickerFormat.Short, Value = dashboardFromDate, Enabled = true, Font = new Font("Segoe UI", 9F), Location = new Point(0, 20) };
            dateFilters.Controls.Add(dashboardFromDatePicker);
            dateFilters.Controls.Add(new Label { Text = "To", AutoSize = true, Location = new Point(142, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            dashboardToDatePicker = new DateTimePicker { Name = "dtpTo", Width = 128, Height = 30, Format = DateTimePickerFormat.Short, Value = dashboardToDate, Enabled = true, Font = new Font("Segoe UI", 9F), Location = new Point(142, 20) };
            dateFilters.Controls.Add(dashboardToDatePicker);
            var resetDateRange = new LinkLabel { Text = "Reset / Today", AutoSize = true, Location = new Point(286, 28), LinkColor = Orange, ActiveLinkColor = Color.FromArgb(234, 88, 12), Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false, Cursor = Cursors.Hand };
            resetDateRange.LinkClicked += delegate
            {
                syncingDashboardDateRange = true;
                dashboardFromDatePicker.Value = dashboardToDatePicker.Value = DateTime.Today;
                syncingDashboardDateRange = false;
                dashboardFromDate = dashboardToDate = DateTime.Today;
                _ = RefreshDashboardDataAsync();
            };
            dateFilters.Controls.Add(resetDateRange);
            dashboardFromDatePicker.ValueChanged += DashboardDateRangeChanged;
            dashboardToDatePicker.ValueChanged += DashboardDateRangeChanged;
            heading.Controls.Add(dateFilters);
            heading.Resize += delegate { dateFilters.Left = heading.ClientSize.Width - dateFilters.Width; };
            heading.PerformLayout();
            dateFilters.Left = heading.ClientSize.Width - dateFilters.Width;
            layout.Controls.Add(heading, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Padding = Padding.Empty, Margin = Padding.Empty };
            for (var index = 0; index < 4; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var activeTicketSummary = data.QueuedTickets.HasValue || data.PrintingTickets.HasValue
                ? (data.QueuedTickets ?? 0).ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " Queued · " + (data.PrintingTickets ?? 0).ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " Printing"
                : data.ActiveTickets.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " active tickets";
            var goodFill = Color.FromArgb(220, 252, 231);
            var goodText = Color.FromArgb(22, 163, 74);
            var warningFill = Color.FromArgb(254, 243, 199);
            var warningText = Color.FromArgb(217, 119, 6);
            var dangerFill = Color.FromArgb(254, 226, 226);
            var dangerText = Color.FromArgb(220, 38, 38);
            var pendingBadge = data.OverduePayments > 0 ? data.OverduePayments.ToString("N0", CultureInfo.CurrentCulture) + " overdue" : data.PendingPayments > 0 ? "Due" : "Clear";
            metrics.Controls.Add(DashboardMetric("Active Tickets", data.ActiveTickets.ToString("N0", CultureInfo.CurrentCulture), activeTicketSummary, "▣", Blue, "active", "Print Orders", data.ActiveTickets > 0 ? "Active" : "Clear", goodFill, goodText, Muted), 0, 0);
            metrics.Controls.Add(DashboardMetric("Pending Payments", data.PendingPayments.ToString("N0", CultureInfo.CurrentCulture), data.PendingPayments > 0 ? "Action needed" : "All settled", "PHP", Orange, "payments", "Invoices & Payments", pendingBadge, data.OverduePayments > 0 ? dangerFill : data.PendingPayments > 0 ? warningFill : goodFill, data.OverduePayments > 0 ? dangerText : data.PendingPayments > 0 ? warningText : goodText, data.PendingPayments > 0 ? warningText : goodText), 1, 0);
            metrics.Controls.Add(DashboardMetric("Clients", data.TotalClients.ToString("N0", CultureInfo.CurrentCulture), data.ActiveClientsInRange.ToString("N0", CultureInfo.CurrentCulture) + " active · " + data.NewClients.ToString("N0", CultureInfo.CurrentCulture) + " new in range", "♙", Blue, "clients", "Client Profiles", data.ActiveClients > 0 ? "Active" : "Clear", goodFill, goodText, Muted), 2, 0);
            var feedbackBadge = data.OpenFeedbackCount > 0 ? "Open" : "Clear";
            metrics.Controls.Add(DashboardMetric("Feedback Summary", data.TotalFeedbackCount.ToString("N0", CultureInfo.CurrentCulture), data.OpenFeedbackCount.ToString("N0", CultureInfo.CurrentCulture) + " Open · " + data.TotalFeedbackCount.ToString("N0", CultureInfo.CurrentCulture) + " Total", "✉", Blue, "feedback", "Feedback & Complaints", feedbackBadge, data.OpenFeedbackCount > 0 ? warningFill : goodFill, data.OpenFeedbackCount > 0 ? warningText : goodText, Muted), 3, 0);
            layout.Controls.Add(metrics, 0, 1);

            var middle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Padding = new Padding(0, 14, 0, 8), Margin = Padding.Empty };
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            middle.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            middle.Controls.Add(DashboardOrdersCard(ToOrderTable(data.Orders)), 0, 0);
            middle.Controls.Add(DashboardQuickActions(), 1, 0);
            layout.Controls.Add(middle, 0, 2);

            var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Padding = new Padding(0, 8, 0, 0), Margin = Padding.Empty };
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            lower.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            lower.Controls.Add(DashboardActivityCard(data.Activities), 0, 0);
            lower.Controls.Add(DashboardAttentionCard(data), 1, 0);
            layout.Controls.Add(lower, 0, 3);
            pageHostPanel.Controls.Clear();
            pageHostPanel.Controls.Add(layout);
        }

        private async void DashboardRefreshTimer_Tick(object sender, EventArgs e)
        {
            await RefreshDashboardDataAsync();
        }

        private void DashboardDateRangeChanged(object sender, EventArgs e)
        {
            if (syncingDashboardDateRange) return;
            syncingDashboardDateRange = true;
            if (dashboardFromDatePicker.Value.Date > dashboardToDatePicker.Value.Date)
            {
                if (ReferenceEquals(sender, dashboardFromDatePicker)) dashboardToDatePicker.Value = dashboardFromDatePicker.Value.Date;
                else dashboardFromDatePicker.Value = dashboardToDatePicker.Value.Date;
            }
            syncingDashboardDateRange = false;
            dashboardFromDate = dashboardFromDatePicker.Value.Date;
            dashboardToDate = dashboardToDatePicker.Value.Date;
            _ = RefreshDashboardDataAsync();
        }

        private async Task RefreshDashboardDataAsync()
        {
            if (!Visible || IsDisposed) return;
            if (dashboardRefreshInProgress)
            {
                dashboardRefreshRequested = true;
                return;
            }
            dashboardRefreshInProgress = true;
            try
            {
                var from = dashboardFromDate;
                var to = dashboardToDate;
                var data = await Task.Run(() => SendApiRequest<DashboardResponse>("GET", DashboardDateRangeUrl(from, to), null));
                if (IsDisposed || !Visible) return;
                if (from != dashboardFromDate || to != dashboardToDate)
                {
                    dashboardRefreshRequested = true;
                    return;
                }
                if (data == null) throw new InvalidOperationException("The dashboard service returned an empty response.");
                UpdateDashboardData(data);
            }
            catch (Exception exception)
            {
                if (!IsDisposed && Visible) System.Diagnostics.Trace.TraceError("Front Desk dashboard refresh failed: {0}", exception);
            }
            finally
            {
                dashboardRefreshInProgress = false;
                if (dashboardRefreshRequested && !IsDisposed && Visible)
                {
                    dashboardRefreshRequested = false;
                    await RefreshDashboardDataAsync();
                }
            }
        }

        private void UpdateDashboardData(DashboardResponse data)
        {
            var goodFill = Color.FromArgb(220, 252, 231);
            var goodText = Color.FromArgb(22, 163, 74);
            var warningFill = Color.FromArgb(254, 243, 199);
            var warningText = Color.FromArgb(217, 119, 6);
            var dangerFill = Color.FromArgb(254, 226, 226);
            var dangerText = Color.FromArgb(220, 38, 38);
            var activeSummary = data.QueuedTickets.HasValue || data.PrintingTickets.HasValue
                ? (data.QueuedTickets ?? 0).ToString("N0", CultureInfo.CurrentCulture) + " Queued · " + (data.PrintingTickets ?? 0).ToString("N0", CultureInfo.CurrentCulture) + " Printing"
                : data.ActiveTickets.ToString("N0", CultureInfo.CurrentCulture) + " active tickets";
            var pendingBadge = data.OverduePayments > 0 ? data.OverduePayments.ToString("N0", CultureInfo.CurrentCulture) + " overdue" : data.PendingPayments > 0 ? "Due" : "Clear";
            var feedbackBadge = data.OpenFeedbackCount > 0 ? "Open" : "Clear";

            UpdateDashboardMetric("active", data.ActiveTickets.ToString("N0", CultureInfo.CurrentCulture), activeSummary, data.ActiveTickets > 0 ? "Active" : "Clear", goodFill, goodText, Muted);
            UpdateDashboardMetric("payments", data.PendingPayments.ToString("N0", CultureInfo.CurrentCulture), data.PendingPayments > 0 ? "Action needed" : "All settled", pendingBadge, data.OverduePayments > 0 ? dangerFill : data.PendingPayments > 0 ? warningFill : goodFill, data.OverduePayments > 0 ? dangerText : data.PendingPayments > 0 ? warningText : goodText, data.PendingPayments > 0 ? warningText : goodText);
            UpdateDashboardMetric("clients", data.TotalClients.ToString("N0", CultureInfo.CurrentCulture), data.ActiveClientsInRange.ToString("N0", CultureInfo.CurrentCulture) + " active · " + data.NewClients.ToString("N0", CultureInfo.CurrentCulture) + " new in range", data.ActiveClients > 0 ? "Active" : "Clear", goodFill, goodText, Muted);
            UpdateDashboardMetric("feedback", data.TotalFeedbackCount.ToString("N0", CultureInfo.CurrentCulture), data.OpenFeedbackCount.ToString("N0", CultureInfo.CurrentCulture) + " Open · " + data.TotalFeedbackCount.ToString("N0", CultureInfo.CurrentCulture) + " Total", feedbackBadge, data.OpenFeedbackCount > 0 ? warningFill : goodFill, data.OpenFeedbackCount > 0 ? warningText : goodText, Muted);
            RefreshDashboardOrders(data.Orders);
            if (dashboardQueueTitle != null) dashboardQueueTitle.Text = "Orders · " + DashboardDateRangeText(dashboardFromDate, dashboardToDate);
            if (dashboardQueueSubtitle != null) dashboardQueueSubtitle.Text = "Live branch orders for the selected date range";
        }

        private void UpdateDashboardMetric(string key, string value, string detail, string badgeText, Color badgeFill, Color badgeFore, Color detailColor)
        {
            DashboardKpiCard metric;
            if (!dashboardKpiCards.TryGetValue(key, out metric)) return;
            metric.Value.Text = value;
            var valueFontSize = value.Length > 10 ? 13F : 19F;
            if (metric.Value.Font.Size != valueFontSize)
            {
                var previousFont = metric.Value.Font;
                metric.Value.Font = new Font("Segoe UI", valueFontSize, FontStyle.Bold);
                previousFont.Dispose();
            }
            metric.Detail.Text = detail;
            metric.Detail.ForeColor = detailColor;
            metric.Badge.Width = Math.Min(112, Math.Max(62, TextRenderer.MeasureText(badgeText, metric.Badge.Font).Width + 18));
            metric.Badge.SetStatus(badgeText, badgeFill, badgeFore);
            LayoutDashboardMetric(metric);
        }

        private void LayoutDashboardMetric(DashboardKpiCard metric)
        {
            metric.Badge.Left = Math.Max(18, metric.Card.ClientSize.Width - metric.Badge.Width - 14);
            metric.Title.Width = Math.Max(60, metric.Badge.Left - metric.Title.Left - 8);
            metric.Detail.Width = Math.Max(0, metric.Card.ClientSize.Width - 36);
        }

        private void RefreshDashboardOrders(IList<DashboardOrder> orders)
        {
            if (dashboardOrdersView == null || dashboardOrdersGrid == null || dashboardOrdersGrid.IsDisposed) return;
            int? selectedOrderId = null;
            if (dashboardOrdersGrid.SelectedRows.Count > 0)
            {
                var selected = dashboardOrdersGrid.SelectedRows[0].DataBoundItem as DataRowView;
                if (selected != null) selectedOrderId = Convert.ToInt32(selected["PrintOrderId"], CultureInfo.InvariantCulture);
            }
            var firstVisibleRow = dashboardOrdersGrid.Rows.Count > 0 ? dashboardOrdersGrid.FirstDisplayedScrollingRowIndex : -1;
            var latest = ToOrderTable(orders);
            var table = dashboardOrdersView.Table;
            dashboardOrdersGrid.SuspendLayout();
            table.BeginLoadData();
            try
            {
                table.Clear();
                foreach (DataRow row in latest.Rows) table.ImportRow(row);
            }
            finally
            {
                table.EndLoadData();
                dashboardOrdersGrid.ResumeLayout();
            }
            if (firstVisibleRow >= 0 && firstVisibleRow < dashboardOrdersGrid.Rows.Count)
                dashboardOrdersGrid.FirstDisplayedScrollingRowIndex = firstVisibleRow;
            if (selectedOrderId.HasValue)
            {
                foreach (DataGridViewRow row in dashboardOrdersGrid.Rows)
                {
                    var item = row.DataBoundItem as DataRowView;
                    if (item != null && Convert.ToInt32(item["PrintOrderId"], CultureInfo.InvariantCulture) == selectedOrderId.Value)
                    {
                        row.Selected = true;
                        break;
                    }
                }
            }
        }

        private Control DashboardMetric(string title, string value, string detail, string icon, Color accent, string key, string destination, string badgeText, Color badgeFill, Color badgeFore, Color detailColor)
        {
            var card = new RoundedDashboardPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, FillColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14), Cursor = Cursors.Hand };
            int badgeWidth;
            using (var badgeFont = new Font("Segoe UI", 7.5F, FontStyle.Bold)) badgeWidth = Math.Min(112, Math.Max(62, TextRenderer.MeasureText(badgeText, badgeFont).Width + 18));
            var badge = new StatusPill(badgeText, badgeFill, badgeFore) { Size = new Size(badgeWidth, 22), Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Cursor = Cursors.Hand };
            card.Controls.Add(badge);
            var titleLabel = new Label { Text = title, AutoSize = false, Location = new Point(18, 14), Size = new Size(80, 18), Anchor = AnchorStyles.Top | AnchorStyles.Left, ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, UseCompatibleTextRendering = false, UseMnemonic = false, AutoEllipsis = true, Cursor = Cursors.Hand };
            card.Controls.Add(titleLabel);
            var valueLabel = new Label { Text = value, AutoSize = true, Location = new Point(18, 40), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", value.Length > 10 ? 13F : 19F, FontStyle.Bold), BackColor = Color.Transparent, UseCompatibleTextRendering = false, UseMnemonic = false, Cursor = Cursors.Hand };
            card.Controls.Add(valueLabel);
            var detailLabel = new Label { Text = detail, AutoSize = false, Location = new Point(18, 82), Size = new Size(120, 18), Anchor = AnchorStyles.Top | AnchorStyles.Left, ForeColor = detailColor, Font = new Font("Segoe UI", 9.5F), BackColor = Color.Transparent, UseCompatibleTextRendering = false, UseMnemonic = false, AutoEllipsis = true, Cursor = Cursors.Hand, Tag = "FrontDeskStatusText" };
            card.Controls.Add(detailLabel);
            var metric = new DashboardKpiCard(card, titleLabel, valueLabel, detailLabel, badge);
            card.Resize += delegate { LayoutDashboardMetric(metric); };
            if (!string.IsNullOrEmpty(icon)) card.Controls.Add(new Label { Text = icon, AutoSize = true, Location = new Point(18, 60), ForeColor = Blue, Font = new Font("Segoe UI Symbol", 9F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false });
            dashboardKpiCards[key] = metric;
            MakeKpiCardClickable(card, destination);
            return card;
        }

        private Control DashboardOrdersCard(DataTable data)
        {
            var card = DashboardCard("Orders in selected range", DashboardDateRangeText(dashboardFromDate, dashboardToDate), "View all orders  →", "Print Orders");
            var body = (TableLayoutPanel)card.Tag;
            var header = body.GetControlFromPosition(0, 0) as Panel;
            dashboardQueueTitle = header == null ? null : header.Controls.OfType<Label>().FirstOrDefault(label => label.Location.Y == 0);
            dashboardQueueSubtitle = header == null ? null : header.Controls.OfType<Label>().FirstOrDefault(label => label.Location.Y == 21);
            var ordersGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 30, RowTemplate = { Height = 34 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            dashboardOrdersGrid = ordersGrid;
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Order", DataPropertyName = "TicketNumber", HeaderText = "ORDER", FillWeight = 80, MinimumWidth = 72 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Client", DataPropertyName = "ClientName", HeaderText = "CLIENT", FillWeight = 95, MinimumWidth = 78 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Job", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 105, MinimumWidth = 85 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 90, MinimumWidth = 80 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Date", DataPropertyName = "CreatedAt", HeaderText = "CREATED", FillWeight = 85, MinimumWidth = 76, DefaultCellStyle = { Format = "dd MMM" } });
            StyleGrid(ordersGrid, false);
            ordersGrid.RowTemplate.Height = 34;
            ordersGrid.CellPainting += DashboardOrderStatusPainting;
            dashboardOrdersView = new DataView(data);
            ordersGrid.DataSource = dashboardOrdersView;
            var action = new DataGridViewLinkColumn { Name = "DashboardDetails", HeaderText = "ACTION", Text = "View order →", UseColumnTextForLinkValue = true, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, FillWeight = 70, MinimumWidth = 105, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue };
            action.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            action.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            action.DefaultCellStyle.ForeColor = Blue;
            action.DefaultCellStyle.BackColor = Color.White;
            action.DefaultCellStyle.SelectionBackColor = GridSelection;
            action.DefaultCellStyle.SelectionForeColor = Blue;
            action.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            ordersGrid.Columns.Add(action);
            ordersGrid.CellClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || ordersGrid.Columns[e.ColumnIndex].Name != "DashboardDetails") return;
                var view = ordersGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
                if (view != null) ShowRecordDetails(view.Row);
            };
            body.Controls.Add(ordersGrid, 0, 1);
            return card;
        }

        private void DashboardOrderStatusPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var table = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || table.Columns[e.ColumnIndex].Name != "Status") return;
            e.PaintBackground(e.CellBounds, true);
            var text = Convert.ToString(e.FormattedValue) ?? string.Empty;
            using (var font = new Font("Segoe UI", 8F, FontStyle.Bold))
            {
                var width = Math.Min(Math.Max(58, TextRenderer.MeasureText(text, font).Width + 18), Math.Max(1, e.CellBounds.Width - 8));
                var badge = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - width) / 2, e.CellBounds.Y + (e.CellBounds.Height - 22) / 2, width, 22);
                using (var path = RoundedPath(badge, 11))
                using (var brush = new SolidBrush(StatusColor(text))) e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, text, font, badge, StatusTextColor(text), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            e.Handled = true;
        }

        private Control DashboardQuickActions()
        {
            var card = DashboardCard("Quick actions", "Keep the front desk moving", null, null);
            var body = (TableLayoutPanel)card.Tag;
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 2, 0, 0) };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var index = 0; index < 3; index++) actions.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            actions.Controls.Add(DashboardAction("▣", "Create a print order", "Start a new job for a client", "Print Orders"), 0, 0);
            actions.Controls.Add(DashboardAction("♙", "Add a client", "Keep customer details in one place", "Client Profiles"), 0, 1);
            actions.Controls.Add(DashboardAction("▤", "Record a payment", "Log a deposit or settle an invoice", "Invoices & Payments"), 0, 2);
            body.Controls.Add(actions, 0, 1);
            return card;
        }

        private Control DashboardAction(string icon, string title, string detail, string destination)
        {
            var action = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 0, 7), Cursor = Cursors.Hand };
            action.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, action.Width - 1), Math.Max(1, action.Height - 1)), 7))
                using (var pen = new Pen(Border)) e.Graphics.DrawPath(pen, path);
            };
            action.Controls.Add(new Label { Text = icon, AutoSize = true, Location = new Point(10, 8), ForeColor = Blue, Font = new Font("Segoe UI Symbol", 12F, FontStyle.Bold), Cursor = Cursors.Hand });
            action.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(38, 5), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Cursor = Cursors.Hand });
            action.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(38, 22), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), Cursor = Cursors.Hand });
            var arrow = new Label { Text = "→", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 12), ForeColor = Blue, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand };
            action.Controls.Add(arrow);
            action.Resize += delegate { arrow.Left = action.ClientSize.Width - arrow.Width - 10; };
            WireClick(action, delegate { NavigateTo(destination); });
            return action;
        }

        private Control DashboardActivityCard(IList<DashboardActivity> activity)
        {
            var card = DashboardCard("Recent activity", "Latest front-desk updates", null, null);
            var body = (TableLayoutPanel)card.Tag;
            var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var index = 0; index < 3; index++) rows.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            for (var index = 0; index < 3; index++)
            {
                var item = activity != null && index < activity.Count ? activity[index] : null;
                rows.Controls.Add(DashboardActivityRow(item, index), 0, index);
            }
            body.Controls.Add(rows, 0, 1);
            return card;
        }

        private Control DashboardActivityRow(DashboardActivity activity, int index)
        {
            var row = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            if (activity == null) return row;
            var dotColor = index == 0 ? Color.FromArgb(22, 163, 74) : index == 1 ? Blue : Orange;
            row.Controls.Add(new Label { Text = "●", AutoSize = true, Location = new Point(0, 8), ForeColor = dotColor, Font = new Font("Segoe UI", 7F) });
            row.Controls.Add(new Label { Text = activity.Title, AutoSize = true, Location = new Point(13, 5), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7F, FontStyle.Bold), UseMnemonic = false });
            row.Controls.Add(new Label { Text = activity.Detail, AutoSize = true, Location = new Point(128, 5), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), AutoEllipsis = true, UseMnemonic = false });
            row.Controls.Add(new Label { Text = activity.TimeText, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 5), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F) });
            row.Resize += delegate { var time = row.Controls[row.Controls.Count - 1]; time.Left = row.ClientSize.Width - time.Width - 2; row.Controls[2].Width = Math.Max(50, time.Left - row.Controls[2].Left - 8); };
            return row;
        }

        private Control DashboardAttentionCard(DashboardResponse data)
        {
            var card = DashboardCard("Needs your attention", "", null, null);
            var body = (TableLayoutPanel)card.Tag;
            var items = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            items.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            items.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            items.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            items.Controls.Add(AttentionItem(data.PendingEnquiryCount.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " quotes awaiting a reply", "Follow up with clients before end of day.", "Inquiries & Quotes", false), 0, 0);
            items.Controls.Add(AttentionItem(data.OpenComplaintCount.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " open complaints", "Review pending customer cases.", "Feedback & Complaints", true), 0, 1);
            body.Controls.Add(items, 0, 1);
            return card;
        }

        private Control AttentionItem(string title, string detail, string destination, bool warning)
        {
            var item = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Cursor = Cursors.Hand };
            item.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 4), ForeColor = warning ? Color.FromArgb(185, 28, 28) : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7.2F, FontStyle.Bold), Cursor = Cursors.Hand });
            item.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(0, 21), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), Cursor = Cursors.Hand });
            WireClick(item, delegate { NavigateTo(destination); });
            return item;
        }

        private RoundedDashboardPanel DashboardCard(string title, string subtitle, string linkText, string destination)
        {
            var card = new RoundedDashboardPanel { Dock = DockStyle.Fill, Radius = 12, FillColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(12) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 0), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            if (!string.IsNullOrEmpty(subtitle)) header.Controls.Add(new Label { Text = subtitle, AutoSize = true, Location = new Point(0, 21), ForeColor = Muted, Font = new Font("Segoe UI", 7F) });
            if (!string.IsNullOrEmpty(linkText))
            {
                var link = new LinkLabel { Text = linkText, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 3), LinkColor = Blue, Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
                link.Click += delegate { NavigateTo(destination); };
                header.Controls.Add(link);
                header.Resize += delegate { link.Left = header.ClientSize.Width - link.Width - 2; };
            }
            layout.Controls.Add(header, 0, 0);
            card.Controls.Add(layout);
            card.Tag = layout;
            return card;
        }

        private Control DashboardDataCard(string title, string subtitle, DataTable data, int totalRecords, bool feedback, string destination)
        {
            var card = new RoundedDashboardPanel { Dock = DockStyle.Fill, Radius = 12, FillColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(12) };
            var cardLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(2, 0), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = subtitle, AutoSize = true, Location = new Point(2, 23), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
            var table = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, BorderStyle = BorderStyle.None, BackgroundColor = Color.White, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, RowTemplate = { Height = 50 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientInfo", DataPropertyName = "ClientInfo", HeaderText = "CLIENT", FillWeight = 105, MinimumWidth = 115, ReadOnly = true });
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "RequestInfo", DataPropertyName = "RequestInfo", HeaderText = feedback ? "CASE" : "REQUEST", FillWeight = 145, MinimumWidth = 125, ReadOnly = true });
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 70, MinimumWidth = 86, ReadOnly = true });
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Notify", DataPropertyName = "Notify", HeaderText = "OPEN", FillWeight = 38, MinimumWidth = 56, ReadOnly = true });
            table.DataSource = data;
            StyleGrid(table, true);
            table.CellPainting += DashboardCellPainting;
            table.CellClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.RowIndex < table.Rows.Count && table.Columns[e.ColumnIndex].Name == "Notify")
                    NavigateTo(destination);
            };
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            var recordCount = new Label { Text = "Showing " + Math.Min(5, totalRecords) + " of " + totalRecords + " records", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F), Location = new Point(2, 5) };
            var link = new LinkLabel { Text = feedback ? "View all cases  →" : "View all inquiries  →", AutoSize = true, LinkColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 4) };
            link.Click += delegate { NavigateTo(destination); };
            footer.Controls.Add(recordCount);
            footer.Controls.Add(link);
            footer.Resize += delegate { link.Left = footer.ClientSize.Width - link.Width - 2; };
            cardLayout.Controls.Add(heading, 0, 0);
            cardLayout.Controls.Add(table, 0, 1);
            cardLayout.Controls.Add(footer, 0, 2);
            card.Controls.Add(cardLayout);
            return card;
        }

        private void DashboardCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var table = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (table.Columns[e.ColumnIndex].Name == "Notify")
            {
                e.PaintBackground(e.CellBounds, true);
                var size = 28;
                var circle = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - size) / 2, e.CellBounds.Y + (e.CellBounds.Height - size) / 2, size, size);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(Orange)) e.Graphics.FillEllipse(brush, circle);
                using (var font = new Font("Segoe UI Symbol", 9F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, "➤", font, circle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
                return;
            }
            if (table.Columns[e.ColumnIndex].Name == "Status")
            {
                e.PaintBackground(e.CellBounds, true);
                var text = Convert.ToString(e.FormattedValue);
                var badge = new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + 14, Math.Max(62, Math.Min(e.CellBounds.Width - 10, TextRenderer.MeasureText(text, table.Font).Width + 18)), 23);
                using (var path = RoundedPath(badge, 11))
                using (var brush = new SolidBrush(StatusColor(text))) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, font, badge, StatusTextColor(text), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
                return;
            }
            if (table.Columns[e.ColumnIndex].Name == "ClientInfo" || table.Columns[e.ColumnIndex].Name == "RequestInfo")
            {
                e.PaintBackground(e.CellBounds, true);
                var lines = Convert.ToString(e.FormattedValue).Split(new[] { '\n' }, 2);
                var bounds = new Rectangle(e.CellBounds.X + 9, e.CellBounds.Y + 5, e.CellBounds.Width - 14, 19);
                using (var titleFont = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, lines.Length > 0 ? lines[0] : string.Empty, titleFont, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if (lines.Length > 1)
                {
                    bounds.Y += 20;
                    using (var detailFont = new Font("Segoe UI", 7.5F)) TextRenderer.DrawText(e.Graphics, lines[1], detailFont, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                e.Handled = true;
            }
        }

        private void StyleGrid(DataGridView table, bool compact)
        {
            table.EnableHeadersVisualStyles = false;
            table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            table.ScrollBars = ScrollBars.Vertical;
            table.ColumnHeadersHeight = 38;
            table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            table.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            table.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            table.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            table.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            table.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            table.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            table.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            table.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            table.DefaultCellStyle.SelectionBackColor = GridSelection;
            table.DefaultCellStyle.SelectionForeColor = Navy;
            table.DefaultCellStyle.WrapMode = compact ? DataGridViewTriState.True : DataGridViewTriState.False;
            table.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            table.GridColor = Color.FromArgb(226, 232, 240);
            table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            table.RowTemplate.Height = compact ? 48 : 48;
            foreach (DataGridViewColumn column in table.Columns)
                if (!string.IsNullOrWhiteSpace(column.HeaderText)) column.HeaderText = column.HeaderText.ToUpperInvariant();
        }

        private void MakeKpiCardClickable(Panel card, string destination)
        {
            Action<bool> setHover = delegate(bool hovered)
            {
                if (card.IsDisposed) return;
                var rounded = card as RoundedDashboardPanel;
                if (rounded != null) rounded.BorderColor = hovered ? ColorTranslator.FromHtml("#93C5FD") : Border;
                card.Invalidate();
            };
            Action<Control> wire = null;
            wire = delegate(Control control)
            {
                if (control == null || control.IsDisposed) return;
                control.Cursor = Cursors.Hand;
                control.Click += delegate { NavigateTo(destination); };
                control.MouseEnter += delegate { setHover(true); };
                control.MouseLeave += delegate { setHover(false); };
                foreach (Control child in control.Controls) wire(child);
            };
            wire(card);
        }

        private static string DashboardDateRangeUrl(DateTime from, DateTime to)
        {
            return "api/frontdesk/dashboard?fromDate=" + Uri.EscapeDataString(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                + "&toDate=" + Uri.EscapeDataString(to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        private static string DashboardDateRangeText(DateTime from, DateTime to)
        {
            var start = from.ToString("dd MMM yyyy", CultureInfo.CurrentCulture);
            return from.Date == to.Date ? start : start + " – " + to.ToString("dd MMM yyyy", CultureInfo.CurrentCulture);
        }

        private void WireClick(Control control, Action action)
        {
            control.Click += delegate { action(); };
            foreach (Control child in control.Controls) WireClick(child, action);
        }

        private void ShowRecordDetails(DataRow row)
        {
            if (row == null || row.Table == null) return;
            var ticket = DetailValue(row, "TicketNumber");
            var client = DetailValue(row, "ClientName");
            using (var dialog = new Form { Text = "Order details", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(720, 540), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var card = new Panel { Location = new Point(28, 92), Size = new Size(664, 412), BackColor = Color.White, Padding = new Padding(20) };
                card.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1); };
                var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                for (var index = 0; index < 5; index++) fields.RowStyles.Add(new RowStyle(SizeType.Percent, 16F));
                fields.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
                AddOrderDetailField(fields, "Ticket Number", ticket, 0, 0, false);
                AddOrderDetailField(fields, "Client Name", client, 1, 0, false);
                AddOrderDetailField(fields, "Product Category", DetailValue(row, "ProductCategory"), 0, 1, false);
                AddOrderDetailField(fields, "Order Status", DetailValue(row, "Status"), 1, 1, true);
                AddOrderDetailField(fields, "Payment Status", DetailValue(row, "PaymentStatus"), 0, 2, true);
                AddOrderDetailField(fields, "Material", DetailValue(row, "MaterialType"), 1, 2, false);
                var width = GetOrderDecimal(row, "WidthInches");
                var height = GetOrderDecimal(row, "HeightInches");
                AddOrderDetailField(fields, "Dimensions", width.ToString("0.##", CultureInfo.CurrentCulture) + " × " + height.ToString("0.##", CultureInfo.CurrentCulture) + " in", 0, 3, false);
                AddOrderDetailField(fields, "Quantity", DetailValue(row, "Quantity"), 1, 3, false);
                AddOrderDetailField(fields, "Due Date", FormatOrderDate(row, "DueDate"), 0, 4, false);
                AddOrderDetailField(fields, "Created At", FormatOrderDate(row, "CreatedAt"), 1, 4, false);
                var totalBanner = new Panel { Height = 48, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(4, 12, 8, 2), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(16, 0, 16, 0) };
                totalBanner.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, totalBanner.Width - 1, totalBanner.Height - 1); };
                totalBanner.Controls.Add(new Label { Text = "TOTAL AMOUNT", Dock = DockStyle.Left, Width = 180, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
                totalBanner.Controls.Add(new Label { Text = "PHP " + GetOrderDecimal(row, "TotalAmount").ToString("N2", CultureInfo.CurrentCulture), Dock = DockStyle.Right, Width = 260, ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight });
                fields.Controls.Add(totalBanner, 0, 5);
                fields.SetColumnSpan(totalBanner, 2);
                card.Controls.Add(fields);
                var close = new Button { Text = "Close", Location = new Point(588, 522), Size = new Size(100, 38), DialogResult = DialogResult.Cancel };
                close.Click += delegate { dialog.Close(); };
                dialog.Controls.Add(card);
                dialog.Controls.Add(close);
                dialog.CancelButton = close;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Order details", ticket + " · " + client);
                dialog.ShowDialog(this);
            }
        }

        private static void AddOrderDetailField(TableLayoutPanel layout, string labelText, string value, int column, int row, bool status)
        {
            var field = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4, 4, 8, 2), BackColor = Color.White };
            field.Controls.Add(new Label { Text = labelText.ToUpperInvariant(), Location = Point.Empty, Size = new Size(260, 16), ForeColor = Muted, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true });
            var display = new Label { Text = string.IsNullOrWhiteSpace(value) ? "Not available" : value, Location = new Point(0, 20), Size = new Size(status ? 140 : 270, 24), ForeColor = Navy, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            if (status)
            {
                display.AutoSize = false;
                display.Padding = new Padding(8, 2, 8, 2);
                display.BackColor = StatusColor(value);
                display.ForeColor = StatusTextColor(value);
                display.Tag = "FrontDeskModalBadge";
            }
            field.Controls.Add(display);
            layout.Controls.Add(field, column, row);
        }

        private static string DetailValue(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row.IsNull(column)) return "Not available";
            var value = Convert.ToString(row[column], CultureInfo.CurrentCulture);
            return string.IsNullOrWhiteSpace(value) ? "Not available" : value;
        }

        private static string FormatOrderDate(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row.IsNull(column)) return "Not available";
            return Convert.ToDateTime(row[column], CultureInfo.CurrentCulture).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture);
        }

        private static decimal GetOrderDecimal(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row.IsNull(column)) return 0m;
            return Convert.ToDecimal(row[column], CultureInfo.CurrentCulture);
        }

        private static Color StatusColor(string status)
        {
            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(220, 252, 231);
            if (string.Equals(status, "Printing", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "In Progress", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(219, 234, 254);
            if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Partial", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(254, 243, 199);
            if (string.Equals(status, "Urgent", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Unpaid", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(254, 226, 226);
            return Color.FromArgb(248, 250, 252);
        }

        private static Color StatusTextColor(string status)
        {
            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(22, 163, 74);
            if (string.Equals(status, "Printing", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "In Progress", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(30, 64, 175);
            if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Partial", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(217, 119, 6);
            if (string.Equals(status, "Urgent", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Unpaid", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(220, 38, 38);
            return Color.FromArgb(30, 41, 59);
        }

        private static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            var diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private sealed class DashboardResponse
        {
            public DashboardResponse() { }
            public int ActiveTickets { get; set; }
            public int? QueuedTickets { get; set; }
            public int? PrintingTickets { get; set; }
            public int PendingPayments { get; set; }
            public int OverduePayments { get; set; }
            public int ReadyForPickup { get; set; }
            public decimal TodaysRevenue { get; set; }
            public int PendingEnquiryCount { get; set; }
            public int OpenComplaintCount { get; set; }
            public int TotalClients { get; set; }
            public int ActiveClients { get; set; }
            public int NewClients { get; set; }
            public int ActiveClientsInRange { get; set; }
            public int OpenFeedbackCount { get; set; }
            public int TotalFeedbackCount { get; set; }
            public List<DashboardOrder> Orders { get; set; } = new List<DashboardOrder>();
            public List<DashboardActivity> Activities { get; set; } = new List<DashboardActivity>();
        }

        private sealed class DashboardOrder
        {
            public DashboardOrder() { }
            public int PrintOrderId { get; set; }
            public string TicketNumber { get; set; }
            public int ClientId { get; set; }
            public int MaterialId { get; set; }
            public string ClientName { get; set; }
            public string MaterialType { get; set; }
            public string ProductCategory { get; set; }
            public int Quantity { get; set; }
            public string ArtworkNotes { get; set; }
            public string Status { get; set; }
            public decimal Subtotal { get; set; }
            public decimal DiscountAmount { get; set; }
            public decimal TotalAmount { get; set; }
            public string PaymentStatus { get; set; }
            public DateTime? DueDate { get; set; }
            public DateTime? CreatedAt { get; set; }
            public DateTime? LastPaidAt { get; set; }
            public decimal WidthInches { get; set; }
            public decimal HeightInches { get; set; }
        }

        private sealed class DashboardActivity
        {
            public DashboardActivity() { }
            public string Title { get; set; }
            public string Detail { get; set; }
            public DateTime When { get; set; }
            public string TimeText { get { return When.ToString("hh:mm tt", System.Globalization.CultureInfo.CurrentCulture); } }
        }

        private sealed class RoundedDashboardPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }
            public Color FillColor { get; set; }

            public RoundedDashboardPanel()
            {
                DoubleBuffered = true;
                BorderStyle = BorderStyle.FixedSingle;
                BorderColor = Border;
                FillColor = Color.White;
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(FillColor);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
        }

        private sealed class DashboardKpiCard
        {
            public DashboardKpiCard(Panel card, Label title, Label value, Label detail, StatusPill badge)
            {
                Card = card;
                Title = title;
                Value = value;
                Detail = detail;
                Badge = badge;
            }

            public Panel Card { get; private set; }
            public Label Title { get; private set; }
            public Label Value { get; private set; }
            public Label Detail { get; private set; }
            public StatusPill Badge { get; private set; }
        }

        private sealed class StatusPill : Control
        {
            private Color fill;
            private Color fore;

            public StatusPill(string text, Color fill, Color fore)
            {
                Text = text;
                this.fill = fill;
                this.fore = fore;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            }

            public void SetStatus(string text, Color fill, Color fore)
            {
                Text = text;
                this.fill = fill;
                this.fore = fore;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (var path = RoundedPath(bounds, Math.Min(bounds.Height / 2, 12)))
                using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, Text, Font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
