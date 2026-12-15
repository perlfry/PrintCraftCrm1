using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms.FrontDesk
{
    public sealed class ManageClientProfilesForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 41, 59);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color SubtleBorder = Color.FromArgb(203, 213, 225);
        private static readonly Color GridSelection = Color.FromArgb(239, 246, 255);
        private static readonly Color GridDivider = Color.FromArgb(241, 245, 249);

        private readonly DataRow currentUser;
        private readonly LoginForm loginForm;
        private readonly int companyId;
        private readonly int staffUserId;
        private readonly System.Collections.Generic.List<Button> navigationButtons = new System.Collections.Generic.List<Button>();
        private Panel pageHostPanel;
        private DataGridView clientGrid;
        private TextBox clientSearchBox;
        private ComboBox clientDirectoryFilter;
        private Label clientCountLabel;
        private Button activeNavButton;
        private int selectedClientId;
        private bool loadingSelection;
        private FlowLayoutPanel editorFlow;
        private TextBox clientFirst;
        private TextBox clientMiddle;
        private TextBox clientLast;
        private TextBox clientCompany;
        private ComboBox clientType;
        private ComboBox clientTier;
        private TextBox clientPhone;
        private TextBox clientEmail;
        private TextBox clientAddress;
        private NumericUpDown clientPoints;
        private Button clientEditButton;
        private Button clientArchiveButton;
        private Button clientOrderButton;
        private Button clientHistoryButton;
        private Label clientProfileName;
        private Label clientProfileCode;
        private Label clientProfileType;
        private Label clientProfileStatus;
        private Label clientProfileSince;
        private Label clientProfileEmail;
        private Label clientProfilePhone;
        private Label clientProfileAddress;
        private Label clientProfileLoyalty;
        private Label clientTotalMetric;
        private Label clientActiveMetric;
        private Label clientNewMetric;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string text);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        private const int WmNcLButtonDown = 0x00A1;
        private const int EmSetCueBanner = 0x1501;
        private static readonly IntPtr HtCaption = new IntPtr(2);

        public ManageClientProfilesForm(DataRow user, LoginForm loginForm)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            currentUser = user;
            this.loginForm = loginForm;
            companyId = GetCompanyId(user);
            staffUserId = GetInt(user, "StaffUserId");
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Front Desk";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            BuildShell();
            BuildClientPage();
            DisableMnemonics(this);
            SaaSThemeHelper.FrontDeskTheme.Apply(this);
        }

        private void BuildShell()
        {
            var rootLayout = new TableLayoutPanel { Name = "rootLayout", Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var sidebarPanel = new Panel { Name = "sidebarPanel", Dock = DockStyle.Fill, BackColor = Navy, Padding = Padding.Empty, Margin = Padding.Empty };
            var sidebarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            sidebarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            sidebarPanel.Controls.Add(sidebarLayout);

            var brandHeader = new Panel { Dock = DockStyle.Fill, Height = 84, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            var brandMark = new BrandMark { Location = new Point(16, 20), Size = new Size(40, 40) };
            brandHeader.Controls.Add(brandMark);
            brandHeader.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft });
            brandHeader.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true });

            var workspace = new Label { Text = "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            AddNavButton(nav, "Dashboard", false);
            AddNavButton(nav, "Client Profiles", true);
            AddNavButton(nav, "Inquiries & Quotes", false);
            AddNavButton(nav, "Print Orders", false);
            AddNavButton(nav, "Invoices & Payments", false);
            AddNavButton(nav, "Feedback & Complaints", false);
            nav.Resize += delegate { foreach (Control button in nav.Controls) button.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            var sideFooter = new Label { Text = "PRINTCRAFT / FRONT DESK\nFront Desk workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            sidebarLayout.Controls.Add(brandHeader, 0, 0);
            sidebarLayout.Controls.Add(workspace, 0, 1);
            sidebarLayout.Controls.Add(nav, 0, 2);
            sidebarLayout.Controls.Add(sideFooter, 0, 3);

            var rightShell = new TableLayoutPanel { Name = "rightShell", Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rightShell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var topHeaderBar = new Panel { Name = "topHeaderBar", Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            const int userBadgeHeight = 34;
            var userBadgeTop = (64 - userBadgeHeight) / 2;
            var operatorName = SaaSThemeHelper.FrontDeskTheme.GetOperatorName(currentUser) + " · Front Desk";
            var operatorBadge = new BorderPanel { Size = new Size(258, userBadgeHeight), Radius = 18, BackColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, userBadgeTop) };
            var lblUserBadge = new Label { Text = operatorName, Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false };
            SaaSThemeHelper.FrontDeskTheme.ProtectOperatorBadge(this, lblUserBadge);
            operatorBadge.Controls.Add(lblUserBadge);
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            signOut.FlatAppearance.BorderColor = Border;
            signOut.FlatAppearance.BorderSize = 1;
            signOut.Click += delegate { ReturnToLogin(); };
            var dateLabel = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy", CultureInfo.CurrentCulture).ToUpperInvariant() + "  |  PrintCraft - Main Branch", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            topHeaderBar.Controls.Add(operatorBadge);
            topHeaderBar.Controls.Add(signOut);
            topHeaderBar.Controls.Add(dateLabel);
            AttachWindowDrag(topHeaderBar);
            AttachWindowDrag(dateLabel);
            AttachWindowDrag(operatorBadge);
            AttachWindowDrag(operatorBadge.Controls[0]);
            topHeaderBar.Resize += delegate
            {
                signOut.Left = topHeaderBar.ClientSize.Width - signOut.Width - 20;
                operatorBadge.Left = signOut.Left - operatorBadge.Width - 10;
                dateLabel.Left = Math.Max(20, operatorBadge.Left - dateLabel.Width - 24);
            };
            pageHostPanel = new Panel { Name = "pageHostPanel", Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            rightShell.Controls.Add(topHeaderBar, 0, 0);
            rightShell.Controls.Add(pageHostPanel, 0, 1);
            rootLayout.Controls.Add(sidebarPanel, 0, 0);
            rootLayout.Controls.Add(rightShell, 1, 0);
            Controls.Add(rootLayout);
        }

        private string GetUserValue(string column)
        {
            return GetText(currentUser, column);
        }

        private void AddNavButton(Control parent, string text, bool current)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += NavButtonPaint;
            button.Click += delegate { Navigate(text, 0); };
            navigationButtons.Add(button);
            parent.Controls.Add(button);
            if (current)
            {
                activeNavButton = button;
                button.Invalidate();
            }
        }

        private void Navigate(string target, int clientId)
        {
            if (target == "Client Profiles")
            {
                if (activeNavButton != null) activeNavButton.Invalidate();
                foreach (Button button in navigationButtons)
                    if (button.Text == target) { activeNavButton = button; activeNavButton.Invalidate(); break; }
                return;
            }

            var typeName = target == "Dashboard" ? "FrontDeskDashboardForm"
                : target == "Inquiries & Quotes" ? "InquiriesQuotesForm"
                : target == "Print Orders" ? "PrintOrdersForm"
                : target == "Invoices & Payments" ? "InvoicesPaymentsForm"
                : target == "Feedback & Complaints" ? "LogFeedbackComplaintsForm"
                : null;
            var destinationType = typeName == null ? null : System.Reflection.Assembly.GetExecutingAssembly().GetType("PrintCraftCrm.Forms.FrontDesk." + typeName, false);
            if (destinationType == null || !typeof(Form).IsAssignableFrom(destinationType))
            {
                MessageBox.Show(this, "The " + target + " page is not available yet.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Form destination = null;
            if (clientId <= 0)
            {
                foreach (Form openForm in Application.OpenForms)
                {
                    if (openForm != null && !openForm.IsDisposed && openForm.GetType().Name == typeName)
                    {
                        destination = openForm;
                        break;
                    }
                }
            }
            try
            {
                if (destination == null)
                {
                    var arguments = target == "Print Orders" && clientId > 0
                        ? new object[] { currentUser, loginForm, clientId }
                        : new object[] { currentUser, loginForm };
                    destination = (Form)Activator.CreateInstance(destinationType, arguments);
                }
            }
            catch (Exception exception)
            {
                var cause = exception is System.Reflection.TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                MessageBox.Show(this, "The " + target + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var dashboard = destination as FrontDeskDashboardForm;
            if (dashboard != null) dashboard.ActivateDashboard();
            else
            {
                destination.Show();
                destination.WindowState = FormWindowState.Maximized;
                destination.BringToFront();
                destination.Activate();
            }
            Hide();
        }

        private void ReturnToLogin()
        {
            var openForms = new System.Collections.Generic.List<Form>();
            foreach (Form openForm in Application.OpenForms) openForms.Add(openForm);
            foreach (Form form in openForms)
            {
                if (form == null || form == loginForm || form.IsDisposed) continue;
                var formName = form.GetType().Name;
                if (form == this || formName.IndexOf("FrontDesk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    form.Text.IndexOf("Front Desk", StringComparison.OrdinalIgnoreCase) >= 0)
                    form.Close();
            }
            loginForm.Show();
            loginForm.Activate();
        }

        private void BuildClientPage()
        {
            editorFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            clientFirst = AddTextField("First Name", 205);
            clientMiddle = AddTextField("Middle Name", 205);
            clientLast = AddTextField("Last Name", 205);
            clientType = AddComboField("Account Type", 205, "Individual", "Business");
            clientTier = AddComboField("Client Tier", 205, "Standard");
            clientCompany = AddTextField("Company Name", 260);
            clientPhone = AddTextField("Contact Number", 205);
            clientEmail = AddTextField("Email Address", 260);
            clientAddress = AddTextField("Billing Address", 420);
            clientPoints = AddNumberField("Loyalty Points", 160, 0, 1000000, 0);

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(BuildClientPageHeader(), 0, 0);
            page.Controls.Add(BuildClientWorkspace(), 0, 1);
            pageHostPanel.Controls.Add(page);
            LoadClientDirectory();
        }

        private Control BuildClientPageHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  CLIENT PROFILES", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Client Profiles", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var add = ActionButton("＋  Add client", true);
            add.Size = new Size(132, 34);
            add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            add.Click += delegate { OpenClientEditor(false); };
            header.Controls.Add(add);
            header.Resize += delegate { add.Left = header.ClientSize.Width - add.Width; };
            return header;
        }

        private Control BuildClientMetrics()
        {
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 8) };
            for (var index = 0; index < 4; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var totals = SendApiRequest<ClientMetricsResponse>("GET", "api/frontdesk/client-profiles/metrics", null);
            clientTotalMetric = AddMetric(metrics, "Total clients", FormatCount(totals.Total), "All registered customers", 0);
            clientActiveMetric = AddMetric(metrics, "Active clients", FormatCount(totals.Active), "Current customer base", 1);
            clientNewMetric = AddMetric(metrics, "New this month", FormatCount(totals.NewThisMonth), "Recently added profiles", 2);
            AddMetric(metrics, "Archived clients", FormatCount(totals.Total - totals.Active), "Profiles retained", 3);
            return metrics;
        }

        private Label AddMetric(TableLayoutPanel metrics, string title, string value, string detail, int column)
        {
            var card = new BorderPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14) };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent });
            AddKpiBadge(card, title == "Active clients" ? "Active" : title == "Archived clients" ? "Pending" : "Complete");
            var valueLabel = new Label { Text = value, AutoSize = true, Location = new Point(18, 40), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 17F, FontStyle.Bold), BackColor = Color.Transparent };
            card.Controls.Add(valueLabel);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent });
            metrics.Controls.Add(card, column, 0);
            return valueLabel;
        }

        private void UpdateClientMetrics()
        {
            try
            {
                var values = SendApiRequest<ClientMetricsResponse>("GET", "api/frontdesk/client-profiles/metrics", null);
                if (clientTotalMetric != null) clientTotalMetric.Text = FormatCount(values.Total);
                if (clientActiveMetric != null) clientActiveMetric.Text = FormatCount(values.Active);
                if (clientNewMetric != null) clientNewMetric.Text = FormatCount(values.NewThisMonth);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, "Client metrics could not be refreshed. " + exception.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Control BuildClientWorkspace()
        {
            var workspace = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var directory = new BorderPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 0) };
            var directoryLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            directoryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            directoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            directoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            directoryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var directoryHeading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            directoryHeading.Controls.Add(new Label { Text = "Client directory", AutoSize = true, Location = new Point(0, 4), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            clientCountLabel = new Label { Text = "0 clients", AutoSize = true, Location = new Point(0, 4), ForeColor = Blue, BackColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7F, FontStyle.Bold), Padding = new Padding(8, 3, 8, 3) };
            directoryHeading.Controls.Add(clientCountLabel);
            directoryHeading.Resize += delegate { clientCountLabel.Left = directoryHeading.ClientSize.Width - clientCountLabel.Width - 2; };
            var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = true, Margin = Padding.Empty, Padding = Padding.Empty };
            clientSearchBox = new TextBox { Width = 270, Height = 29, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 4, 8, 0), AccessibleName = "Search client name, email or mobile" };
            SetPlaceholder(clientSearchBox, "Search name, email, or mobile...");
            clientSearchBox.TextChanged += delegate { LoadClientDirectory(); };
            clientDirectoryFilter = new ComboBox { Width = 128, Height = 29, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 4, 0, 0), AccessibleName = "Filter client status" };
            clientDirectoryFilter.Items.AddRange(new object[] { "Active clients", "Archived clients", "All clients" });
            clientDirectoryFilter.SelectedIndex = 0;
            clientDirectoryFilter.SelectedIndexChanged += delegate { LoadClientDirectory(); };
            tools.Controls.Add(clientSearchBox);
            tools.Controls.Add(clientDirectoryFilter);
            clientGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 32, RowTemplate = { Height = 42 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            clientGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Client", DataPropertyName = "DisplayName", HeaderText = "CLIENT / CONTACT", FillWeight = 150, MinimumWidth = 150 });
            clientGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientType", DataPropertyName = "ClientType", HeaderText = "TYPE", FillWeight = 70, MinimumWidth = 70 });
            clientGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TierName", DataPropertyName = "TierName", HeaderText = "CLIENT TIER", FillWeight = 75, MinimumWidth = 82, Visible = SubscriptionFeatureGate.CanUseActions });
            clientGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "LastOrder", DataPropertyName = "LastOrder", HeaderText = "LAST ORDER", FillWeight = 85, MinimumWidth = 78, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            clientGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "OrderCount", DataPropertyName = "OrderCount", HeaderText = "ORDERS", FillWeight = 50, MinimumWidth = 56 });
            clientGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientStatus", DataPropertyName = "ClientStatus", HeaderText = "STATUS", FillWeight = 60, MinimumWidth = 68 });
            StyleGrid(clientGrid, false);
            AddDetailsActionColumn(clientGrid, "ClientDetails", "View details →", "Client profile details");
            clientGrid.CellClick += ClientDirectoryCellClick;
            clientGrid.CellPainting += ClientDirectoryCellPainting;
            clientGrid.SelectionChanged += ClientSelectionChanged;
            directoryLayout.Controls.Add(directoryHeading, 0, 0);
            directoryLayout.Controls.Add(tools, 0, 1);
            directoryLayout.Controls.Add(clientGrid, 0, 2);
            directory.Controls.Add(directoryLayout);
            workspace.Controls.Add(directory, 0, 0);
            workspace.Controls.Add(BuildClientProfileCard(), 1, 0);
            return workspace;
        }

        private Control BuildClientProfileCard()
        {
            var card = new BorderPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            header.Controls.Add(new Label { Text = "CLIENT PROFILE", AutoSize = true, Location = new Point(0, 7), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            clientEditButton = ActionButton("Edit profile", false);
            clientEditButton.Size = new Size(86, 28);
            clientEditButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            clientEditButton.Click += delegate { OpenClientEditor(true); };
            header.Controls.Add(clientEditButton);
            clientProfileStatus = new Label { Text = string.Empty, AutoSize = true, Location = new Point(0, 5), ForeColor = Color.FromArgb(22, 101, 52), Font = new Font("Segoe UI", 7F, FontStyle.Bold), BackColor = Color.FromArgb(220, 252, 231), Padding = new Padding(7, 2, 7, 2), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            header.Controls.Add(clientProfileStatus);
            header.Resize += delegate
            {
                clientEditButton.Left = header.ClientSize.Width - clientEditButton.Width;
                clientProfileStatus.Left = Math.Max(0, clientEditButton.Left - clientProfileStatus.Width - 8);
            };

            var identity = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            clientProfileName = new Label { Text = "Select a client", AutoSize = false, Location = new Point(0, 4), Size = new Size(250, 30), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 15F, FontStyle.Bold), BackColor = Color.Transparent, AutoEllipsis = true };
            clientProfileCode = new Label { Text = "Choose a record from the directory", AutoSize = false, Location = new Point(0, 37), Size = new Size(250, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, AutoEllipsis = true };
            clientProfileType = new Label { Text = string.Empty, AutoSize = false, Location = new Point(0, 58), Size = new Size(250, 18), ForeColor = Blue, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, AutoEllipsis = true };
            clientProfileSince = new Label { Text = "—", AutoSize = false, Location = new Point(0, 78), Size = new Size(270, 16), ForeColor = Muted, Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, AutoEllipsis = true };
            identity.Controls.Add(clientProfileName);
            identity.Controls.Add(clientProfileCode);
            identity.Controls.Add(clientProfileType);
            identity.Controls.Add(clientProfileSince);

            var details = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.White, Padding = new Padding(0, 8, 0, 4), Margin = Padding.Empty };
            clientProfileEmail = AddProfileDetail(details, "EMAIL ADDRESS", "—");
            clientProfilePhone = AddProfileDetail(details, "MOBILE NUMBER", "—");
            clientProfileAddress = AddProfileDetail(details, "BILLING ADDRESS", "—");
            clientProfileLoyalty = AddProfileDetail(details, "LOYALTY POINTS", "—");
            if (clientProfileLoyalty.Parent != null) clientProfileLoyalty.Parent.Visible = SubscriptionFeatureGate.CanUseActions;

            var archiveHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            clientArchiveButton = ActionButton("Archive profile", false);
            clientArchiveButton.Dock = DockStyle.Fill;
            clientArchiveButton.Click += delegate { ToggleSelectedClientArchive(); };
            archiveHost.Controls.Add(clientArchiveButton);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            clientOrderButton = ActionButton("New order", true);
            clientOrderButton.Dock = DockStyle.Fill;
            clientOrderButton.Margin = new Padding(0, 0, 4, 0);
            clientOrderButton.Click += delegate { StartOrderForSelectedClient(); };
            clientHistoryButton = ActionButton("View order history", false);
            clientHistoryButton.Dock = DockStyle.Fill;
            clientHistoryButton.Margin = new Padding(4, 0, 0, 0);
            clientHistoryButton.Click += delegate { ShowSelectedClientOrderHistory(); };
            actions.Controls.Add(clientOrderButton, 0, 0);
            actions.Controls.Add(clientHistoryButton, 1, 0);
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(identity, 0, 1);
            layout.Controls.Add(details, 0, 2);
            layout.Controls.Add(archiveHost, 0, 3);
            layout.Controls.Add(actions, 0, 4);
            card.Controls.Add(layout);
            SetClientActionsEnabled(false);
            return card;
        }

        private Label AddProfileDetail(Control parent, string title, string value)
        {
            var panel = new Panel { Width = 300, Height = 56, Margin = new Padding(0, 0, 0, 2), BackColor = Color.White };
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 1), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F, FontStyle.Bold), BackColor = Color.Transparent });
            var label = new Label { Text = value, AutoSize = false, Location = new Point(0, 19), Size = new Size(280, 30), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, AutoEllipsis = true };
            panel.Controls.Add(label);
            parent.Controls.Add(panel);
            return label;
        }

        private void LoadClientDirectory()
        {
            if (clientGrid == null || clientGrid.IsDisposed || clientGrid.Disposing || clientDirectoryFilter == null || clientDirectoryFilter.IsDisposed) return;
            try
            {
                var search = clientSearchBox == null ? string.Empty : clientSearchBox.Text;
                var url = "api/frontdesk/client-profiles/directory?search=" + Uri.EscapeDataString(search) + "&status=" + clientDirectoryFilter.SelectedIndex.ToString(CultureInfo.InvariantCulture);
                var visible = ToClientTable(SendApiRequest<ClientDirectoryRecord[]>("GET", url, null));
                loadingSelection = true;
                clientGrid.SuspendLayout();
                try
                {
                    clientGrid.DataSource = visible;
                    if (clientGrid.Columns["ClientId"] != null) clientGrid.Columns["ClientId"].Visible = false;
                    foreach (var column in new[] { "FirstName", "MiddleName", "LastName", "FullName", "CompanyName", "ContactNumber", "Phone", "EmailAddress", "Email", "Address", "LoyaltyPoints", "IsActive", "CreatedAt", "ClientCode" })
                        if (clientGrid.Columns[column] != null) clientGrid.Columns[column].Visible = false;
                    if (clientCountLabel != null) clientCountLabel.Text = visible.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " clients";
                }
                finally
                {
                    clientGrid.ResumeLayout(true);
                    loadingSelection = false;
                }
                selectedClientId = 0;
                if (clientGrid.Rows.Count > 0)
                {
                    clientGrid.Rows[0].Selected = true;
                    ClientSelectionChanged(clientGrid, EventArgs.Empty);
                }
                else
                {
                    UpdateClientProfile(null);
                    SetClientActionsEnabled(false);
                }
            }
            catch (Exception ex)
            {
                loadingSelection = false;
                MessageBox.Show(this, "Client records could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClientDirectoryCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var column = clientGrid.Columns[e.ColumnIndex].Name;
            if (column != "Client" && column != "ClientStatus") return;
            e.PaintBackground(e.CellBounds, true);
            var view = clientGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            var isSelected = clientGrid.Rows[e.RowIndex].Selected;
            if (column == "Client")
            {
                var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, 17);
                using (var bold = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, GetText(row, "DisplayName"), bold, rect, isSelected ? Blue : Color.FromArgb(30, 41, 59), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                rect.Y += 17;
                using (var regular = new Font("Segoe UI", 6.5F))
                    TextRenderer.DrawText(e.Graphics, GetText(row, "EmailAddress"), regular, rect, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else
            {
                var status = GetText(row, "ClientStatus");
                var active = status == "Active";
                var pill = new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + 10, Math.Min(e.CellBounds.Width - 10, 52), 20);
                using (var path = RoundedPath(pill, 9))
                using (var fill = new SolidBrush(active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249))) e.Graphics.FillPath(fill, path);
                using (var statusFont = new Font("Segoe UI", 6.5F, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, status, statusFont, pill, active ? Color.FromArgb(21, 128, 61) : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            e.Handled = true;
        }

        private void ClientDirectoryCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || clientGrid.Columns[e.ColumnIndex].Name != "ClientDetails") return;
            var view = clientGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view != null) ShowClientDetails(view.Row);
        }

        private void ClientSelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow();
            if (row == null || loadingSelection) return;
            selectedClientId = GetInt(row, "ClientId");
            PopulateClientEditor(row);
            UpdateClientProfile(row);
            SetClientActionsEnabled(true);
            if (clientOrderButton != null) clientOrderButton.Enabled = Convert.ToBoolean(row["IsActive"]);
        }

        private void UpdateClientProfile(DataRow row)
        {
            if (clientProfileName == null) return;
            if (row == null)
            {
                clientProfileName.Text = "Select a client";
                clientProfileCode.Text = "Choose a record from the directory";
                clientProfileType.Text = string.Empty;
                clientProfileStatus.Text = string.Empty;
                clientProfileSince.Text = "—";
                clientProfileEmail.Text = "—";
                clientProfilePhone.Text = "—";
                clientProfileAddress.Text = "—";
                clientProfileLoyalty.Text = "—";
                return;
            }
            var companyName = GetText(row, "CompanyName");
            var active = GetBoolean(row, "IsActive");
            var customerSince = GetDateTime(row, "CreatedAt");
            clientProfileName.Text = string.IsNullOrWhiteSpace(companyName) ? GetText(row, "DisplayName") : companyName;
            clientProfileCode.Text = GetText(row, "ClientCode") + "  ·  " + (string.IsNullOrWhiteSpace(companyName) ? "Individual account" : "Business account");
            clientProfileType.Text = GetText(row, "DisplayName");
            clientProfileStatus.Text = active ? "Active" : "Archived";
            clientProfileStatus.ForeColor = active ? Color.FromArgb(22, 101, 52) : Muted;
            clientProfileStatus.BackColor = active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
            if (clientEditButton != null && !clientEditButton.IsDisposed && clientProfileStatus.Parent != null) clientProfileStatus.Left = Math.Max(0, clientEditButton.Left - clientProfileStatus.Width - 8);
            clientProfileSince.Text = customerSince.HasValue ? "Customer since " + customerSince.Value.ToString("MMMM yyyy", CultureInfo.CurrentCulture) : "—";
            clientProfileEmail.Text = EmptyAsNotProvided(GetText(row, "EmailAddress"));
            clientProfilePhone.Text = EmptyAsNotProvided(GetText(row, "ContactNumber"));
            clientProfileAddress.Text = EmptyAsNotProvided(GetText(row, "Address"));
            clientProfileLoyalty.Text = GetText(row, "TierName") + " tier · " + GetInt(row, "LoyaltyPoints").ToString("N0", CultureInfo.CurrentCulture) + " points";
            clientArchiveButton.Text = active ? "Archive profile" : "Restore profile";
        }

        private void SetClientActionsEnabled(bool enabled)
        {
            if (clientEditButton != null) clientEditButton.Enabled = enabled;
            if (clientArchiveButton != null) clientArchiveButton.Enabled = enabled;
            if (clientOrderButton != null) clientOrderButton.Enabled = enabled;
            if (clientHistoryButton != null) clientHistoryButton.Enabled = enabled;
        }

        private void OpenClientEditor(bool editing)
        {
            if (editing && selectedClientId == 0) { WarnSelectClient(); return; }
            try { LoadClientTiers(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Client tiers could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var row = editing ? SelectedDataRow() : null;
            if (editing && row == null) return;
            if (editing) PopulateClientEditor(row);
            else
            {
                ResetEditorInputs();
                clientPoints.Value = 0;
            }
            ShowClientEditorDialog(editing);
        }

        private void PopulateClientEditor(DataRow row)
        {
            if (row == null) return;
            clientFirst.Text = GetText(row, "FirstName");
            clientMiddle.Text = GetText(row, "MiddleName");
            clientLast.Text = GetText(row, "LastName");
            clientCompany.Text = GetText(row, "CompanyName");
            clientPhone.Text = GetText(row, "ContactNumber");
            clientEmail.Text = GetText(row, "EmailAddress");
            clientAddress.Text = GetText(row, "Address");
            SetNumber(clientPoints, row, "LoyaltyPoints");
            clientType.SelectedIndex = string.Equals(GetText(row, "ClientType"), "Business", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            clientTier.SelectedValue = GetInt(row, "TierId");
            if (clientTier.SelectedIndex < 0) clientTier.SelectedValue = 0;
            UpdateCompanyNameAvailability();
        }

        private void ShowClientEditorDialog(bool editing)
        {
            var inputs = new Control[] { clientFirst, clientMiddle, clientLast, clientType, clientCompany, clientPhone, clientEmail, clientPoints, clientAddress, clientTier };
            var fieldPanels = new Panel[inputs.Length];
            for (var index = 0; index < inputs.Length; index++) fieldPanels[index] = inputs[index].Parent as Panel;
            var title = editing ? "Edit client profile" : "Add client";
            using (var dialog = new Form { Text = title, ClientSize = new Size(740, 540), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                    if (!editing) clientType.SelectedIndex = 0;
                    clientPoints.ReadOnly = true;
                    clientPoints.Enabled = editing;
                    UpdateCompanyNameAvailability();
                var heading = new Label { Text = title, AutoSize = true, Location = new Point(28, 22), ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent };
                var subtitle = new Label { Text = "Complete all required fields below to keep customer records accurate.", AutoSize = true, Location = new Point(28, 56), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent };
                var card = new BorderPanel { Location = new Point(28, 92), Size = new Size(684, 392), Radius = 12, BackColor = Canvas, BorderColor = Border, Padding = Padding.Empty, AutoScroll = false };
                dialog.Controls.Add(heading);
                dialog.Controls.Add(subtitle);
                dialog.Controls.Add(card);

                ConfigureClientEditorField(clientFirst, "First Name *", 24, 20, 200);
                ConfigureClientEditorField(clientMiddle, "Middle Name", 242, 20, 200);
                ConfigureClientEditorField(clientLast, "Last Name *", 460, 20, 200);
                    ConfigureClientEditorField(clientType, "Account Type *", 24, 92, 310);
                    ConfigureClientEditorField(clientCompany, "Company Name", 350, 92, 310);
                    ConfigureClientEditorField(clientPhone, "Contact Number *", 24, 164, 310);
                    ConfigureClientEditorField(clientEmail, "Email Address *", 350, 164, 310);
                    ConfigureClientEditorField(clientPoints, "Loyalty Points", 24, 236, 310);
                    ConfigureClientEditorField(clientAddress, "Billing Address *", 350, 236, 310);
                    ConfigureClientEditorField(clientTier, "Client Tier", 24, 308, 310);
                    if (!SubscriptionFeatureGate.CanUseActions)
                    {
                        clientPoints.Visible = false;
                        clientTier.Visible = false;
                        if (clientPoints.Parent != null) clientPoints.Parent.Visible = false;
                        if (clientTier.Parent != null) clientTier.Parent.Visible = false;
                    }
                    foreach (Panel panel in fieldPanels)
                        if (panel != null && (editing || panel != clientPoints.Parent)
                            && (SubscriptionFeatureGate.CanUseActions || panel != clientPoints.Parent && panel != clientTier.Parent)) card.Controls.Add(panel);
                    clientType.SelectedIndexChanged -= ClientTypeChanged;
                    clientType.SelectedIndexChanged += ClientTypeChanged;
                    UpdateCompanyNameAvailability();

                var cancelButton = ActionButton("Cancel", false);
                cancelButton.Location = new Point(472, 502);
                cancelButton.Size = new Size(104, 38);
                cancelButton.DialogResult = DialogResult.Cancel;
                var saveButton = ActionButton(editing ? "Save changes" : "Save client", true);
                saveButton.Location = new Point(588, 502);
                saveButton.Size = new Size(124, 38);
                saveButton.Click += delegate
                {
                    var input = GetClientInput();
                    var apiInput = ToApiRequest(input);
                    var validationUrl = "api/frontdesk/client-profiles/validate?ignoredClientId=" + (editing ? selectedClientId : 0).ToString(CultureInfo.InvariantCulture);
                    var validation = SendApiRequest<ClientValidationResponse>("POST", validationUrl, apiInput);
                    if (!validation.IsValid)
                    {
                        MarkInvalidField(validation.Field);
                        MessageBox.Show(dialog, validation.Message, "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (validation.Duplicate)
                    {
                        MessageBox.Show(dialog, "A client with the same name, email, or contact number already exists.", "Duplicate Client Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    if (MessageBox.Show(dialog, "Are you sure you want to save this client profile?", "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        var saveMethod = editing ? "PUT" : "POST";
                        var saveUrl = "api/frontdesk/client-profiles" + (editing ? "/" + selectedClientId.ToString(CultureInfo.InvariantCulture) : string.Empty);
                        SendApiRequest<ClientMutationResponse>(saveMethod, saveUrl, apiInput);
                        if (!editing)
                        {
                            clientSearchBox.Clear();
                            clientDirectoryFilter.SelectedIndex = 0;
                        }
                        LoadClientDirectory();
                        UpdateClientMetrics();
                        MessageBox.Show(dialog, "The client profile was saved successfully.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(dialog, "The client profile could not be saved. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                dialog.Controls.Add(cancelButton);
                dialog.Controls.Add(saveButton);
                dialog.AcceptButton = saveButton;
                dialog.CancelButton = cancelButton;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, title, "Complete all required fields below to keep customer records accurate.");
                try { dialog.ShowDialog(this); }
                finally
                {
                    clientType.SelectedIndexChanged -= ClientTypeChanged;
                    foreach (Panel panel in fieldPanels)
                    {
                        if (panel == null) continue;
                        if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                        editorFlow.Controls.Add(panel);
                    }
                }
            }
        }

        private void ClientTypeChanged(object sender, EventArgs e)
        {
            UpdateCompanyNameAvailability();
        }

        private void UpdateCompanyNameAvailability()
        {
            if (clientType == null || clientCompany == null) return;
            var isBusiness = string.Equals(Convert.ToString(clientType.SelectedItem), "Business", StringComparison.OrdinalIgnoreCase);
            clientCompany.Enabled = isBusiness;
            if (!isBusiness) clientCompany.Clear();
            var panel = clientCompany.Parent as Panel;
            if (panel != null)
                foreach (Control child in panel.Controls)
                {
                    var label = child as Label;
                    if (label != null) label.Text = isBusiness ? "Company Name *" : "Company Name";
                }
        }

        private void ConfigureClientEditorField(Control input, string labelText, int x, int y, int width)
        {
            var panel = input.Parent as Panel;
            if (panel == null) return;
            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, 58);
            panel.Margin = Padding.Empty;
            panel.Padding = Padding.Empty;
            panel.BackColor = Canvas;
            foreach (Control child in panel.Controls)
            {
                var label = child as Label;
                if (label == null) continue;
                label.Text = labelText;
                label.Dock = DockStyle.None;
                label.Location = Point.Empty;
                label.Size = new Size(width, 18);
                label.ForeColor = Color.FromArgb(51, 65, 85);
                label.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
            input.Dock = DockStyle.None;
            input.Location = new Point(0, 22);
            var textBox = input as TextBox;
            if (textBox != null) textBox.AutoSize = false;
            input.Size = new Size(width, 34);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            input.Font = new Font("Segoe UI", 9.5F);
            input.BackColor = Color.White;
        }

        private ClientProfileInput GetClientInput()
        {
            return new ClientProfileInput
            {
                FirstName = clientFirst.Text,
                MiddleName = clientMiddle.Text,
                LastName = clientLast.Text,
                CompanyName = clientCompany.Text,
                ClientType = Convert.ToString(clientType.SelectedItem),
                Phone = clientPhone.Text,
                Email = clientEmail.Text,
                Address = clientAddress.Text,
                Points = (int)clientPoints.Value,
                TierId = Convert.ToInt32(clientTier.SelectedValue, CultureInfo.InvariantCulture)
            };
        }

        private ClientProfileRequest ToApiRequest(ClientProfileInput input)
        {
            return new ClientProfileRequest
            {
                FirstName = input.FirstName,
                MiddleName = input.MiddleName,
                LastName = input.LastName,
                CompanyName = input.CompanyName,
                ClientType = input.ClientType,
                ContactNumber = input.Phone,
                EmailAddress = input.Email,
                Address = input.Address,
                LoyaltyPoints = input.Points,
                TierId = input.TierId
            };
        }

        private T SendApiRequest<T>(string method, string relativeUrl, object body)
        {
            var baseUri = LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, relativeUrl.TrimStart('/')));
            request.Method = method;
            request.Accept = "application/json";
            request.ContentType = "application/json; charset=utf-8";
            request.Headers["X-Company-Id"] = companyId.ToString(CultureInfo.InvariantCulture);
            request.Headers["X-Staff-User-Id"] = staffUserId.ToString(CultureInfo.InvariantCulture);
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

        private static DataTable ToClientTable(IList<ClientDirectoryRecord> clients)
        {
            var table = new DataTable();
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("ClientCode", typeof(string));
            table.Columns.Add("FirstName", typeof(string));
            table.Columns.Add("MiddleName", typeof(string));
            table.Columns.Add("LastName", typeof(string));
            table.Columns.Add("FullName", typeof(string));
            table.Columns.Add("DisplayName", typeof(string));
            table.Columns.Add("CompanyName", typeof(string));
            table.Columns.Add("ContactNumber", typeof(string));
            table.Columns.Add("Phone", typeof(string));
            table.Columns.Add("EmailAddress", typeof(string));
            table.Columns.Add("Email", typeof(string));
            table.Columns.Add("Address", typeof(string));
            table.Columns.Add("LoyaltyPoints", typeof(int));
            table.Columns.Add("TierId", typeof(int));
            table.Columns.Add("TierName", typeof(string));
            table.Columns.Add("IsActive", typeof(bool));
            table.Columns.Add("CreatedAt", typeof(DateTime));
            table.Columns.Add("ClientType", typeof(string));
            table.Columns.Add("LastOrder", typeof(DateTime));
            table.Columns.Add("OrderCount", typeof(int));
            table.Columns.Add("ClientStatus", typeof(string));
            if (clients == null) return table;
            foreach (var client in clients)
                table.Rows.Add(client.ClientId, client.ClientCode ?? string.Empty, client.FirstName ?? string.Empty, client.MiddleName ?? string.Empty, client.LastName ?? string.Empty,
                    client.DisplayName ?? string.Empty, client.DisplayName ?? string.Empty, client.CompanyName ?? string.Empty, client.ContactNumber ?? string.Empty, client.ContactNumber ?? string.Empty,
                    client.EmailAddress ?? string.Empty, client.EmailAddress ?? string.Empty, client.Address ?? string.Empty, client.LoyaltyPoints, client.TierId, client.TierName ?? "Standard", client.IsActive,
                    client.CreatedAt.HasValue ? (object)client.CreatedAt.Value : DBNull.Value, client.ClientType ?? string.Empty,
                    client.LastOrder.HasValue ? (object)client.LastOrder.Value : DBNull.Value, client.OrderCount, client.ClientStatus ?? string.Empty);
            return table;
        }

        private static DataTable ToOrderHistoryTable(IList<ClientOrderRecord> orders)
        {
            var table = new DataTable();
            table.Columns.Add("PrintOrderId", typeof(int));
            table.Columns.Add("TicketNumber", typeof(string));
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("MaterialId", typeof(int));
            table.Columns.Add("ClientName", typeof(string));
            table.Columns.Add("DisplayName", typeof(string));
            table.Columns.Add("MaterialName", typeof(string));
            table.Columns.Add("MaterialType", typeof(string));
            table.Columns.Add("ProductCategory", typeof(string));
            table.Columns.Add("WidthInches", typeof(decimal));
            table.Columns.Add("HeightInches", typeof(decimal));
            table.Columns.Add("Quantity", typeof(int));
            table.Columns.Add("ArtworkNotes", typeof(string));
            table.Columns.Add("Status", typeof(string));
            table.Columns.Add("Subtotal", typeof(decimal));
            table.Columns.Add("DiscountAmount", typeof(decimal));
            table.Columns.Add("TotalAmount", typeof(decimal));
            table.Columns.Add("PaymentStatus", typeof(string));
            table.Columns.Add("DueDate", typeof(DateTime));
            table.Columns.Add("CreatedAt", typeof(DateTime));
            if (orders == null) return table;
            foreach (var order in orders)
                table.Rows.Add(order.PrintOrderId, order.TicketNumber ?? string.Empty, order.ClientId, order.MaterialId, order.ClientName ?? string.Empty, order.ClientName ?? string.Empty,
                    order.MaterialName ?? string.Empty, order.MaterialName ?? string.Empty, order.ProductCategory ?? string.Empty, order.WidthInches, order.HeightInches, order.Quantity,
                    order.ArtworkNotes ?? string.Empty, order.Status ?? string.Empty, order.Subtotal, order.DiscountAmount, order.TotalAmount, order.PaymentStatus ?? string.Empty,
                    order.DueDate.HasValue ? (object)order.DueDate.Value : DBNull.Value, order.CreatedAt.HasValue ? (object)order.CreatedAt.Value : DBNull.Value);
            return table;
        }

        private static int GetCompanyId(DataRow row)
        {
            if (row == null || row.Table == null || !row.Table.Columns.Contains("CompanyId") || row.IsNull("CompanyId")) return 1;
            int value;
            return int.TryParse(Convert.ToString(row["CompanyId"], CultureInfo.InvariantCulture), out value) && value > 0 ? value : 1;
        }

        private static string GetText(DataRow row, string column)
        {
            return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column)
                ? string.Empty
                : Convert.ToString(row[column], CultureInfo.CurrentCulture);
        }

        private static int GetInt(DataRow row, string column)
        {
            return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column)
                ? 0
                : Convert.ToInt32(row[column], CultureInfo.CurrentCulture);
        }

        private static bool GetBoolean(DataRow row, string column)
        {
            return row != null && row.Table != null && row.Table.Columns.Contains(column) && !row.IsNull(column) && Convert.ToBoolean(row[column], CultureInfo.CurrentCulture);
        }

        private static DateTime? GetDateTime(DataRow row, string column)
        {
            return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? (DateTime?)null : Convert.ToDateTime(row[column], CultureInfo.CurrentCulture);
        }

        private static string EmptyAsNotProvided(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "Not provided" : value;
        }

        private static string FormatCount(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }

        private void MarkInvalidField(string field)
        {
            Control input = null;
            if (field == "FirstName") input = clientFirst;
            else if (field == "LastName") input = clientLast;
            else if (field == "CompanyName") input = clientCompany;
            else if (field == "Phone") input = clientPhone;
            else if (field == "Email") input = clientEmail;
            else if (field == "Address") input = clientAddress;
            else if (field == "Points") input = clientPoints;
            if (input == null) return;
            input.BackColor = Color.FromArgb(254, 226, 226);
            input.Focus();
        }

        private void ToggleSelectedClientArchive()
        {
            var row = SelectedDataRow();
            if (row == null || selectedClientId == 0) { WarnSelectClient(); return; }
            try
            {
                var archived = !Convert.ToBoolean(row["IsActive"]);
                var action = archived ? "restore" : "archive";
                if (MessageBox.Show(this, "Are you sure you want to " + action + " this client profile? Client orders and history will be preserved.", "Confirm " + action, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                SendApiRequest<ClientMutationResponse>("PUT", "api/frontdesk/client-profiles/" + selectedClientId.ToString(CultureInfo.InvariantCulture) + "/archive", new ArchiveClientRequest { Archived = !archived });
                LoadClientDirectory();
                UpdateClientMetrics();
                MessageBox.Show(this, "The client profile was " + (archived ? "restored" : "archived") + " successfully.", "Profile updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The client profile could not be updated. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StartOrderForSelectedClient()
        {
            if (selectedClientId == 0) { WarnSelectClient(); return; }
            var row = SelectedDataRow();
            if (row == null || !Convert.ToBoolean(row["IsActive"])) return;
            Navigate("Print Orders", selectedClientId);
        }

        private void ShowSelectedClientOrderHistory()
        {
            if (selectedClientId == 0) { WarnSelectClient(); return; }
            var row = SelectedDataRow();
            if (row == null) return;
            try
            {
                var history = ToOrderHistoryTable(SendApiRequest<ClientOrderRecord[]>("GET", "api/frontdesk/client-profiles/" + selectedClientId.ToString(CultureInfo.InvariantCulture) + "/orders", null));
                using (var dialog = new Form { Text = "Order history · " + GetText(row, "DisplayName"), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(740, 520), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
                {
                    var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Padding = new Padding(18), Margin = Padding.Empty };
                    layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                    layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                    layout.Controls.Add(SectionHeading("Order history", GetText(row, "DisplayName") + "  ·  " + history.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " orders", 16F, Blue), 0, 0);
                    var card = new BorderPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = Padding.Empty };
                    var historyGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Vertical, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 46 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal };
                    historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "ORDER TICKET", FillWeight = 18, MinimumWidth = 120 });
                    historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductCategory", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 26, MinimumWidth = 150 });
                    historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", DataPropertyName = "Quantity", HeaderText = "QTY", FillWeight = 8, MinimumWidth = 54, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } });
                    historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TotalAmount", DataPropertyName = "TotalAmount", HeaderText = "ORDER TOTAL", FillWeight = 16, MinimumWidth = 105, DefaultCellStyle = { Format = "'PHP' #,##0.00", Alignment = DataGridViewContentAlignment.MiddleRight } });
                    historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 15, MinimumWidth = 90 });
                    historyGrid.Columns.Add(new DataGridViewLinkColumn { Name = "HistoryDetails", HeaderText = "ACTION", Text = "View details →", UseColumnTextForLinkValue = true, FillWeight = 17, MinimumWidth = 110, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight, ForeColor = Blue, SelectionForeColor = Blue, BackColor = Color.White, SelectionBackColor = GridSelection, Padding = new Padding(4, 0, 12, 0), Font = new Font("Segoe UI", 9F, FontStyle.Bold) } });
                    StyleGrid(historyGrid, false);
                    historyGrid.RowTemplate.Height = 46;
                    historyGrid.DataSource = history;
                    historyGrid.CellClick += delegate(object sender, DataGridViewCellEventArgs e)
                    {
                        if (e.RowIndex < 0 || e.ColumnIndex < 0 || historyGrid.Columns[e.ColumnIndex].Name != "HistoryDetails") return;
                        var view = historyGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
                        if (view != null) ShowOrderDetails(view.Row);
                    };
                    card.Controls.Add(historyGrid);
                    layout.Controls.Add(card, 0, 1);
                    var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Canvas, Padding = new Padding(0, 6, 0, 0), Margin = Padding.Empty };
                    var close = ActionButton("Close", false);
                    close.Size = new Size(104, 36);
                    close.DialogResult = DialogResult.Cancel;
                    footer.Controls.Add(close);
                    layout.Controls.Add(footer, 0, 2);
                    dialog.Controls.Add(layout);
                    dialog.CancelButton = close;
                    dialog.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Order history could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowClientDetails(DataRow row)
        {
            if (row == null || row.Table == null) return;
            selectedClientId = GetInt(row, "ClientId");
            var fullName = GetText(row, "DisplayName");
            var since = GetDateTime(row, "CreatedAt");
            var customerSince = since.HasValue ? "Customer since " + since.Value.ToString("MMMM yyyy", CultureInfo.CurrentCulture) : "Customer since date unavailable";
            using (var dialog = new Form { Text = "Client profile details", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(740, 520), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var card = new BorderPanel { Location = new Point(28, 92), Size = new Size(744, 410), Radius = 10, BackColor = Color.White, BorderColor = Border, Padding = new Padding(20) };
                AddProfileBadge(card, GetText(row, "ClientCode"), 20, 20, Color.FromArgb(241, 245, 249), Navy);
                AddProfileBadge(card, GetText(row, "ClientType"), 168, 20, Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
                var active = GetBoolean(row, "IsActive");
                AddProfileBadge(card, active ? "Active" : "Archived", 316, 20, active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249), active ? Color.FromArgb(22, 101, 52) : Muted);
                AddProfileInfoCard(card, "CONTACT", "Email", EmptyAsNotProvided(GetText(row, "EmailAddress")), "Phone", EmptyAsNotProvided(GetText(row, "ContactNumber")), 20, 72, 336, 126);
                AddProfileInfoCard(card, "BILLING", "Company", EmptyAsNotProvided(GetText(row, "CompanyName")), "Address", EmptyAsNotProvided(GetText(row, "Address")), 368, 72, 336, 126);
                AddProfileMetric(card, "TOTAL ORDERS", GetInt(row, "OrderCount").ToString("N0", CultureInfo.CurrentCulture), 20, 218, 336);
                AddProfileMetric(card, "LOYALTY POINTS", GetInt(row, "LoyaltyPoints").ToString("N0", CultureInfo.CurrentCulture), 368, 218, 336);
                var close = ActionButton("Close", false);
                close.Location = new Point(652, 542);
                close.Size = new Size(104, 38);
                close.DialogResult = DialogResult.Cancel;
                var edit = ActionButton("Edit Profile", true);
                edit.Location = new Point(520, 542);
                edit.Size = new Size(120, 38);
                edit.Click += delegate { dialog.DialogResult = DialogResult.OK; dialog.Close(); };
                dialog.Controls.Add(card);
                dialog.Controls.Add(close);
                dialog.Controls.Add(edit);
                dialog.CancelButton = close;
                dialog.AcceptButton = edit;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, fullName, customerSince);
                if (dialog.ShowDialog(this) == DialogResult.OK) OpenClientEditor(true);
            }
        }

        private static void AddProfileBadge(Control parent, string text, int x, int y, Color fill, Color fore)
        {
            var badge = new Label { Text = string.IsNullOrWhiteSpace(text) ? "Not available" : text, Location = new Point(x, y), Size = new Size(136, 30), BackColor = fill, ForeColor = fore, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(6, 0, 6, 0), Tag = "FrontDeskModalBadge" };
            parent.Controls.Add(badge);
        }

        private static void AddProfileInfoCard(Control parent, string title, string firstLabel, string firstValue, string secondLabel, string secondValue, int x, int y, int width, int height)
        {
            var panel = new BorderPanel { Location = new Point(x, y), Size = new Size(width, height), BackColor = Color.FromArgb(248, 250, 252), BorderColor = Border, Padding = new Padding(12) };
            panel.Controls.Add(new Label { Text = title, Location = new Point(12, 10), Size = new Size(width - 24, 16), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            panel.Controls.Add(new Label { Text = firstLabel.ToUpperInvariant(), Location = new Point(12, 34), Size = new Size(width - 24, 14), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
            panel.Controls.Add(new Label { Text = firstValue, Location = new Point(12, 50), Size = new Size(width - 24, 20), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true });
            panel.Controls.Add(new Label { Text = secondLabel.ToUpperInvariant(), Location = new Point(12, 74), Size = new Size(width - 24, 14), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
            panel.Controls.Add(new Label { Text = secondValue, Location = new Point(12, 90), Size = new Size(width - 24, 20), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true });
            parent.Controls.Add(panel);
        }

        private static void AddProfileMetric(Control parent, string title, string value, int x, int y, int width)
        {
            var panel = new BorderPanel { Location = new Point(x, y), Size = new Size(width, 112), BackColor = Color.White, BorderColor = Border, Padding = new Padding(16) };
            panel.Controls.Add(new Label { Text = title, Location = new Point(16, 16), Size = new Size(width - 32, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
            panel.Controls.Add(new Label { Text = value, Location = new Point(16, 42), Size = new Size(width - 32, 44), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            parent.Controls.Add(panel);
        }

        private void ShowOrderDetails(DataRow row)
        {
            if (row == null || row.Table == null) return;
            var ticket = GetText(row, "TicketNumber");
            var clientName = GetText(row, "ClientName");
            using (var dialog = new Form { Text = "Order details", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(740, 520), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var card = new BorderPanel { Location = new Point(28, 92), Size = new Size(744, 410), Radius = 10, BackColor = Color.White, BorderColor = Border, Padding = new Padding(20) };
                var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                for (var index = 0; index < 5; index++) fields.RowStyles.Add(new RowStyle(SizeType.Percent, 18F));
                fields.RowStyles.Add(new RowStyle(SizeType.Percent, 10F));
                AddOrderInfoField(fields, "Ticket Number", ticket, 0, 0, false);
                AddOrderInfoField(fields, "Client Name", clientName, 1, 0, false);
                AddOrderInfoField(fields, "Product Category", GetText(row, "ProductCategory"), 0, 1, false);
                AddOrderInfoField(fields, "Order Status", GetText(row, "Status"), 1, 1, true);
                AddOrderInfoField(fields, "Payment Status", GetText(row, "PaymentStatus"), 0, 2, true);
                AddOrderInfoField(fields, "Material", GetText(row, "MaterialName"), 1, 2, false);
                var dimensions = GetDecimal(row, "WidthInches").ToString("0.##", CultureInfo.CurrentCulture) + " × " + GetDecimal(row, "HeightInches").ToString("0.##", CultureInfo.CurrentCulture) + " in";
                AddOrderInfoField(fields, "Dimensions", dimensions, 0, 3, false);
                AddOrderInfoField(fields, "Quantity", GetText(row, "Quantity"), 1, 3, false);
                AddOrderInfoField(fields, "Due Date", FormatDetailDate(row, "DueDate"), 0, 4, false);
                AddOrderInfoField(fields, "Created At", FormatDetailDate(row, "CreatedAt"), 1, 4, false);
                var total = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(4, 4, 8, 2), BackColor = Color.FromArgb(248, 250, 252), BorderColor = Border, Padding = new Padding(12) };
                total.Controls.Add(new Label { Text = "TOTAL AMOUNT", Location = new Point(12, 12), Size = new Size(220, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
                total.Controls.Add(new Label { Text = "PHP " + GetDecimal(row, "TotalAmount").ToString("N2", CultureInfo.CurrentCulture), Location = new Point(12, 30), Size = new Size(620, 30), ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
                fields.Controls.Add(total, 0, 5);
                fields.SetColumnSpan(total, 2);
                card.Controls.Add(fields);
                var close = ActionButton("Close", false);
                close.Location = new Point(652, 542);
                close.Size = new Size(104, 38);
                close.DialogResult = DialogResult.Cancel;
                dialog.Controls.Add(card);
                dialog.Controls.Add(close);
                dialog.CancelButton = close;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Order details", ticket + " · " + clientName);
                dialog.ShowDialog(this);
            }
        }

        private static void AddOrderInfoField(TableLayoutPanel layout, string labelText, string value, int column, int row, bool status)
        {
            var field = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4, 4, 8, 2), BackColor = Color.White };
            field.Controls.Add(new Label { Text = labelText.ToUpperInvariant(), Location = Point.Empty, Size = new Size(280, 16), ForeColor = Muted, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true });
            var display = new Label { Text = string.IsNullOrWhiteSpace(value) ? "Not available" : value, Location = new Point(0, 20), Size = new Size(status ? 140 : 280, 24), ForeColor = Navy, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            if (status)
            {
                display.Padding = new Padding(8, 2, 8, 2);
                var positive = string.Equals(value, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Completed", StringComparison.OrdinalIgnoreCase);
                var negative = string.Equals(value, "Unpaid", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Overdue", StringComparison.OrdinalIgnoreCase);
                display.BackColor = positive ? Color.FromArgb(220, 252, 231) : negative ? Color.FromArgb(254, 226, 226) : Color.FromArgb(254, 243, 199);
                display.ForeColor = positive ? Color.FromArgb(22, 163, 74) : negative ? Color.FromArgb(220, 38, 38) : Color.FromArgb(217, 119, 6);
                display.Tag = "FrontDeskModalBadge";
            }
            field.Controls.Add(display);
            layout.Controls.Add(field, column, row);
        }

        private static string FormatDetailDate(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row.IsNull(column)) return "Not available";
            return Convert.ToDateTime(row[column], CultureInfo.CurrentCulture).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture);
        }

        private void WarnSelectClient()
        {
            MessageBox.Show(this, "Select a client record first.", "Select a client", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private DataRow SelectedDataRow()
        {
            if (clientGrid == null || clientGrid.SelectedRows.Count == 0 || !(clientGrid.SelectedRows[0].DataBoundItem is DataRowView)) return null;
            return ((DataRowView)clientGrid.SelectedRows[0].DataBoundItem).Row;
        }

        private void ResetEditorInputs()
        {
            clientFirst.Clear();
            clientMiddle.Clear();
            clientLast.Clear();
            clientCompany.Clear();
            clientType.SelectedIndex = 0;
            clientTier.SelectedValue = 0;
            clientPhone.Clear();
            clientEmail.Clear();
            clientAddress.Clear();
            clientPoints.Value = 0;
            foreach (Control input in new Control[] { clientFirst, clientMiddle, clientLast, clientCompany, clientPhone, clientEmail, clientAddress, clientPoints, clientTier }) input.BackColor = Color.White;
        }

        private void LoadClientTiers()
        {
            var tiers = SendApiRequest<ClientTierOption[]>("GET", "api/frontdesk/client-profiles/tiers", null);
            if (tiers == null || tiers.Length == 0) throw new InvalidOperationException("The active client tier list is empty.");
            var selectedTierId = clientTier.SelectedValue == null ? 0 : Convert.ToInt32(clientTier.SelectedValue, CultureInfo.InvariantCulture);
            clientTier.DataSource = tiers;
            clientTier.DisplayMember = "TierName";
            clientTier.ValueMember = "TierId";
            clientTier.SelectedValue = selectedTierId;
            if (clientTier.SelectedIndex < 0) clientTier.SelectedValue = 0;
        }

        private ComboBox AddComboField(string label, int width, params string[] choices)
        {
            var field = NewFieldPanel(label, width);
            var input = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            input.Items.AddRange(choices);
            if (input.Items.Count > 0) input.SelectedIndex = 0;
            field.Controls.Add(input);
            editorFlow.Controls.Add(field);
            return input;
        }

        private TextBox AddTextField(string label, int width)
        {
            var field = NewFieldPanel(label, width);
            var input = new TextBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(input, "Enter " + label.ToLowerInvariant() + "...");
            field.Controls.Add(input);
            editorFlow.Controls.Add(field);
            return input;
        }

        private NumericUpDown AddNumberField(string label, int width, decimal minimum, decimal maximum, int decimals)
        {
            var field = NewFieldPanel(label, width);
            var input = new NumericUpDown { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), Minimum = minimum, Maximum = maximum, DecimalPlaces = decimals, ThousandsSeparator = true, BorderStyle = BorderStyle.FixedSingle };
            field.Controls.Add(input);
            editorFlow.Controls.Add(field);
            return input;
        }

        private static Panel NewFieldPanel(string label, int width)
        {
            var panel = new Panel { Width = width, Height = 62, Margin = new Padding(0, 0, 10, 8), BackColor = Color.White, Padding = new Padding(0, 0, 0, 2) };
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 23, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            return panel;
        }

        private static void SetPlaceholder(TextBox input, string text)
        {
            if (input == null) return;
            if (input.IsHandleCreated) SendMessage(input.Handle, EmSetCueBanner, new IntPtr(1), text);
            else input.HandleCreated += delegate { SendMessage(input.Handle, EmSetCueBanner, new IntPtr(1), text); };
        }

        private static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", primary ? 9.5F : 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : SubtleBorder;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            return button;
        }

        private static void StyleGrid(DataGridView grid, bool compact)
        {
            grid.GridColor = GridDivider;
            grid.Font = new Font("Segoe UI", 8.5F);
            grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            grid.DefaultCellStyle.SelectionBackColor = GridSelection;
            grid.DefaultCellStyle.SelectionForeColor = Navy;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        }

        private static void AddDetailsActionColumn(DataGridView grid, string columnName, string text, string title)
        {
            if (grid == null || grid.Columns.Contains(columnName)) return;
            var action = new DataGridViewLinkColumn { Name = columnName, HeaderText = "ACTION", Text = text, UseColumnTextForLinkValue = true, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, FillWeight = 70, MinimumWidth = 105, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue };
            action.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            action.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            action.DefaultCellStyle.ForeColor = Blue;
            action.DefaultCellStyle.BackColor = Color.White;
            action.DefaultCellStyle.SelectionBackColor = GridSelection;
            action.DefaultCellStyle.SelectionForeColor = Blue;
            action.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            grid.Columns.Add(action);
        }

        private static Control SectionHeading(string title, string subtitle, float titleSize, Color titleColor)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(0) };
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 2), ForeColor = titleColor, Font = new Font("Segoe UI", titleSize, FontStyle.Bold) });
            return panel;
        }

        private void AddKpiBadge(Control card, string text)
        {
            var badge = new Label { Text = text, AutoSize = true, BackColor = Color.FromArgb(219, 234, 254), ForeColor = Blue, Font = new Font("Segoe UI", 6.5F, FontStyle.Bold), Padding = new Padding(7, 3, 7, 3), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            card.Controls.Add(badge);
            card.Resize += delegate { badge.Left = card.ClientSize.Width - badge.Width - 14; badge.Top = 13; };
            badge.Left = Math.Max(0, card.ClientSize.Width - badge.Width - 14);
            badge.Top = 13;
        }

        private void AttachWindowDrag(Control control)
        {
            if (control == null) return;
            control.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left || WindowState != FormWindowState.Normal) return;
                ReleaseCapture();
                SendWindowMessage(Handle, WmNcLButtonDown, HtCaption, IntPtr.Zero);
            };
        }

        private void NavButtonPaint(object sender, PaintEventArgs e)
        {
            var button = (Button)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(2, 2, button.Width - 5, button.Height - 5);
            using (var path = RoundedPath(rect, 9))
            using (var brush = new SolidBrush(button == activeNavButton ? Blue : button.BackColor))
            {
                e.Graphics.FillPath(brush, path);
                if (button == activeNavButton)
                    using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
            }
            TextRenderer.DrawText(e.Graphics, button.Text, button.Font, new Rectangle(14, 0, button.Width - 22, button.Height), button.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static void DisableMnemonics(Control control)
        {
            if (control == null) return;
            var label = control as Label;
            if (label != null) label.UseMnemonic = false;
            var button = control as Button;
            if (button != null) button.UseMnemonic = false;
            control.ControlAdded -= MnemonicSafeControlAdded;
            control.ControlAdded += MnemonicSafeControlAdded;
            foreach (Control child in control.Controls) DisableMnemonics(child);
        }

        private static void MnemonicSafeControlAdded(object sender, ControlEventArgs e)
        {
            DisableMnemonics(e.Control);
        }

        private static void SetNumber(NumericUpDown control, DataRow row, string column)
        {
            if (control == null || row == null || !row.Table.Columns.Contains(column) || row.IsNull(column)) return;
            var value = Convert.ToDecimal(row[column], CultureInfo.CurrentCulture);
            control.Value = Math.Min(control.Maximum, Math.Max(control.Minimum, value));
        }

        private static decimal GetDecimal(DataRow row, string column)
        {
            return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0m : Convert.ToDecimal(row[column], CultureInfo.CurrentCulture);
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

        private sealed class ClientMetricsResponse
        {
            public ClientMetricsResponse() { }
            public int Total { get; set; }
            public int Active { get; set; }
            public int NewThisMonth { get; set; }
        }

        private sealed class ClientDirectoryRecord
        {
            public ClientDirectoryRecord() { }
            public int ClientId { get; set; }
            public string ClientCode { get; set; }
            public string FirstName { get; set; }
            public string MiddleName { get; set; }
            public string LastName { get; set; }
            public string DisplayName { get; set; }
            public string CompanyName { get; set; }
            public string ContactNumber { get; set; }
            public string EmailAddress { get; set; }
            public string Address { get; set; }
            public int LoyaltyPoints { get; set; }
            public int TierId { get; set; }
            public string TierName { get; set; }
            public bool IsActive { get; set; }
            public DateTime? CreatedAt { get; set; }
            public string ClientType { get; set; }
            public DateTime? LastOrder { get; set; }
            public int OrderCount { get; set; }
            public string ClientStatus { get; set; }
        }

        private sealed class ClientOrderRecord
        {
            public ClientOrderRecord() { }
            public int PrintOrderId { get; set; }
            public string TicketNumber { get; set; }
            public int ClientId { get; set; }
            public int MaterialId { get; set; }
            public string ClientName { get; set; }
            public string MaterialName { get; set; }
            public string ProductCategory { get; set; }
            public decimal WidthInches { get; set; }
            public decimal HeightInches { get; set; }
            public int Quantity { get; set; }
            public string ArtworkNotes { get; set; }
            public string Status { get; set; }
            public decimal Subtotal { get; set; }
            public decimal DiscountAmount { get; set; }
            public decimal TotalAmount { get; set; }
            public string PaymentStatus { get; set; }
            public DateTime? DueDate { get; set; }
            public DateTime? CreatedAt { get; set; }
        }

        private sealed class ClientProfileInput
        {
            public string FirstName { get; set; }
            public string MiddleName { get; set; }
            public string LastName { get; set; }
            public string CompanyName { get; set; }
            public string ClientType { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
            public string Address { get; set; }
            public int Points { get; set; }
            public int TierId { get; set; }
        }

        private sealed class ClientProfileRequest
        {
            public ClientProfileRequest() { }
            public string FirstName { get; set; }
            public string MiddleName { get; set; }
            public string LastName { get; set; }
            public string CompanyName { get; set; }
            public string ClientType { get; set; }
            public string ContactNumber { get; set; }
            public string EmailAddress { get; set; }
            public string Address { get; set; }
            public int LoyaltyPoints { get; set; }
            public int TierId { get; set; }
        }

        private sealed class ClientTierOption
        {
            public int TierId { get; set; }
            public string TierName { get; set; }
            public decimal DiscountRate { get; set; }
            public decimal PointsMultiplier { get; set; }
            public string EligibleServices { get; set; }
        }

        private sealed class ClientValidationResponse
        {
            public ClientValidationResponse() { }
            public bool IsValid { get; set; }
            public bool Duplicate { get; set; }
            public string Message { get; set; }
            public string Field { get; set; }
        }

        private sealed class ClientMutationResponse
        {
            public ClientMutationResponse() { }
            public int ClientId { get; set; }
        }

        private sealed class ArchiveClientRequest
        {
            public ArchiveClientRequest() { }
            public bool Archived { get; set; }
        }

        private sealed class BorderPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }

            public BorderPanel()
            {
                Radius = 0;
                BorderColor = Border;
                BorderStyle = BorderStyle.FixedSingle;
                DoubleBuffered = true;
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
        }

        private sealed class BrandMark : Control
        {
            public BrandMark()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = Color.White;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (var path = new GraphicsPath())
                using (var background = new SolidBrush(Color.White))
                {
                    const int diameter = 18;
                    path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
                    path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
                    path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                    path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                    path.CloseFigure();
                    e.Graphics.FillPath(background, path);
                    e.Graphics.SetClip(path);
                    var size = Height * 0.78F;
                    using (var pFont = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var cFont = new Font("Segoe UI", size * 0.82F, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var orange = new SolidBrush(Orange))
                    using (var navy = new SolidBrush(Blue))
                    {
                        e.Graphics.DrawString("P", pFont, orange, new PointF(Width * 0.08F, Height * 0.03F));
                        e.Graphics.DrawString("C", cFont, navy, new PointF(Width * 0.39F, Height * 0.22F));
                    }
                    e.Graphics.ResetClip();
                }
            }
        }
    }

}
