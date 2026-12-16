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
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms.FrontDesk
{
    public sealed class InvoicesPaymentsForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 41, 59);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color GridSelection = Color.FromArgb(239, 246, 255);
        private static readonly Color GridDivider = Color.FromArgb(241, 245, 249);
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly DataRow currentUser;
        private readonly LoginForm loginForm;
        private readonly int companyId;
        private readonly List<Button> navigationButtons = new List<Button>();
        private Panel pageHostPanel;
        private Button activeNavButton;
        private TextBox searchBox;
        private ComboBox statusFilter;
        private FlowLayoutPanel invoiceTabs;
        private DataGridView invoiceGrid;
        private DataTable invoiceTable;
        private InvoiceRecord selectedInvoice;
        private Label invoiceCode, invoiceTicket, invoiceStatus, invoiceTotal, invoicePaid, invoiceBalance;
        private Label paymentAmountLabel, paymentMethodLabel, paymentDateLabel, receiptCode, receiptPaidAmount, receiptMethod;
        private TextBox paymentAmount;
        private ComboBox paymentMethod;
        private Panel paymentAmountHost, paidReceiptPanel;
        private FlowLayoutPanel paymentMethodButtons;
        private Button recordPaymentButton, clearPaymentButton;
        private int staffUserId;
        private const int WmNcLButtonDown = 0x00A1;
        private static readonly IntPtr HtCaption = new IntPtr(2);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        public InvoicesPaymentsForm(DataRow user, LoginForm loginForm)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            currentUser = user;
            this.loginForm = loginForm;
            companyId = GetCompanyId(user);
            staffUserId = GetUserInt("StaffUserId");
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Front Desk";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            BuildShell();
            BuildInvoicesPage();
            DisableMnemonics(this);
            LoadInvoices();
            SaaSThemeHelper.FrontDeskTheme.Apply(this);
        }

        private void BuildShell()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = Padding.Empty };
            var sideLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            var brand = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            brand.Controls.Add(new BrandMark { Location = new Point(16, 20), Size = new Size(40, 40) });
            brand.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            brand.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false });
            var workspace = new Label { Text = "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            foreach (var destination in new[] { "Dashboard", "Client Profiles", "Inquiries & Quotes", "Print Orders", "Invoices & Payments", "Feedback & Complaints" }) AddNavButton(nav, destination);
            nav.Resize += delegate { foreach (Control button in nav.Controls) button.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            sideLayout.Controls.Add(brand, 0, 0); sideLayout.Controls.Add(workspace, 0, 1); sideLayout.Controls.Add(nav, 0, 2);
            sideLayout.Controls.Add(new Label { Text = "PRINTCRAFT / FRONT DESK\nFront Desk workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty }, 0, 3);
            sidebar.Controls.Add(sideLayout);
            var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var top = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            var name = SaaSThemeHelper.FrontDeskTheme.GetOperatorName(currentUser);
            var badge = new BorderPanel { Size = new Size(258, 34), Radius = 18, BackColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 15) };
            var lblUserBadge = new Label { Text = name + " · Front Desk", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, BackColor = Color.Transparent };
            SaaSThemeHelper.FrontDeskTheme.ProtectOperatorBadge(this, lblUserBadge);
            badge.Controls.Add(lblUserBadge);
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            signOut.FlatAppearance.BorderColor = Border; signOut.FlatAppearance.BorderSize = 1; signOut.Click += delegate { SignOut(); };
            var date = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy", CultureInfo.CurrentCulture).ToUpperInvariant() + "  |  PrintCraft - Main Branch", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            top.Controls.Add(badge); top.Controls.Add(signOut); top.Controls.Add(date);
            AttachWindowDrag(top); AttachWindowDrag(date); AttachWindowDrag(badge); AttachWindowDrag(badge.Controls[0]);
            top.Resize += delegate { signOut.Left = top.ClientSize.Width - signOut.Width - 20; badge.Left = signOut.Left - badge.Width - 10; date.Left = Math.Max(20, badge.Left - date.Width - 24); };
            pageHostPanel = new Panel { Name = "pageHostPanel", Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            shell.Controls.Add(top, 0, 0); shell.Controls.Add(pageHostPanel, 0, 1); root.Controls.Add(sidebar, 0, 0); root.Controls.Add(shell, 1, 0); Controls.Add(root);
        }

        private void BuildInvoicesPage()
        {
            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  INVOICES & PAYMENTS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Invoices & Payments", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var create = ActionButton("＋  Create invoice", true); create.Size = new Size(148, 38); create.Anchor = AnchorStyles.Top | AnchorStyles.Right; create.Click += delegate { OpenCreateInvoiceDialog(); };
            var reverse = ActionButton("Request Void / Refund", false); reverse.Size = new Size(168, 38); reverse.Anchor = AnchorStyles.Top | AnchorStyles.Right; reverse.Click += delegate { OpenVoidRefundDialog(); };
            header.Controls.Add(reverse); header.Controls.Add(create); header.Resize += delegate { create.Left = header.ClientSize.Width - create.Width; reverse.Left = create.Left - reverse.Width - 8; };
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var register = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 0, 10, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            var searchHost = new Panel { Location = new Point(16, 14), Size = new Size(340, 36), BackColor = Color.White };
            searchHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1); };
            searchHost.Controls.Add(new Label { Text = "⌕", Size = new Size(18, 18), Location = new Point(12, 9), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Font = new Font("Segoe UI", 12F), BackColor = Color.White, UseMnemonic = false });
            searchBox = new TextBox { Location = new Point(36, 9), Size = new Size(292, 20), AutoSize = false, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Search invoice number or client" };
            SetPlaceholder(searchBox, "Search invoice number or client..."); searchHost.Controls.Add(searchBox);
            statusFilter = new ComboBox { Location = new Point(368, 14), Size = new Size(155, 36), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Filter invoice status" };
            statusFilter.DrawItem += OrderFilterDrawItem;
            statusFilter.Items.AddRange(new object[] { "All statuses", "Paid", "Pending", "Unpaid", "Archived" }); statusFilter.SelectedIndex = 0;
            toolbar.Controls.Add(searchHost); toolbar.Controls.Add(statusFilter);
            invoiceTabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty, Tag = "All invoices" };
            foreach (var tabName in new[] { "All invoices", "Unpaid", "Pending", "Paid", "Unpaid / Partial", "Paid Today", "Archived" })
            {
                var tab = new Button { Text = tabName, Tag = tabName, Size = new Size(tabName == "All invoices" ? 106 : tabName == "Archived" ? 104 : 82, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = tabName == "All invoices" ? Blue : Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                tab.FlatAppearance.BorderSize = 0; tab.Click += delegate { SelectTab(Convert.ToString(tab.Tag)); }; tab.Paint += TabPaint; invoiceTabs.Controls.Add(tab);
            }
            invoiceGrid = CreateGrid(); invoiceGrid.CellClick += InvoiceGridCellClick; invoiceGrid.SelectionChanged += InvoiceGridSelectionChanged; invoiceGrid.CellPainting += InvoiceGridCellPainting;
            layout.Controls.Add(toolbar, 0, 0); layout.Controls.Add(invoiceTabs, 0, 1); layout.Controls.Add(invoiceGrid, 0, 2); register.Controls.Add(layout);
            var paymentCard = BuildPaymentCard(); body.Controls.Add(register, 0, 0); body.Controls.Add(paymentCard, 1, 0); page.Controls.Add(header, 0, 0); page.Controls.Add(body, 0, 1); pageHostPanel.Controls.Add(page);
            searchBox.TextChanged += delegate { LoadInvoices(); }; statusFilter.SelectedIndexChanged += delegate { LoadInvoices(); };
        }

        private Control BuildPaymentCard()
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(18), Margin = Padding.Empty };
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, AutoScroll = false };
            panel.Controls.Add(new Label { Text = "Record a payment", Location = new Point(0, 16), Size = new Size(360, 20), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            panel.Controls.Add(new Label { Text = "Apply a payment to the selected invoice.", Location = new Point(0, 38), Size = new Size(360, 16), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8.5F), UseMnemonic = false });
            var invoiceHeader = new Panel { Location = new Point(0, 56), Size = new Size(360, 52), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(10) };
            invoiceHeader.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, invoiceHeader.Width - 1, invoiceHeader.Height - 1); };
            invoiceCode = new Label { Location = new Point(10, 6), Size = new Size(190, 18), ForeColor = Blue, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, Text = "Select an invoice" };
            invoiceTicket = new Label { Location = new Point(10, 26), Size = new Size(320, 16), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            invoiceStatus = new Label { Text = "Pending", Location = new Point(260, 8), Size = new Size(72, 22), ForeColor = ColorTranslator.FromHtml("#B45309"), BackColor = ColorTranslator.FromHtml("#FEF3C7"), Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            invoiceHeader.Controls.Add(invoiceCode); invoiceHeader.Controls.Add(invoiceTicket); invoiceHeader.Controls.Add(invoiceStatus); panel.Controls.Add(invoiceHeader);
            AddSummaryLine(panel, "Invoice total", out invoiceTotal, 120);
            AddSummaryLine(panel, "Already paid", out invoicePaid, 140);
            panel.Controls.Add(new Panel { Location = new Point(0, 162), Size = new Size(360, 1), BackColor = ColorTranslator.FromHtml("#E2E8F0") });
            AddSummaryLine(panel, "Balance due", out invoiceBalance, 170, true);
            paymentAmountLabel = new Label { Text = "Amount received *", Location = new Point(0, 202), AutoSize = true, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            panel.Controls.Add(paymentAmountLabel);
            paymentAmountHost = new Panel { Location = new Point(0, 220), Size = new Size(360, 36), BackColor = Color.White };
            paymentAmountHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, paymentAmountHost.Width - 1, paymentAmountHost.Height - 1); };
            paymentAmountHost.Controls.Add(new Label { Text = "PHP", Location = new Point(10, 7), Size = new Size(34, 20), ForeColor = Muted, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent });
            paymentAmount = new TextBox { Location = new Point(48, 0), Size = new Size(300, 36), Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.None, AutoSize = false }; SetPlaceholder(paymentAmount, "Enter payment amount..."); paymentAmountHost.Controls.Add(paymentAmount); panel.Controls.Add(paymentAmountHost);
            paymentMethodLabel = new Label { Text = "Payment method *", Location = new Point(0, 264), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            panel.Controls.Add(paymentMethodLabel);
            paymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) }; paymentMethod.Items.AddRange(new object[] { "Cash", "GCash", "Bank transfer" }); paymentMethod.SelectedIndex = 0;
            paymentMethodButtons = new FlowLayoutPanel { Location = new Point(0, 282), Size = new Size(360, 32), FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(1) };
            paymentMethodButtons.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, paymentMethodButtons.Width - 1, paymentMethodButtons.Height - 1); };
            foreach (var method in new[] { "Cash", "GCash", "Bank transfer" }) { var button = ActionButton(method, false); button.Tag = method; button.Height = 28; button.Width = 108; button.Margin = new Padding(0, 0, 6, 0); button.Click += delegate { paymentMethod.SelectedItem = Convert.ToString(button.Tag); UpdatePaymentMethodButtons(paymentMethodButtons); }; paymentMethodButtons.Controls.Add(button); }
            panel.Controls.Add(paymentMethodButtons);
            paymentDateLabel = new Label { Text = "Payment date: " + DateTime.Today.ToString("dd MMM yyyy", CultureInfo.CurrentCulture), Location = new Point(0, 322), Size = new Size(360, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8F) };
            panel.Controls.Add(paymentDateLabel);
            recordPaymentButton = ActionButton("Record payment", true); recordPaymentButton.Location = new Point(0, 344); recordPaymentButton.Size = new Size(360, 36); recordPaymentButton.BackColor = Orange; recordPaymentButton.ForeColor = Color.White; recordPaymentButton.FlatAppearance.BorderColor = Orange; recordPaymentButton.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold); recordPaymentButton.Click += delegate { RecordPayment(); }; panel.Controls.Add(recordPaymentButton);
            clearPaymentButton = ActionButton("Clear", false); clearPaymentButton.Location = new Point(0, 386); clearPaymentButton.Size = new Size(360, 30); clearPaymentButton.Click += delegate { ClearSelection(); }; panel.Controls.Add(clearPaymentButton);
            paidReceiptPanel = new Panel { Location = new Point(0, 202), Size = new Size(360, 214), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Visible = false };
            paidReceiptPanel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, paidReceiptPanel.Width - 1, paidReceiptPanel.Height - 1); };
            paidReceiptPanel.Controls.Add(new Label { Text = "Invoice Paid in Full", Location = new Point(16, 16), Size = new Size(320, 24), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            paidReceiptPanel.Controls.Add(new Label { Text = "No balance remains on this invoice.", Location = new Point(16, 44), Size = new Size(320, 20), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), UseMnemonic = false });
            receiptCode = new Label { Location = new Point(16, 82), Size = new Size(320, 20), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true };
            receiptPaidAmount = new Label { Location = new Point(16, 118), Size = new Size(320, 24), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
            receiptMethod = new Label { Location = new Point(16, 154), Size = new Size(320, 20), ForeColor = Muted, Font = new Font("Segoe UI", 9F) };
            paidReceiptPanel.Controls.Add(receiptCode); paidReceiptPanel.Controls.Add(receiptPaidAmount); paidReceiptPanel.Controls.Add(receiptMethod);
            panel.Controls.Add(paidReceiptPanel);
            UpdatePaymentMethodButtons(paymentMethodButtons);
            panel.Resize += delegate { var width = Math.Max(0, panel.ClientSize.Width); invoiceHeader.Width = width; invoiceStatus.Left = width - invoiceStatus.Width - 10; invoiceTicket.Width = Math.Max(0, width - 20); foreach (var summary in new[] { invoiceTotal, invoicePaid, invoiceBalance }) summary.Width = Math.Max(0, width - 180); paymentAmountHost.Width = width; paymentAmount.Width = Math.Max(0, width - 58); paymentMethodButtons.Width = width; var buttonWidth = Math.Max(1, (width - 16) / 3); for (var i = 0; i < paymentMethodButtons.Controls.Count; i++) { paymentMethodButtons.Controls[i].Width = buttonWidth; paymentMethodButtons.Controls[i].Margin = new Padding(0, 0, i == 2 ? 0 : 6, 0); } recordPaymentButton.Width = width; clearPaymentButton.Width = width; paidReceiptPanel.Width = width; receiptCode.Width = Math.Max(0, width - 32); receiptPaidAmount.Width = Math.Max(0, width - 32); receiptMethod.Width = Math.Max(0, width - 32); };
            card.Controls.Add(panel); return card;
        }

        private static void AddSummaryLine(Control parent, string title, out Label value, int y, bool large = false)
        {
            parent.Controls.Add(new Label { Text = title, Location = new Point(0, y), Size = new Size(170, large ? 24 : 18), ForeColor = large ? ColorTranslator.FromHtml("#0F172A") : ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", large ? 10F : 8.5F, large ? FontStyle.Bold : FontStyle.Regular), TextAlign = ContentAlignment.MiddleLeft });
            value = new Label { Text = "PHP 0.00", Location = new Point(180, y), Size = new Size(180, large ? 24 : 18), TextAlign = ContentAlignment.MiddleRight, ForeColor = large ? Blue : ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", large ? 13F : 9F, FontStyle.Bold) };
            parent.Controls.Add(value);
        }

        private void LoadInvoices()
        {
            try
            {
                var tab = Convert.ToString(invoiceTabs.Tag) ?? "All invoices";
                var status = statusFilter.SelectedItem == null ? "All statuses" : Convert.ToString(statusFilter.SelectedItem);
                var archivedView = status == "Archived" || tab == "Archived";
                var apiStatus = archivedView ? "All statuses" : status;
                var apiTab = status == "Archived" ? "Archived" : tab;
                var path = "api/frontdesk/invoices-payments?search=" + Uri.EscapeDataString(searchBox.Text) + "&status=" + Uri.EscapeDataString(apiStatus) + "&tab=" + Uri.EscapeDataString(apiTab);
                var response = ApiGet<InvoiceRegisterResponse>(path);
                invoiceTable = ToDataTable(response.Invoices);
                invoiceGrid.DataSource = invoiceTable;
                ConfigureGrid();
                foreach (Button button in invoiceTabs.Controls) if (Convert.ToString(button.Tag) == "Archived") button.Text = response.ArchivedCount == 0 ? "Archived" : "Archived (" + response.ArchivedCount.ToString("N0") + ")";
                selectedInvoice = null; SetPaymentSummary(null);
            }
            catch (Exception exception) { ShowApiError("Invoices could not be loaded.", exception); }
        }

        private void ConfigureGrid()
        {
            invoiceGrid.AutoGenerateColumns = false; invoiceGrid.Columns.Clear();
            invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ReceiptNumber", DataPropertyName = "ReceiptNumber", HeaderText = "INVOICE / CLIENT", FillWeight = 23 });
            invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "InvoiceTotal", DataPropertyName = "InvoiceTotal", HeaderText = "TOTAL", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "'PHP' #,##0.00", Alignment = DataGridViewContentAlignment.MiddleRight } });
            invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "BalanceRemaining", DataPropertyName = "BalanceRemaining", HeaderText = "BALANCE", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "'PHP' #,##0.00", Alignment = DataGridViewContentAlignment.MiddleRight } });
            invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "PaymentStatus", DataPropertyName = "PaymentStatus", HeaderText = "STATUS", FillWeight = 14 });
            invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DueDate", DataPropertyName = "DueDate", HeaderText = "DUE", FillWeight = 16, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd MMM yyyy" } });
            invoiceGrid.Columns.Add(new DataGridViewButtonColumn { Name = "PaymentDetails", HeaderText = "ACTION", Text = "View details →", UseColumnTextForButtonValue = true, FillWeight = 19, FlatStyle = FlatStyle.Flat });
        }

        private void InvoiceGridSelectionChanged(object sender, EventArgs e)
        {
            if (invoiceGrid.SelectedRows.Count == 0) { selectedInvoice = null; SetPaymentSummary(null); return; }
            var row = invoiceGrid.SelectedRows[0].DataBoundItem as DataRowView;
            if (row == null) return;
            selectedInvoice = invoiceTable.AsEnumerable().Where(item => IntValue(item, "PaymentId") == IntValue(row.Row, "PaymentId")).Select(ToInvoice).FirstOrDefault();
            SetPaymentSummary(selectedInvoice);
        }

        private void InvoiceGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || invoiceGrid.Columns[e.ColumnIndex].Name != "PaymentDetails") return;
            var view = invoiceGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var invoice = invoiceTable.AsEnumerable().Where(item => IntValue(item, "PaymentId") == IntValue(view.Row, "PaymentId")).Select(ToInvoice).FirstOrDefault();
            if (invoice == null) return;
            if (invoice.IsArchived)
            {
                if (MessageBox.Show(this, "Restore this invoice to the active register?", "Restore invoice", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                MutateInvoice(invoice, false); return;
            }
            OpenInvoiceEditor(invoice);
        }

        private void InvoiceGridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var view = invoiceGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            if (invoiceGrid.Columns[e.ColumnIndex].Name == "ReceiptNumber")
            {
                e.PaintBackground(e.CellBounds, true);
                var row = view.Row; var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 7, e.CellBounds.Width - 14, 18);
                using (var font = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, TextValue(row, "ReceiptNumber"), font, bounds, ColorTranslator.FromHtml("#0F172A"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                bounds.Y += 19; using (var font = new Font("Segoe UI", 7.5F)) TextRenderer.DrawText(e.Graphics, TextValue(row, "ClientName"), font, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis); e.Handled = true;
            }
            else if (invoiceGrid.Columns[e.ColumnIndex].Name == "PaymentStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                var status = TextValue(view.Row, "PaymentStatus"); var archived = Convert.ToBoolean(view.Row["IsArchived"]);
                if (status == "Partial") status = "Pending";
                if (status == "Unpaid" && Convert.ToDateTime(view.Row["DueDate"]).Date < DateTime.Today) status = "Overdue";
                var fill = archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Paid" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#FEE2E2");
                var fore = archived ? Muted : status == "Paid" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : ColorTranslator.FromHtml("#B91C1C");
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 24) / 2, 84, 24);
                using (var path = RoundedPath(pill, 12)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, archived ? "Archived" : status, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); e.Handled = true;
            }
            else if (invoiceGrid.Columns[e.ColumnIndex].Name == "PaymentDetails")
            {
                e.PaintBackground(e.CellBounds, true); using (var font = new Font("Segoe UI", 9F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, Convert.ToBoolean(view.Row["IsArchived"]) ? "Restore →" : "View details →", font, e.CellBounds, Convert.ToBoolean(view.Row["IsArchived"]) ? ColorTranslator.FromHtml("#15803D") : Blue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); e.Handled = true;
            }
        }

        private void SetPaymentSummary(InvoiceRecord invoice)
        {
            invoiceCode.Text = invoice == null ? "Select an invoice" : invoice.ReceiptNumber;
            invoiceTicket.Text = invoice == null ? string.Empty : invoice.ClientName + " · " + invoice.TicketNumber;
            invoiceTotal.Text = Php(invoice == null ? 0m : invoice.InvoiceTotal);
            invoicePaid.Text = Php(invoice == null ? 0m : invoice.AmountPaid);
            invoiceBalance.Text = Php(invoice == null ? 0m : invoice.BalanceRemaining);
            paymentAmount.Text = invoice == null || invoice.IsArchived ? string.Empty : Math.Max(0m, invoice.BalanceRemaining).ToString("0.00", CultureInfo.CurrentCulture);
            var status = invoice == null ? "Pending" : invoice.PaymentStatus == "Partial" ? "Pending" : invoice.PaymentStatus;
            invoiceStatus.Text = status; invoiceStatus.BackColor = status == "Paid" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#FEE2E2"); invoiceStatus.ForeColor = status == "Paid" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : ColorTranslator.FromHtml("#B91C1C");
            var paidInFull = invoice != null && !invoice.IsArchived && IsPaidInFull(invoice);
            var canRecordPayment = invoice != null && !invoice.IsArchived && !paidInFull && invoice.BalanceRemaining > 0m;
            paymentAmountLabel.Visible = !paidInFull;
            paymentAmountHost.Visible = !paidInFull;
            paymentMethodLabel.Visible = !paidInFull;
            paymentMethodButtons.Visible = !paidInFull;
            paymentDateLabel.Visible = !paidInFull;
            recordPaymentButton.Visible = !paidInFull;
            clearPaymentButton.Visible = !paidInFull;
            paidReceiptPanel.Visible = paidInFull;
            paymentAmount.Enabled = canRecordPayment;
            paymentMethodButtons.Enabled = canRecordPayment;
            recordPaymentButton.Enabled = canRecordPayment;
            clearPaymentButton.Enabled = invoice != null && !invoice.IsArchived && !paidInFull;
            if (paidInFull)
            {
                receiptCode.Text = "RECEIPT  ·  " + invoice.ReceiptNumber;
                receiptPaidAmount.Text = Php(invoice.AmountPaid);
                receiptMethod.Text = "Payment method: " + (string.IsNullOrWhiteSpace(invoice.PaymentMethod) ? "Recorded" : invoice.PaymentMethod);
            }
        }

        private static bool IsPaidInFull(InvoiceRecord invoice)
        {
            return invoice != null && (string.Equals(invoice.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) || invoice.BalanceRemaining <= 0m);
        }

        private void RecordPayment()
        {
            if (selectedInvoice == null) { MessageBox.Show(this, "Select an invoice from the register before recording a payment.", "Invoice required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (selectedInvoice.IsArchived) { MessageBox.Show(this, "Archived invoices cannot accept payments.", "Invoice unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (IsPaidInFull(selectedInvoice)) { SetPaymentSummary(selectedInvoice); return; }
            decimal amount; if (!decimal.TryParse(paymentAmount.Text, NumberStyles.Currency, CultureInfo.CurrentCulture, out amount) || amount <= 0m) { MessageBox.Show(this, "Enter a payment amount greater than PHP 0.00.", "Payment amount required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Record this payment of " + Php(amount) + " for order " + selectedInvoice.TicketNumber + "?", "Confirm payment", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPost<object>("api/frontdesk/invoices-payments/" + selectedInvoice.PaymentId.ToString(CultureInfo.InvariantCulture) + "/payments", new RecordPaymentRequest { Amount = amount, Method = Convert.ToString(paymentMethod.SelectedItem), StaffUserId = staffUserId });
                LoadInvoices(); MessageBox.Show(this, "The payment was recorded successfully.", "Payment recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowApiError("The payment could not be recorded.", exception); }
        }

        private void OpenVoidRefundDialog()
        {
            if (selectedInvoice == null) { MessageBox.Show(this, "Select an active invoice before requesting a reversal.", "Invoice required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (selectedInvoice.IsArchived) { MessageBox.Show(this, "Archived invoices cannot be reversed.", "Invoice unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var paid = selectedInvoice.AmountPaid;
            var refundAllowed = paid > 0m;
            var voidChoice = new RadioButton { Appearance = Appearance.Button, Text = "VOID\nUnpaid invoice · PHP " + selectedInvoice.InvoiceTotal.ToString("N2", CultureInfo.CurrentCulture), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(28, 94), Size = new Size(204, 68), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Checked = !refundAllowed, Enabled = !refundAllowed, UseMnemonic = false };
            var refundChoice = new RadioButton { Appearance = Appearance.Button, Text = "REFUND\nPaid amount · up to PHP " + paid.ToString("N2", CultureInfo.CurrentCulture), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(248, 94), Size = new Size(204, 68), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Checked = refundAllowed, Enabled = refundAllowed, UseMnemonic = false };
            voidChoice.FlatAppearance.BorderColor = !refundAllowed ? Blue : Border; voidChoice.FlatAppearance.BorderSize = 1;
            refundChoice.FlatAppearance.BorderColor = refundAllowed ? Blue : Border; refundChoice.FlatAppearance.BorderSize = 1;
            voidChoice.BackColor = !refundAllowed ? ColorTranslator.FromHtml("#EFF6FF") : Color.White; voidChoice.ForeColor = !refundAllowed ? Navy : Muted;
            refundChoice.BackColor = refundAllowed ? ColorTranslator.FromHtml("#EFF6FF") : Color.White; refundChoice.ForeColor = refundAllowed ? Navy : Muted;
            var amountLabel = new Label { Text = "REFUND AMOUNT (PHP)", Location = new Point(28, 178), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Visible = refundAllowed };
            var amount = new NumericUpDown { Location = new Point(28, 202), Size = new Size(424, 34), DecimalPlaces = 2, ThousandsSeparator = true, Minimum = 0m, Maximum = refundAllowed ? paid : 0m, Value = refundAllowed ? paid : 0m, Font = new Font("Segoe UI", 9.5F), Enabled = refundAllowed, Visible = refundAllowed };
            var reasonLabel = new Label { Text = "REASON *", Location = new Point(28, refundAllowed ? 250 : 178), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            var reason = new TextBox { Location = new Point(28, refundAllowed ? 274 : 202), Size = new Size(424, 72), Multiline = true, MaxLength = 250, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(reason, "Explain why this invoice should be voided or refunded...");
            using (var dialog = new Form { Text = "Request Void / Refund", ClientSize = new Size(480, 438), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi })
            {
                dialog.Controls.Add(new Label { Text = "REQUEST TYPE", Location = new Point(28, 70), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(voidChoice); dialog.Controls.Add(refundChoice); dialog.Controls.Add(amountLabel); dialog.Controls.Add(amount); dialog.Controls.Add(reasonLabel); dialog.Controls.Add(reason);
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(240, 280); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel;
                var submit = ActionButton("Submit Request", true); submit.Location = new Point(344, 280); submit.Size = new Size(108, 36);
                submit.Click += delegate
                {
                    var type = refundChoice.Checked ? "Refund" : "Void";
                    if (string.IsNullOrWhiteSpace(reason.Text)) { MessageBox.Show(dialog, "Enter a reason before submitting the request.", "Reason required", MessageBoxButtons.OK, MessageBoxIcon.Warning); reason.Focus(); return; }
                    if (refundChoice.Checked && (amount.Value <= 0m || amount.Value > paid)) { MessageBox.Show(dialog, "Enter a refund amount greater than PHP 0.00 and no more than the amount paid.", "Invalid refund amount", MessageBoxButtons.OK, MessageBoxIcon.Warning); amount.Focus(); return; }
                    if (MessageBox.Show(dialog, "Submit this " + type.ToLowerInvariant() + " request for invoice " + selectedInvoice.ReceiptNumber + "?", "Confirm request", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        ApiPost<object>("api/frontdesk/invoices-payments/" + selectedInvoice.PaymentId.ToString(CultureInfo.InvariantCulture) + "/void-refund", new VoidRefundRequest { RequestType = type, Amount = refundChoice.Checked ? amount.Value : 0m, Reason = reason.Text, StaffUserId = staffUserId });
                        LoadInvoices(); MessageBox.Show(dialog, "The request was sent to the Branch Manager for review.", "Request submitted", MessageBoxButtons.OK, MessageBoxIcon.Information); dialog.DialogResult = DialogResult.OK; dialog.Close();
                    }
                    catch (Exception exception) { ShowApiError("The request could not be submitted.", exception, dialog); }
                };
                dialog.Controls.Add(cancel); dialog.Controls.Add(submit); dialog.AcceptButton = submit; dialog.CancelButton = cancel;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Request Void / Refund", "Submit a reversal request for Branch Manager review.");
                dialog.ShowDialog(this);
            }
        }

        private void OpenCreateInvoiceDialog()
        {
            try
            {
                var lookup = ApiGet<CheckoutLookupResponse>("api/frontdesk/invoices-payments/lookups");
                if (lookup.Orders.Count == 0) { MessageBox.Show(this, "No completed print orders awaiting invoicing. Complete a queued print job in Production first.", "No eligible print orders", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                using (var dialog = new Form { Text = "Create invoice", ClientSize = new Size(720, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = true, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi })
                {
                    var card = new Panel { Location = new Point(28, 92), Size = new Size(664, 368), BackColor = ColorTranslator.FromHtml("#F8FAFC") };
                    card.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1); };
                    var orderSelect = new ComboBox { Location = new Point(24, 38), Size = new Size(300, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F), DataSource = lookup.Orders.ToList(), DisplayMember = "Display", ValueMember = "PrintOrderId", IntegralHeight = false };
                    var clientName = new TextBox { Location = new Point(340, 38), Size = new Size(300, 34), ReadOnly = true, BackColor = Color.White, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle };
                    var invoiceDate = new DateTimePicker { Location = new Point(24, 120), Size = new Size(200, 34), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F) };
                    var dueDate = new DateTimePicker { Location = new Point(242, 120), Size = new Size(200, 34), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(7), Font = new Font("Segoe UI", 9.5F) };
                    var initialStatus = new ComboBox { Location = new Point(460, 120), Size = new Size(180, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) }; initialStatus.Items.AddRange(new object[] { "Unpaid", "Pending" }); initialStatus.SelectedIndex = 0;
                    var promoCode = new ComboBox { Location = new Point(24, 210), Size = new Size(280, 34), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 9.5F), IntegralHeight = false };
                    var rewardSelect = new ComboBox { Location = new Point(320, 210), Size = new Size(320, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F), IntegralHeight = false };
                    var offerSummary = new Label { Location = new Point(24, 266), Size = new Size(616, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Text = "Choose an order to evaluate eligible offers.", AutoEllipsis = true };
                    var calculationCard = new Panel { Location = new Point(24, 290), Size = new Size(616, 60), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                    var subtotalLine = new Label { Location = new Point(10, 5), Size = new Size(594, 15), ForeColor = Muted, Font = new Font("Segoe UI", 8F), Text = "Subtotal: PHP 0.00", AutoEllipsis = true };
                    var discountLine = new Label { Location = new Point(10, 21), Size = new Size(594, 15), ForeColor = Muted, Font = new Font("Segoe UI", 8F), Text = "Applied Discount: PHP 0.00", AutoEllipsis = true };
                    var totalLine = new Label { Location = new Point(10, 38), Size = new Size(594, 16), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Text = "Total Due: PHP 0.00", AutoEllipsis = true };
                    calculationCard.Controls.Add(subtotalLine); calculationCard.Controls.Add(discountLine); calculationCard.Controls.Add(totalLine);
                    AddField(card, "Select Print Order *", orderSelect, 24, 14); AddField(card, "Client Name", clientName, 340, 14); AddField(card, "Invoice Date *", invoiceDate, 24, 96); AddField(card, "Due Date *", dueDate, 242, 96); AddField(card, "Initial Status *", initialStatus, 460, 96); AddField(card, "Promo Code (eligible codes or enter manually)", promoCode, 24, 186); AddField(card, "Redeem Loyalty Reward", rewardSelect, 320, 186);
                    if (!SubscriptionFeatureGate.CanUseActions)
                    {
                        promoCode.Visible = false;
                        rewardSelect.Visible = false;
                        offerSummary.Visible = false;
                        foreach (var label in card.Controls.OfType<Label>().Where(item => item.Text.StartsWith("Promo Code", StringComparison.OrdinalIgnoreCase) || item.Text == "Redeem Loyalty Reward")) label.Visible = false;
                    }
                    card.Controls.Add(offerSummary); card.Controls.Add(calculationCard);
                    OfferResponse currentOffer = null;
                    var updatingRewards = false;
                    var promoOrderId = 0;
                    var cancel = new Button { Text = "Cancel", Location = new Point(460, 464), Size = new Size(96, 38), BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand };
                    cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1;
                    var generate = new Button { Text = "Generate invoice", Location = new Point(568, 464), Size = new Size(124, 38), BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Enabled = false };
                    generate.FlatAppearance.BorderSize = 0;
                    Func<string> readPromoCode = delegate
                    {
                        if (!SubscriptionFeatureGate.CanUseActions) return string.Empty;
                        var selectedPromo = promoCode.SelectedItem as PromoOption;
                        return selectedPromo != null && string.Equals(promoCode.Text, selectedPromo.Display, StringComparison.OrdinalIgnoreCase) ? selectedPromo.PromoCode ?? string.Empty : promoCode.Text.Trim();
                    };
                    Action updateGenerateAvailability = delegate
                    {
                        var selectedOrder = orderSelect.SelectedItem as CheckoutOrder;
                        var offer = currentOffer == null ? null : currentOffer.Offer;
                        var rewardId = !SubscriptionFeatureGate.CanUseActions || rewardSelect.SelectedValue == null ? 0 : Convert.ToInt32(rewardSelect.SelectedValue, CultureInfo.InvariantCulture);
                        generate.Enabled = selectedOrder != null && offer != null && offer.TotalDue > 0m && (string.IsNullOrWhiteSpace(readPromoCode()) || offer.PromoEligible) && (rewardId == 0 || offer.RewardEligible) && dueDate.Value.Date >= invoiceDate.Value.Date;
                    };
                    Action loadEligiblePromos = delegate
                    {
                        if (!SubscriptionFeatureGate.CanUseActions) return;
                        var order = orderSelect.SelectedItem as CheckoutOrder;
                        if (order == null || promoOrderId == order.PrintOrderId) return;
                        promoOrderId = order.PrintOrderId;
                        try
                        {
                            var result = ApiGet<PromoLookupResponse>("api/frontdesk/invoices-payments/checkout/promos?printOrderId=" + order.PrintOrderId.ToString(CultureInfo.InvariantCulture));
                            var choices = new List<PromoOption> { new PromoOption { PromoCode = string.Empty, Display = "No promo code" } };
                            if (result != null && result.Promos != null) choices.AddRange(result.Promos);
                            promoCode.DataSource = choices; promoCode.DisplayMember = "Display"; promoCode.SelectedIndex = 0; promoCode.Text = string.Empty;
                        }
                        catch (Exception exception)
                        {
                            promoCode.DataSource = null; promoCode.Items.Clear(); promoCode.Text = string.Empty;
                            ShowApiError("Eligible promo codes could not be loaded.", exception, dialog);
                        }
                    };
                    Action refreshOffers = delegate
                    {
                        var order = orderSelect.SelectedItem as CheckoutOrder;
                        if (order == null) { currentOffer = null; updateGenerateAvailability(); return; }
                        clientName.Text = order.ClientName;
                        if (SubscriptionFeatureGate.CanUseActions) loadEligiblePromos();
                        try
                        {
                            var rewardId = !SubscriptionFeatureGate.CanUseActions || rewardSelect.SelectedValue == null ? 0 : Convert.ToInt32(rewardSelect.SelectedValue, CultureInfo.InvariantCulture);
                            var promo = readPromoCode();
                            currentOffer = ApiGet<OfferResponse>("api/frontdesk/invoices-payments/checkout/offers?printOrderId=" + order.PrintOrderId.ToString(CultureInfo.InvariantCulture) + "&promoCode=" + Uri.EscapeDataString(promo) + "&rewardId=" + rewardId.ToString(CultureInfo.InvariantCulture));
                            var offer = currentOffer.Offer;
                            subtotalLine.Text = "Subtotal: " + Php(order.TotalAmount);
                            var source = offer.DiscountSource == "Tier" ? "Client tier · " + offer.TierName : offer.DiscountSource == "Promo" ? "Promo · " + offer.PromoCode : offer.DiscountSource == "Loyalty" ? "Loyalty reward · " + offer.RewardCode : "No discount rule";
                            discountLine.Text = "Applied Discount: -" + Php(offer.BestDiscount) + " · " + source;
                            totalLine.Text = "Total Due: " + Php(offer.TotalDue);
                            offerSummary.Text = "Client tier: " + (string.IsNullOrWhiteSpace(offer.TierName) ? "Standard" : offer.TierName) + " · Tier discount: " + Php(offer.TierDiscount) + (SubscriptionFeatureGate.CanUseActions ? " · Loyalty balance: " + offer.LoyaltyPoints.ToString("N0", CultureInfo.CurrentCulture) + " points" : string.Empty);
                            var promoInvalid = !string.IsNullOrWhiteSpace(promo) && !offer.PromoEligible;
                            if (promoInvalid) { offerSummary.Text = "Promo is not eligible. Choose a listed code or clear the field; other offers do not stack."; offerSummary.ForeColor = ColorTranslator.FromHtml("#D97706"); }
                            else offerSummary.ForeColor = Muted;
                            if (SubscriptionFeatureGate.CanUseActions && !updatingRewards)
                            {
                                updatingRewards = true;
                                var previous = rewardSelect.SelectedValue == null ? 0 : Convert.ToInt32(rewardSelect.SelectedValue, CultureInfo.InvariantCulture);
                                var eligibleRewards = currentOffer.Rewards == null ? new List<RewardOption>() : currentOffer.Rewards.ToList();
                                rewardSelect.DataSource = eligibleRewards; rewardSelect.DisplayMember = "RewardLabel"; rewardSelect.ValueMember = "LoyaltyTierId";
                                if (eligibleRewards.Any(item => item.LoyaltyTierId == previous)) rewardSelect.SelectedValue = previous; else rewardSelect.SelectedValue = 0;
                                updatingRewards = false;
                            }
                            updateGenerateAvailability();
                        }
                        catch (Exception exception)
                        {
                            currentOffer = null; subtotalLine.Text = "Subtotal: " + Php(order.TotalAmount); discountLine.Text = "Applied Discount: unavailable"; totalLine.Text = "Total Due: unavailable"; offerSummary.Text = "Offer lookup failed: " + exception.Message; offerSummary.ForeColor = ColorTranslator.FromHtml("#DC2626"); updateGenerateAvailability();
                        }
                    };
                    orderSelect.SelectedValueChanged += delegate { refreshOffers(); };
                    rewardSelect.SelectedValueChanged += delegate { if (!updatingRewards) refreshOffers(); };
                    promoCode.Leave += delegate { refreshOffers(); };
                    promoCode.SelectionChangeCommitted += delegate { refreshOffers(); };
                    promoCode.TextChanged += delegate { currentOffer = null; updateGenerateAvailability(); };
                    dueDate.ValueChanged += delegate { updateGenerateAvailability(); };
                    invoiceDate.ValueChanged += delegate { updateGenerateAvailability(); };
                    generate.Click += delegate
                    {
                        if (!generate.Enabled) return;
                        var order = orderSelect.SelectedItem as CheckoutOrder;
                        if (order == null || currentOffer == null || currentOffer.Offer == null) return;
                        if (MessageBox.Show(dialog, "Generate an invoice for " + order.TicketNumber + " totaling " + Php(currentOffer.Offer.TotalDue) + "?", "Confirm invoice", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                        try
                        {
                            ApiPost<MutationResponse>("api/frontdesk/invoices-payments", new CreateInvoiceRequest { PrintOrderId = order.PrintOrderId, InvoiceDate = invoiceDate.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), DueDate = dueDate.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Status = Convert.ToString(initialStatus.SelectedItem), PromoCode = readPromoCode(), RewardId = !SubscriptionFeatureGate.CanUseActions || rewardSelect.SelectedValue == null ? 0 : Convert.ToInt32(rewardSelect.SelectedValue, CultureInfo.InvariantCulture), StaffUserId = staffUserId });
                            LoadInvoices(); MessageBox.Show(dialog, "The invoice was generated successfully.", "Invoice created", MessageBoxButtons.OK, MessageBoxIcon.Information); dialog.DialogResult = DialogResult.OK; dialog.Close();
                        }
                        catch (Exception exception) { ShowApiError("The invoice could not be created.", exception, dialog); }
                    };
                    refreshOffers();
                    dialog.Controls.Add(card); dialog.Controls.Add(cancel); dialog.Controls.Add(generate); dialog.AcceptButton = generate; dialog.CancelButton = cancel;
                    SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Create invoice", SubscriptionFeatureGate.CanUseActions ? "Eligible tier, promo, and loyalty offers are compared; only the highest discount applies." : "Promo and loyalty discounts are unavailable on this subscription.");
                    dialog.ShowDialog(this);
                }
            }
            catch (Exception exception) { ShowApiError("Eligible print orders could not be loaded.", exception); }
        }

        private void OpenInvoiceEditor(InvoiceRecord invoice)
        {
            using (var dialog = new Form { Text = "Invoice Details & Edit", ClientSize = new Size(720, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                dialog.Controls.Add(new Label { Text = "Invoice Details & Edit", Location = new Point(28, 20), Size = new Size(664, 32), ForeColor = Blue, Font = new Font("Segoe UI", 18F, FontStyle.Bold) });
                var summary = new Panel { Location = new Point(28, 66), Size = new Size(664, 122), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(12) }; summary.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, summary.Width - 1, summary.Height - 1); };
                AddInvoiceSummaryField(summary, "INVOICE #", invoice.ReceiptNumber, 12, 12, 190); AddInvoiceSummaryField(summary, "PRINT ORDER", invoice.TicketNumber, 230, 12, 190); AddInvoiceSummaryField(summary, "CLIENT", invoice.ClientName, 448, 12, 190); AddInvoiceSummaryField(summary, "AMOUNT PAID", Php(invoice.AmountPaid), 12, 66, 190); AddInvoiceSummaryField(summary, "REMAINING BALANCE", Php(invoice.BalanceRemaining), 230, 66, 190); dialog.Controls.Add(summary);
                var dueDate = new DateTimePicker { Location = new Point(28, 228), Size = new Size(200, 34), Format = DateTimePickerFormat.Short, Value = invoice.DueDate.Date, Font = new Font("Segoe UI", 9.5F) };
                var discount = new NumericUpDown { Location = new Point(246, 228), Size = new Size(200, 34), Minimum = 0, Maximum = Math.Max(0m, invoice.Subtotal), DecimalPlaces = 2, ThousandsSeparator = true, Value = Math.Min(Math.Max(0m, invoice.DiscountApplied), Math.Max(0m, invoice.Subtotal)), Font = new Font("Segoe UI", 9.5F) };
                var status = new ComboBox { Location = new Point(464, 228), Size = new Size(200, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) }; status.Items.AddRange(new object[] { "Unpaid", "Pending", "Paid" }); var initial = invoice.PaymentStatus == "Partial" ? "Pending" : invoice.PaymentStatus == "Overdue" ? "Unpaid" : invoice.PaymentStatus; var index = status.FindStringExact(initial); status.SelectedIndex = index < 0 ? 0 : index;
                var notes = new TextBox { Location = new Point(28, 304), Size = new Size(636, 112), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 1000, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, Text = invoice.BillingNotes };
                SetPlaceholder(notes, "Add billing notes...");
                AddField(dialog, "Due Date *", dueDate, 28, 204); AddField(dialog, "Discount (PHP)", discount, 246, 204); AddField(dialog, "Status *", status, 464, 204); AddField(dialog, "Billing Notes", notes, 28, 280);
                var archive = new Button { Text = "Archive invoice", Location = new Point(28, 458), Size = new Size(136, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#DC2626"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; archive.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#DC2626"); archive.FlatAppearance.BorderSize = 1;
                archive.Click += delegate { if (MessageBox.Show(dialog, "Archive this invoice from the active register?", "Archive invoice", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { if (MutateInvoice(invoice, true, dueDate.Value.Date, discount.Value, Convert.ToString(status.SelectedItem), notes.Text.Trim())) { dialog.DialogResult = DialogResult.OK; dialog.Close(); } } };
                var followUp = ActionButton("Email payment reminder", false); followUp.Location = new Point(172, 458); followUp.Size = new Size(180, 38); followUp.Enabled = !invoice.IsArchived && invoice.BalanceRemaining > 0m;
                followUp.Click += async delegate { await SendInvoiceReminderAsync(dialog, invoice); };
                var cancel = new Button { Text = "Cancel", Location = new Point(472, 458), Size = new Size(96, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand };
                var save = new Button { Text = "Save changes", Location = new Point(580, 458), Size = new Size(112, 38), BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                save.Click += delegate { if (MessageBox.Show(dialog, "Save changes to invoice " + invoice.ReceiptNumber + "?", "Confirm invoice changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; if (MutateInvoice(invoice, false, dueDate.Value.Date, discount.Value, Convert.ToString(status.SelectedItem), notes.Text.Trim())) { MessageBox.Show(dialog, "Invoice changes were saved.", "Invoice updated", MessageBoxButtons.OK, MessageBoxIcon.Information); dialog.DialogResult = DialogResult.OK; dialog.Close(); } };
                dialog.Controls.Add(archive); dialog.Controls.Add(followUp); dialog.Controls.Add(cancel); dialog.Controls.Add(save); dialog.CancelButton = cancel;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Invoice Details & Edit", "Review the invoice and update its billing details.");
                dialog.ShowDialog(this);
            }
        }

        private async Task SendInvoiceReminderAsync(IWin32Window owner, InvoiceRecord invoice)
        {
            var repository = new FrontDeskRepository();
            var recipient = repository.GetClientEmail(invoice.ClientId);
            if (string.IsNullOrWhiteSpace(recipient))
            {
                MessageBox.Show(owner, "The selected client has no email address. Add one to the client profile before sending a reminder.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var subject = "Payment reminder - " + invoice.ReceiptNumber;
            var details = "This is a friendly reminder that invoice " + invoice.ReceiptNumber + " for print order " + invoice.TicketNumber + " has an outstanding balance of " + Php(invoice.BalanceRemaining) + ". The due date is " + invoice.DueDate.ToString("dd MMM yyyy", CultureInfo.CurrentCulture) + ". Please contact our team if you have already made this payment.";
            if (MessageBox.Show(owner, "Send this payment reminder to " + recipient + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var result = await new EmailNotificationService(repository).SendFollowUpEmailAsync(invoice.ClientId, invoice.ClientName, repository.GetBranchNameForStaff(staffUserId), invoice.ReceiptNumber, recipient, subject, details, GetUserValue("Username"));
                var resultText = result.Delivered ? "Sent via Gmail" : "Offline Queued";
                if (!result.Delivered && !string.IsNullOrWhiteSpace(result.Diagnostic)) resultText += Environment.NewLine + result.Diagnostic;
                MessageBox.Show(owner, resultText, "Payment reminder", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowApiError("The payment reminder could not be sent or logged.", exception, owner); }
        }

        private bool MutateInvoice(InvoiceRecord invoice, bool archived, DateTime? dueDate = null, decimal? discount = null, string status = null, string notes = null)
        {
            try
            {
                ApiPut<object>("api/frontdesk/invoices-payments/" + invoice.PaymentId.ToString(CultureInfo.InvariantCulture), new UpdateInvoiceRequest { DueDate = (dueDate ?? invoice.DueDate).Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Discount = discount ?? invoice.DiscountApplied, Status = status ?? (invoice.PaymentStatus == "Pending" ? "Pending" : "Unpaid"), BillingNotes = notes ?? invoice.BillingNotes, IsArchived = archived, StaffUserId = staffUserId });
                LoadInvoices(); return true;
            }
            catch (Exception exception) { ShowApiError("The invoice could not be updated.", exception); return false; }
        }

        private static void AddInvoiceSummaryField(Control parent, string labelText, string value, int x, int y, int width)
        {
            parent.Controls.Add(new Label { Text = labelText, Location = new Point(x, y), Size = new Size(width, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            parent.Controls.Add(new Label { Text = value, Location = new Point(x, y + 20), Size = new Size(width, 22), ForeColor = Color.FromArgb(15, 23, 42), Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
        }

        private static void AddField(Control parent, string label, Control input, int x, int y)
        {
            parent.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155"), UseMnemonic = false });
            input.Location = new Point(x, y + 24); parent.Controls.Add(input);
        }

        private void SelectTab(string tabName)
        {
            invoiceTabs.Tag = tabName;
            foreach (Button button in invoiceTabs.Controls) button.ForeColor = Convert.ToString(button.Tag) == tabName ? Blue : Muted;
            invoiceTabs.Invalidate(); LoadInvoices();
        }

        private void TabPaint(object sender, PaintEventArgs e)
        {
            var button = (Button)sender;
            if (Convert.ToString(button.Tag) != Convert.ToString(invoiceTabs.Tag)) return;
            using (var brush = new SolidBrush(Blue)) e.Graphics.FillRectangle(brush, 0, button.Height - 3, button.Width, 3);
        }

        private static void OrderFilterDrawItem(object sender, DrawItemEventArgs e)
        {
            using (var background = new SolidBrush(Color.White)) e.Graphics.FillRectangle(background, e.Bounds);
            if (e.Index >= 0)
            {
                var combo = (ComboBox)sender;
                var text = combo.GetItemText(combo.Items[e.Index]);
                TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, ColorTranslator.FromHtml("#1E293B"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.LeftAndRightPadding);
            }
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus) e.DrawFocusRectangle();
        }

        private void ClearSelection() { invoiceGrid.ClearSelection(); selectedInvoice = null; paymentAmount.Clear(); paymentMethod.SelectedIndex = 0; SetPaymentSummary(null); }

        private void UpdatePaymentMethodButtons(FlowLayoutPanel buttons)
        {
            foreach (Control control in buttons.Controls)
            {
                var button = control as Button;
                if (button == null) continue;
                var selected = string.Equals(Convert.ToString(button.Tag), Convert.ToString(paymentMethod.SelectedItem), StringComparison.OrdinalIgnoreCase);
                button.BackColor = selected ? ColorTranslator.FromHtml("#F8FAFC") : Color.White;
                button.ForeColor = selected ? Blue : ColorTranslator.FromHtml("#64748B");
                button.FlatAppearance.BorderColor = selected ? Blue : ColorTranslator.FromHtml("#CBD5E1");
                button.FlatAppearance.BorderSize = 1;
            }
        }

        private DataGridView CreateGrid()
        {
            var grid = new DataGridView { Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, ReadOnly = true, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoGenerateColumns = false, RowHeadersVisible = false, EnableHeadersVisualStyles = false, Font = new Font("Segoe UI", 8.5F), GridColor = GridDivider, RowTemplate = { Height = 50 }, ColumnHeadersHeight = 38 };
            grid.ColumnHeadersDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC"); grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted; grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold); grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            grid.DefaultCellStyle.BackColor = Color.White; grid.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85); grid.DefaultCellStyle.SelectionBackColor = GridSelection; grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42); grid.DefaultCellStyle.Padding = new Padding(5, 0, 5, 0); grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            return grid;
        }

        private void AddNavButton(Control parent, string text)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0; button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59); button.Paint += NavButtonPaint; button.Click += delegate { Navigate(button); }; navigationButtons.Add(button); parent.Controls.Add(button);
            if (text == "Invoices & Payments") { activeNavButton = button; button.Invalidate(); }
        }

        private void Navigate(Button button)
        {
            var destination = button.Text.Trim(); if (destination == "Invoices & Payments") return;
            var candidates = FormTypeNames(destination);
            foreach (Form open in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (open == null || open.IsDisposed || !candidates.Contains(open.GetType().Name)) continue;
                var dashboard = open as FrontDeskDashboardForm;
                if (dashboard != null) dashboard.ActivateDashboard();
                else { open.Show(); open.WindowState = FormWindowState.Maximized; open.BringToFront(); open.Activate(); }
                Hide(); return;
            }
            var assembly = Assembly.GetExecutingAssembly(); Type targetType = null;
            foreach (var candidate in candidates) { targetType = assembly.GetType("PrintCraftCrm.Forms.FrontDesk." + candidate, false); if (targetType != null) break; }
            if (targetType == null || !typeof(Form).IsAssignableFrom(targetType)) { MessageBox.Show(this, "The " + destination + " page is not available yet.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            try
            {
                var target = (Form)Activator.CreateInstance(targetType, new object[] { currentUser, loginForm });
                var dashboard = target as FrontDeskDashboardForm;
                if (dashboard != null) dashboard.ActivateDashboard();
                else { target.Show(); target.WindowState = FormWindowState.Maximized; target.BringToFront(); target.Activate(); }
                Hide();
            }
            catch (Exception exception) { var cause = exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception; MessageBox.Show(this, "The " + destination + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private static string[] FormTypeNames(string destination)
        {
            if (destination == "Dashboard") return new[] { "FrontDeskDashboardForm" };
            if (destination == "Client Profiles") return new[] { "ManageClientProfilesForm", "FrontDeskClientProfilesForm", "FrontDeskClientsForm" };
            if (destination == "Inquiries & Quotes") return new[] { "InquiriesQuotesForm", "FrontDeskInquiriesQuotesForm", "FrontDeskInquiriesForm" };
            if (destination == "Print Orders") return new[] { "PrintOrdersForm", "FrontDeskPrintOrdersForm" };
            if (destination == "Feedback & Complaints") return new[] { "LogFeedbackComplaintsForm", "FeedbackComplaintsForm", "FeedbackForm", "FrontDeskFeedbackForm" };
            return Array.Empty<string>();
        }

        private void SignOut()
        {
            var forms = Application.OpenForms.Cast<Form>().Where(form => form != null && form != loginForm && form.GetType().Namespace != null && form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.FrontDesk", StringComparison.Ordinal)).ToArray();
            foreach (var form in forms) if (!form.IsDisposed) form.Close();
            if (loginForm != null && !loginForm.IsDisposed) { if (loginForm.WindowState == FormWindowState.Minimized) loginForm.WindowState = FormWindowState.Normal; loginForm.Show(); loginForm.BringToFront(); loginForm.Activate(); }
        }

        private void NavButtonPaint(object sender, PaintEventArgs e)
        {
            var button = (Button)sender; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; var rect = new Rectangle(2, 2, button.Width - 5, button.Height - 5);
            using (var path = RoundedPath(rect, 9)) using (var brush = new SolidBrush(button == activeNavButton ? Blue : button.BackColor)) e.Graphics.FillPath(brush, path);
            if (button == activeNavButton) using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
            TextRenderer.DrawText(e.Graphics, button.Text, button.Font, new Rectangle(14, 0, button.Width - 22, button.Height), button.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", primary ? 9.5F : 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : Color.FromArgb(203, 213, 225); button.FlatAppearance.BorderSize = primary ? 0 : 1; return button;
        }

        private void AttachWindowDrag(Control control)
        {
            control.MouseDown += delegate(object sender, MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; ReleaseCapture(); SendWindowMessage(Handle, WmNcLButtonDown, HtCaption, IntPtr.Zero); };
        }

        private void DisableMnemonics(Control root)
        {
            var label = root as Label; if (label != null) label.UseMnemonic = false; foreach (Control child in root.Controls) DisableMnemonics(child);
        }

        private static void SetPlaceholder(TextBox box, string text)
        {
            const int EmSetCueBanner = 0x1501;
            SendCueBanner(box, EmSetCueBanner, text);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessage")]
        private static extern IntPtr SendCueBanner(IntPtr handle, int message, IntPtr wParam, string text);
        private static void SendCueBanner(Control control, int message, string text) { SendCueBanner(control.Handle, message, new IntPtr(1), text); }

        private static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath(); var diameter = radius * 2; if (diameter <= 0) { path.AddRectangle(rect); return path; }
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90); path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90); path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90); path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90); path.CloseFigure(); return path;
        }

        private T ApiGet<T>(string path) { return DeserializeApiResponse<T>(ApiRequest("GET", path, null)); }
        private T ApiPost<T>(string path, object payload) { return DeserializeApiResponse<T>(ApiRequest("POST", path, payload)); }
        private T ApiPut<T>(string path, object payload) { return DeserializeApiResponse<T>(ApiRequest("PUT", path, payload)); }

        private string ApiRequest(string method, string path, object payload)
        {
            var baseUri = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, path.TrimStart('/')));
            request.Method = method; request.Accept = "application/json"; request.ContentType = "application/json; charset=utf-8";
            request.Headers["X-Company-Id"] = companyId.ToString(CultureInfo.InvariantCulture); request.Headers["X-Staff-User-Id"] = staffUserId.ToString(CultureInfo.InvariantCulture); request.Timeout = 20000; request.ReadWriteTimeout = 20000;
            if (payload != null) { var bytes = Encoding.UTF8.GetBytes(Json.Serialize(payload)); request.ContentLength = bytes.Length; using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length); }
            try { using (var response = (HttpWebResponse)request.GetResponse()) using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) return reader.ReadToEnd(); }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse; if (response == null) throw new InvalidOperationException("The PrintCraft API request failed: " + exception.Message, exception);
                using (response) using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) throw new InvalidOperationException("PrintCraft API returned HTTP " + (int)response.StatusCode + " " + response.StatusDescription + ": " + ExtractApiError(reader.ReadToEnd()), exception);
            }
        }

        private static string ExtractApiError(string content)
        {
            if (string.IsNullOrWhiteSpace(content)) return string.Empty;
            try { var values = Json.Deserialize<Dictionary<string, object>>(content); if (values != null) foreach (var key in new[] { "error", "detail", "message", "title" }) if (values.ContainsKey(key) && values[key] != null) return Convert.ToString(values[key]); } catch { }
            return content;
        }

        private static T DeserializeApiResponse<T>(string content)
        {
            try { return string.IsNullOrWhiteSpace(content) ? default(T) : Json.Deserialize<T>(content); }
            catch (Exception exception) { throw new InvalidOperationException("The PrintCraft API returned an unreadable response.", exception); }
        }

        private void ShowApiError(string message, Exception exception, IWin32Window owner = null) { MessageBox.Show(owner ?? this, message + " " + exception.Message, "PrintCraft API error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        private string GetUserValue(string column) { return RowText(currentUser, column); }
        private int GetUserInt(string column) { int value; return int.TryParse(GetUserValue(column), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0; }
        private static int GetCompanyId(DataRow row) { int id; var value = RowText(row, "CompanyId"); if (string.IsNullOrWhiteSpace(value)) value = RowText(row, "CompanyID"); return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0 ? id : 1; }
        private static string RowText(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? string.Empty : Convert.ToString(row[column], CultureInfo.CurrentCulture); }
        private static string TextValue(DataRow row, string column) => RowText(row, column);
        private static int IntValue(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0 : Convert.ToInt32(row[column], CultureInfo.InvariantCulture); }
        private static string Php(decimal amount) => "PHP " + amount.ToString("N2", CultureInfo.CurrentCulture);

        private static DataTable ToDataTable(IEnumerable<InvoiceRecord> records)
        {
            var table = new DataTable();
            table.Columns.Add("PaymentId", typeof(int)); table.Columns.Add("ReceiptNumber", typeof(string)); table.Columns.Add("PromoId", typeof(int)); table.Columns.Add("PromoCode", typeof(string)); table.Columns.Add("PrintOrderId", typeof(int)); table.Columns.Add("TicketNumber", typeof(string)); table.Columns.Add("BranchId", typeof(int)); table.Columns.Add("ClientId", typeof(int)); table.Columns.Add("ClientName", typeof(string)); table.Columns.Add("Subtotal", typeof(decimal)); table.Columns.Add("InvoiceTotal", typeof(decimal)); table.Columns.Add("DiscountApplied", typeof(decimal)); table.Columns.Add("LoyaltyPointsRedeemed", typeof(int)); table.Columns.Add("AmountPaid", typeof(decimal)); table.Columns.Add("ChangeDue", typeof(decimal)); table.Columns.Add("BalanceRemaining", typeof(decimal)); table.Columns.Add("PaymentMethod", typeof(string)); table.Columns.Add("IsArchived", typeof(bool)); table.Columns.Add("BillingNotes", typeof(string)); table.Columns.Add("DueDate", typeof(DateTime)); table.Columns.Add("CreatedAt", typeof(DateTime)); table.Columns.Add("PaymentStatus", typeof(string));
            foreach (var item in records)
            {
                var row = table.NewRow(); row["PaymentId"] = item.PaymentId; row["ReceiptNumber"] = item.ReceiptNumber; row["PromoId"] = item.PromoId.HasValue ? (object)item.PromoId.Value : DBNull.Value; row["PromoCode"] = item.PromoCode; row["PrintOrderId"] = item.PrintOrderId; row["TicketNumber"] = item.TicketNumber; row["BranchId"] = item.BranchId; row["ClientId"] = item.ClientId; row["ClientName"] = item.ClientName; row["Subtotal"] = item.Subtotal; row["InvoiceTotal"] = item.InvoiceTotal; row["DiscountApplied"] = item.DiscountApplied; row["LoyaltyPointsRedeemed"] = item.LoyaltyPointsRedeemed; row["AmountPaid"] = item.AmountPaid; row["ChangeDue"] = item.ChangeDue; row["BalanceRemaining"] = item.BalanceRemaining; row["PaymentMethod"] = item.PaymentMethod; row["IsArchived"] = item.IsArchived; row["BillingNotes"] = item.BillingNotes; row["DueDate"] = item.DueDate; row["CreatedAt"] = item.CreatedAt; row["PaymentStatus"] = item.PaymentStatus; table.Rows.Add(row);
            }
            return table;
        }

        private static InvoiceRecord ToInvoice(DataRow row)
        {
            return new InvoiceRecord { PaymentId = IntValue(row, "PaymentId"), ReceiptNumber = TextValue(row, "ReceiptNumber"), PromoId = row.IsNull("PromoId") ? (int?)null : IntValue(row, "PromoId"), PromoCode = TextValue(row, "PromoCode"), PrintOrderId = IntValue(row, "PrintOrderId"), TicketNumber = TextValue(row, "TicketNumber"), BranchId = IntValue(row, "BranchId"), ClientId = IntValue(row, "ClientId"), ClientName = TextValue(row, "ClientName"), Subtotal = Convert.ToDecimal(row["Subtotal"]), InvoiceTotal = Convert.ToDecimal(row["InvoiceTotal"]), DiscountApplied = Convert.ToDecimal(row["DiscountApplied"]), LoyaltyPointsRedeemed = IntValue(row, "LoyaltyPointsRedeemed"), AmountPaid = Convert.ToDecimal(row["AmountPaid"]), ChangeDue = Convert.ToDecimal(row["ChangeDue"]), BalanceRemaining = Convert.ToDecimal(row["BalanceRemaining"]), PaymentMethod = TextValue(row, "PaymentMethod"), IsArchived = Convert.ToBoolean(row["IsArchived"]), BillingNotes = TextValue(row, "BillingNotes"), DueDate = Convert.ToDateTime(row["DueDate"]), CreatedAt = Convert.ToDateTime(row["CreatedAt"]), PaymentStatus = TextValue(row, "PaymentStatus") };
        }

        private sealed class RoundedPanel : Panel
        {
            public int Radius { get; set; } public Color BorderColor { get; set; }
            public RoundedPanel() { Radius = 0; BorderColor = Border; BorderStyle = BorderStyle.FixedSingle; DoubleBuffered = true; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
            protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1)); }
        }
        private sealed class BorderPanel : Panel
        {
            public int Radius { get; set; } public Color BorderColor { get; set; }
            public BorderPanel() { BorderStyle = BorderStyle.FixedSingle; DoubleBuffered = true; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
            protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1)); }
        }
        private sealed class BrandMark : Control
        {
            public BrandMark() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); BackColor = Color.White; }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (var path = RoundedPath(bounds, 8)) using (var background = new SolidBrush(Color.White))
                {
                    e.Graphics.FillPath(background, path); e.Graphics.SetClip(path); var size = Height * 0.78F;
                    using (var pFont = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel)) using (var cFont = new Font("Segoe UI", size * 0.82F, FontStyle.Bold, GraphicsUnit.Pixel)) using (var orange = new SolidBrush(Orange)) using (var navy = new SolidBrush(Blue))
                    { e.Graphics.DrawString("P", pFont, orange, new PointF(Width * 0.08F, Height * 0.03F)); e.Graphics.DrawString("C", cFont, navy, new PointF(Width * 0.39F, Height * 0.22F)); }
                    e.Graphics.ResetClip();
                }
            }
        }

        private sealed class InvoiceRegisterResponse { public List<InvoiceRecord> Invoices { get; set; } = new List<InvoiceRecord>(); public InvoiceMetrics Metrics { get; set; } = new InvoiceMetrics(); public int ArchivedCount { get; set; } }
        private sealed class InvoiceRecord { public int PaymentId { get; set; } public string ReceiptNumber { get; set; } public int? PromoId { get; set; } public string PromoCode { get; set; } public int PrintOrderId { get; set; } public string TicketNumber { get; set; } public int BranchId { get; set; } public int ClientId { get; set; } public string ClientName { get; set; } public decimal Subtotal { get; set; } public decimal InvoiceTotal { get; set; } public decimal DiscountApplied { get; set; } public int LoyaltyPointsRedeemed { get; set; } public decimal AmountPaid { get; set; } public decimal ChangeDue { get; set; } public decimal BalanceRemaining { get; set; } public string PaymentMethod { get; set; } public bool IsArchived { get; set; } public string BillingNotes { get; set; } public DateTime DueDate { get; set; } public DateTime CreatedAt { get; set; } public string PaymentStatus { get; set; } }
        private sealed class InvoiceMetrics { public decimal TodayPaid { get; set; } public decimal MonthPaid { get; set; } public decimal Outstanding { get; set; } public int OverdueCount { get; set; } }
        private sealed class CheckoutLookupResponse { public List<CheckoutOrder> Orders { get; set; } = new List<CheckoutOrder>(); }
        private sealed class PromoLookupResponse { public List<PromoOption> Promos { get; set; } = new List<PromoOption>(); }
        private sealed class PromoOption { public int PromoId { get; set; } public string PromoCode { get; set; } public string Display { get; set; } }
        private sealed class CheckoutOrder { public int PrintOrderId { get; set; } public string TicketNumber { get; set; } public int ClientId { get; set; } public int BranchId { get; set; } public string ClientName { get; set; } public string ProductCategory { get; set; } public decimal TotalAmount { get; set; } public int LoyaltyPoints { get; set; } public DateTime? DueDate { get; set; } public string Status { get; set; } public string Display { get { return TicketNumber + " · " + ClientName; } } }
        private sealed class OfferResponse { public CheckoutOffer Offer { get; set; } public List<RewardOption> Rewards { get; set; } }
        private sealed class CheckoutOffer { public int LoyaltyPoints { get; set; } public string TierName { get; set; } public decimal TierMultiplier { get; set; } public decimal TierDiscount { get; set; } public int PromoId { get; set; } public string PromoCode { get; set; } public bool PromoEligible { get; set; } public decimal PromoDiscount { get; set; } public int RewardId { get; set; } public string RewardCode { get; set; } public int RewardPoints { get; set; } public bool RewardEligible { get; set; } public decimal RewardDiscount { get; set; } public decimal BestDiscount { get; set; } public decimal TotalDue { get; set; } public string DiscountSource { get; set; } }
        private sealed class RewardOption { public int LoyaltyTierId { get; set; } public string TierCode { get; set; } public int RequiredPoints { get; set; } public decimal DiscountPercent { get; set; } public decimal MinimumOrder { get; set; } public string RewardLabel { get; set; } }
        private sealed class CreateInvoiceRequest { public int PrintOrderId { get; set; } public string InvoiceDate { get; set; } public string DueDate { get; set; } public string Status { get; set; } public string PromoCode { get; set; } public int RewardId { get; set; } public int StaffUserId { get; set; } }
        private sealed class UpdateInvoiceRequest { public string DueDate { get; set; } public decimal Discount { get; set; } public string Status { get; set; } public string BillingNotes { get; set; } public bool IsArchived { get; set; } public int StaffUserId { get; set; } }
        private sealed class RecordPaymentRequest { public decimal Amount { get; set; } public string Method { get; set; } public int StaffUserId { get; set; } }
        private sealed class VoidRefundRequest { public string RequestType { get; set; } public decimal Amount { get; set; } public string Reason { get; set; } public int StaffUserId { get; set; } }
        private sealed class MutationResponse { public string InvoiceCode { get; set; } }
    }
}
