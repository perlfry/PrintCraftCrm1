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
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using PrintCraftCrm.UI;
using static PrintCraftCrm.UI.SaaSThemeHelper;

namespace PrintCraftCrm.Forms.FrontDesk
{
    public sealed class LogFeedbackComplaintsForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 41, 59);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color GridDivider = Color.FromArgb(241, 245, 249);
        private readonly DataRow currentUser;
        private readonly LoginForm loginForm;
        private readonly int companyId;
        private readonly int staffUserId;
        private readonly string staffName;
        private readonly string username;
        private readonly List<Button> navigationButtons = new List<Button>();
        private Panel pageHostPanel;
        private Button activeNavButton;
        private DataGridView grid;
        private TextBox searchBox;
        private ComboBox filterBox;
        private FlowLayoutPanel tabs;
        private Label feedbackDetailCode;
        private Label feedbackDetailSubject;
        private Label feedbackDetailMeta;
        private TextBox feedbackDetailMessage;
        private TextBox feedbackDetailConcern;
        private StatusPill feedbackDetailStatus;
        private TextBox feedbackNote;
        private int selectedId;
        private FeedbackOptions options;
        private int archivedCount;

        private const int EmSetCueBanner = 0x1501;

        public LogFeedbackComplaintsForm(DataRow user, LoginForm loginForm)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            currentUser = user;
            this.loginForm = loginForm;
            companyId = GetCompanyId(user);
            staffUserId = GetInt(user, "StaffUserId");
            username = GetText(user, "Username");
            staffName = SaaSThemeHelper.FrontDeskTheme.GetOperatorName(user);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Front Desk";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            KeyPreview = true;
            KeyDown += Form_KeyDown;
            BuildShell();
            BuildFeedbackPage();
            DisableMnemonics(this);
            SaaSThemeHelper.FrontDeskTheme.Apply(this);
        }

        private void BuildShell()
        {
            var rootLayout = new TableLayoutPanel { Name = "rootLayout", Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = Padding.Empty };
            var sidebarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            sidebarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

            var brandHeader = new Panel { Dock = DockStyle.Fill, Height = 84, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            brandHeader.Controls.Add(new BrandMark { Location = new Point(16, 20), Size = new Size(40, 40) });
            brandHeader.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft });
            brandHeader.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true });

            var workspace = new Label { Text = "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            AddNavButton(nav, "Dashboard", false);
            AddNavButton(nav, "Client Profiles", false);
            AddNavButton(nav, "Inquiries & Quotes", false);
            AddNavButton(nav, "Print Orders", false);
            AddNavButton(nav, "Invoices & Payments", false);
            AddNavButton(nav, "Feedback & Complaints", true);
            nav.Resize += delegate { foreach (Control button in nav.Controls) button.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            var footer = new Label { Text = "PRINTCRAFT / FRONT DESK\r\nFront Desk workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            sidebarLayout.Controls.Add(brandHeader, 0, 0);
            sidebarLayout.Controls.Add(workspace, 0, 1);
            sidebarLayout.Controls.Add(nav, 0, 2);
            sidebarLayout.Controls.Add(footer, 0, 3);
            sidebar.Controls.Add(sidebarLayout);

            var rightShell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rightShell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var topBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            const int badgeHeight = 34;
            var badgeTop = (64 - badgeHeight) / 2;
            var displayName = staffName + " · Front Desk";
            var badge = new BorderPanel { Size = new Size(258, badgeHeight), Radius = 18, BackColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, badgeTop) };
            var lblUserBadge = new Label { Text = displayName, Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, UseCompatibleTextRendering = false, BackColor = Color.Transparent };
            SaaSThemeHelper.FrontDeskTheme.ProtectOperatorBadge(this, lblUserBadge);
            badge.Controls.Add(lblUserBadge);
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            signOut.FlatAppearance.BorderColor = Border;
            signOut.FlatAppearance.BorderSize = 1;
            signOut.Click += delegate { SignOut(); };
            var dateLabel = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy", CultureInfo.CurrentCulture).ToUpperInvariant() + "  |  PrintCraft - Main Branch", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            topBar.Controls.Add(badge);
            topBar.Controls.Add(signOut);
            topBar.Controls.Add(dateLabel);
            AttachWindowDrag(topBar);
            AttachWindowDrag(dateLabel);
            AttachWindowDrag(badge);
            AttachWindowDrag(badge.Controls[0]);
            topBar.Resize += delegate
            {
                signOut.Left = topBar.ClientSize.Width - signOut.Width - 20;
                badge.Left = signOut.Left - badge.Width - 10;
                dateLabel.Left = Math.Max(20, badge.Left - dateLabel.Width - 24);
            };
            pageHostPanel = new Panel { Name = "pageHostPanel", Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            rightShell.Controls.Add(topBar, 0, 0);
            rightShell.Controls.Add(pageHostPanel, 0, 1);
            rootLayout.Controls.Add(sidebar, 0, 0);
            rootLayout.Controls.Add(rightShell, 1, 0);
            Controls.Add(rootLayout);
        }

        private void BuildFeedbackPage()
        {
            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  FEEDBACK & COMPLAINTS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Feedback & Complaints", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var logFeedback = ActionButton("＋  Log feedback", true);
            logFeedback.Size = new Size(148, 38);
            logFeedback.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            logFeedback.Click += delegate { OpenFeedbackCreateDialog(); };
            header.Controls.Add(logFeedback);
            header.Resize += delegate { logFeedback.Left = header.ClientSize.Width - logFeedback.Width; };
            page.Controls.Add(header, 0, 0);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));

            var inbox = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 0, 10, 0) };
            var inboxLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            inboxLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            inboxLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            var searchHost = new Panel { Location = new Point(16, 14), Size = new Size(340, 36), BackColor = Color.White };
            searchHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1); };
            searchHost.Controls.Add(new Label { Text = "⌕", Size = new Size(18, 18), Location = new Point(12, 9), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Font = new Font("Segoe UI", 12F), BackColor = Color.White, UseMnemonic = false });
            searchBox = new TextBox { Location = new Point(36, 9), Size = new Size(292, 20), AutoSize = false, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Search case, client, or order" };
            SetCue(searchBox, "Search case, client, or order...");
            searchHost.Controls.Add(searchBox);
            filterBox = new ComboBox { Location = new Point(368, 14), Size = new Size(135, 36), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Filter feedback type" };
            filterBox.DrawItem += OrderFilterDrawItem;
            filterBox.Items.AddRange(new object[] { "All types", "Complaint", "Feedback" });
            filterBox.SelectedIndex = 0;
            toolbar.Controls.Add(searchHost);
            toolbar.Controls.Add(filterBox);
            inboxLayout.Controls.Add(toolbar, 0, 0);

            tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (var label in new[] { "Open", "Resolved", "All feedback", "Archived" })
            {
                var tab = new Button { Text = label == "Archived" ? "Archived (0)" : label, Tag = label, Size = new Size(label == "All feedback" ? 104 : label == "Archived" ? 112 : 82, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                tab.FlatAppearance.BorderSize = 0;
                tab.Click += delegate { tabs.Tag = label; UpdateTabStyles(); LoadInbox(); };
                tab.Paint += delegate(object sender, PaintEventArgs e) { var item = (Button)sender; if (Equals(item.Tag, tabs.Tag)) using (var brush = new SolidBrush(Blue)) e.Graphics.FillRectangle(brush, 0, item.Height - 3, item.Width, 3); };
                tabs.Controls.Add(tab);
            }
            tabs.Tag = "Open";
            UpdateTabStyles();
            inboxLayout.Controls.Add(tabs, 0, 1);

            var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            grid = CreateFeedbackGrid();
            grid.SelectionChanged += FeedbackSelectionChanged;
            grid.CellClick += FeedbackGridCellClick;
            grid.CellPainting += FeedbackGridCellPainting;
            gridHost.Controls.Add(grid);
            inboxLayout.Controls.Add(gridHost, 0, 2);
            inbox.Controls.Add(inboxLayout);
            body.Controls.Add(inbox, 0, 0);

            var detail = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = Padding.Empty };
            var detailLayout = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = false };
            feedbackDetailCode = new Label { Location = new Point(0, 18), Size = new Size(220, 18), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            feedbackDetailStatus = new StatusPill("Pending", ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309")) { Location = new Point(0, 16), Size = new Size(78, 24), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            feedbackDetailSubject = new Label { Location = new Point(0, 46), Size = new Size(340, 24), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true };
            feedbackDetailMeta = new Label { Location = new Point(0, 74), Size = new Size(340, 20), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var messagePanel = new Panel { Location = new Point(0, 104), Size = new Size(340, 82), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(8) };
            messagePanel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, messagePanel.Width - 1, messagePanel.Height - 1); };
            feedbackDetailMessage = new TextBox { Dock = DockStyle.Fill, ForeColor = ColorTranslator.FromHtml("#334155"), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Font = new Font("Segoe UI", 8.5F), Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, WordWrap = true };
            messagePanel.Controls.Add(feedbackDetailMessage);
            var timelinePanel = new Panel { Location = new Point(0, 198), Size = new Size(340, 96), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(8) };
            timelinePanel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, timelinePanel.Width - 1, timelinePanel.Height - 1); };
            timelinePanel.Controls.Add(new Label { Text = "CASE TIMELINE", Location = new Point(8, 6), Size = new Size(200, 16), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            feedbackDetailConcern = new TextBox { Location = new Point(8, 24), Size = new Size(320, 62), ForeColor = ColorTranslator.FromHtml("#334155"), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Font = new Font("Segoe UI", 8F), Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, WordWrap = true };
            timelinePanel.Controls.Add(feedbackDetailConcern);
            var addNoteLabel = new Label { Text = "Add resolution note", Location = new Point(0, 306), Size = new Size(340, 18), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            var noteHost = new Panel { Location = new Point(0, 326), Size = new Size(340, 36), BackColor = Color.White };
            noteHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, noteHost.Width - 1, noteHost.Height - 1); };
            feedbackNote = new TextBox { Location = new Point(12, 9), Size = new Size(316, 20), BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), AutoSize = false };
            SetCue(feedbackNote, "Add a resolution note...");
            noteHost.Controls.Add(feedbackNote);
            var addNote = ActionButton("Add note", false);
            addNote.Location = new Point(0, 374);
            addNote.Size = new Size(150, 38);
            addNote.FlatStyle = FlatStyle.Flat;
            addNote.BackColor = Color.White;
            addNote.ForeColor = ColorTranslator.FromHtml("#64748B");
            addNote.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1");
            addNote.FlatAppearance.BorderSize = 1;
            addNote.Click += delegate { AddFeedbackNote(); };
            var resolve = ActionButton("Mark as resolved", true);
            resolve.Location = new Point(160, 374);
            resolve.Size = new Size(180, 38);
            resolve.BackColor = Orange;
            resolve.ForeColor = Color.White;
            resolve.FlatAppearance.BorderColor = Orange;
            resolve.Click += delegate { ResolveFeedback(); };
            detailLayout.Controls.Add(feedbackDetailCode);
            detailLayout.Controls.Add(feedbackDetailStatus);
            detailLayout.Controls.Add(feedbackDetailSubject);
            detailLayout.Controls.Add(feedbackDetailMeta);
            detailLayout.Controls.Add(messagePanel);
            detailLayout.Controls.Add(timelinePanel);
            detailLayout.Controls.Add(addNoteLabel);
            detailLayout.Controls.Add(noteHost);
            detailLayout.Controls.Add(addNote);
            detailLayout.Controls.Add(resolve);
            detailLayout.Resize += delegate
            {
                var width = detailLayout.ClientSize.Width;
                feedbackDetailCode.Width = Math.Max(0, width - feedbackDetailStatus.Width - 12);
                feedbackDetailStatus.Left = Math.Max(0, width - feedbackDetailStatus.Width);
                feedbackDetailSubject.Width = width;
                feedbackDetailMeta.Width = width;
                messagePanel.Width = width;
                feedbackDetailConcern.Width = Math.Max(0, width - 16);
                noteHost.Width = width;
                feedbackNote.Width = Math.Max(0, width - 24);
                var leftWidth = Math.Max(90, (width - 10) / 2);
                addNote.Width = leftWidth;
                resolve.Left = leftWidth + 10;
                resolve.Width = Math.Max(90, width - resolve.Left);
            };
            detail.Controls.Add(detailLayout);
            body.Controls.Add(detail, 1, 0);
            page.Controls.Add(body, 0, 1);
            pageHostPanel.Controls.Add(page);

            searchBox.TextChanged += delegate { LoadInbox(); };
            filterBox.SelectedIndexChanged += delegate { LoadInbox(); };
            try
            {
                options = ApiGet<FeedbackOptions>("api/frontdesk/feedback-complaints/options");
                LoadInbox();
            }
            catch (Exception exception)
            {
                ShowApiError("Feedback cases could not be loaded.", exception);
            }
        }

        private DataGridView CreateFeedbackGrid()
        {
            var result = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 46 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = GridDivider, Margin = Padding.Empty };
            StyleGrid(result, false);
            result.Columns.Add(new DataGridViewTextBoxColumn { Name = "Type", DataPropertyName = "Type", HeaderText = "CASE", FillWeight = 100, MinimumWidth = 72 });
            result.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "ORDER", FillWeight = 100, MinimumWidth = 82 });
            result.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientName", DataPropertyName = "ClientName", HeaderText = "CUSTOMER", FillWeight = 130, MinimumWidth = 140 });
            result.Columns.Add(new DataGridViewTextBoxColumn { Name = "ResolutionStatus", DataPropertyName = "ResolutionStatus", HeaderText = "STATUS", FillWeight = 100, MinimumWidth = 100 });
            result.Columns.Add(new DataGridViewTextBoxColumn { Name = "CreatedAt", DataPropertyName = "CreatedAt", HeaderText = "RECEIVED", FillWeight = 100, MinimumWidth = 95, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            result.Columns.Add(new DataGridViewLinkColumn { Name = "FeedbackDetails", HeaderText = "ACTION", Text = "View details →", UseColumnTextForLinkValue = true, FillWeight = 16, MinimumWidth = 105, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight, ForeColor = Blue, SelectionForeColor = Blue, BackColor = Color.White, SelectionBackColor = GridSelection, Padding = new Padding(4, 0, 12, 0), Font = new Font("Segoe UI", 9F, FontStyle.Bold) } });
            return result;
        }

        private void LoadInbox()
        {
            if (grid == null || tabs == null) return;
            try
            {
                var type = filterBox.SelectedIndex <= 0 ? string.Empty : Convert.ToString(filterBox.SelectedItem);
                var path = "api/frontdesk/feedback-complaints/cases?search=" + Uri.EscapeDataString(searchBox.Text.Trim()) + "&type=" + Uri.EscapeDataString(type ?? string.Empty) + "&tab=" + Uri.EscapeDataString(Convert.ToString(tabs.Tag));
                var response = ApiGet<FeedbackInbox>(path);
                archivedCount = response == null ? 0 : response.ArchivedCount;
                var cases = response == null || response.Cases == null ? new List<FeedbackCase>() : response.Cases;
                grid.DataSource = ToCaseTable(cases);
                if (grid.Columns["Type"] != null) grid.Columns["Type"].HeaderText = "CASE";
                if (grid.Columns["TicketNumber"] != null) grid.Columns["TicketNumber"].HeaderText = "ORDER";
                if (grid.Columns["ClientName"] != null) { grid.Columns["ClientName"].HeaderText = "CUSTOMER"; grid.Columns["ClientName"].MinimumWidth = 140; grid.Columns["ClientName"].FillWeight = 130F; }
                if (grid.Columns["ResolutionStatus"] != null) grid.Columns["ResolutionStatus"].HeaderText = "STATUS";
                if (grid.Columns["CreatedAt"] != null) { grid.Columns["CreatedAt"].HeaderText = "RECEIVED"; grid.Columns["CreatedAt"].DefaultCellStyle.Format = "dd MMM yyyy"; }
                foreach (DataGridViewRow row in grid.Rows) row.Height = 46;
                foreach (Control control in tabs.Controls)
                {
                    var tab = control as Button;
                    if (tab != null && Convert.ToString(tab.Tag) == "Archived") tab.Text = "Archived (" + archivedCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
                }
                if (grid.Rows.Count > 0)
                {
                    if (grid.SelectedRows.Count == 0)
                    {
                        grid.Rows[0].Selected = true;
                        if (grid.CurrentCell == null && grid.Rows[0].Cells.Count > 0) grid.CurrentCell = grid.Rows[0].Cells[0];
                    }
                    FeedbackSelectionChanged(grid, EventArgs.Empty);
                }
                else ClearFeedbackDetails();
            }
            catch (Exception exception)
            {
                ShowApiError("Feedback cases could not be loaded.", exception);
            }
        }

        private void FeedbackGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "FeedbackDetails") return;
            var row = SelectedDataRow(e.RowIndex);
            if (row == null) return;
            selectedId = IntValue(row, "FeedbackId");
            if (IsArchived(row))
            {
                if (MessageBox.Show(this, "Restore this feedback case to the active list?", "Restore case", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                SetArchived(selectedId, false);
                return;
            }
            OpenFeedbackDetailsDialog(row);
        }

        private void FeedbackGridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var view = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            var column = grid.Columns[e.ColumnIndex].Name;
            if (column == "ClientName")
            {
                e.PaintBackground(e.CellBounds, true);
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, e.CellBounds.Height - 8);
                using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, TextValue(row, "ClientName"), bold, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "ResolutionStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsArchived(row);
                var status = archived ? "Archived" : TextValue(row, "ResolutionStatus");
                var fill = archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Resolved" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#F8FAFC");
                var fore = archived ? ColorTranslator.FromHtml("#64748B") : status == "Resolved" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : Blue;
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 24) / 2, 82, 24);
                using (var path = RoundedPath(pill, 12)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "FeedbackDetails")
            {
                e.PaintBackground(e.CellBounds, true);
                using (var font = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, IsArchived(row) ? "Restore →" : "View details →", font, e.CellBounds, IsArchived(row) ? ColorTranslator.FromHtml("#15803D") : Blue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void FeedbackSelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow();
            if (row == null) return;
            selectedId = IntValue(row, "FeedbackId");
            if (feedbackNote != null) feedbackNote.Clear();
            if (feedbackDetailCode != null)
            {
                var caseYear = row.IsNull("CreatedAt") ? DateTime.Today.Year : Convert.ToDateTime(row["CreatedAt"], CultureInfo.CurrentCulture).Year;
                feedbackDetailCode.Text = "CASE-" + caseYear.ToString(CultureInfo.InvariantCulture) + selectedId.ToString("D4") + " · " + TextValue(row, "Type");
            }
            if (feedbackDetailSubject != null) feedbackDetailSubject.Text = TextValue(row, "Subject").Trim();
            if (feedbackDetailMeta != null) feedbackDetailMeta.Text = TextValue(row, "ClientName") + (string.IsNullOrWhiteSpace(TextValue(row, "TicketNumber")) ? string.Empty : " · " + TextValue(row, "TicketNumber"));
            if (feedbackDetailStatus != null)
            {
                var archived = IsArchived(row);
                var status = archived ? "Archived" : TextValue(row, "ResolutionStatus");
                feedbackDetailStatus.Text = status;
                feedbackDetailStatus.SetColors(archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Resolved" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#F8FAFC"), archived ? ColorTranslator.FromHtml("#64748B") : status == "Resolved" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : Blue);
            }
            if (feedbackDetailMessage != null) feedbackDetailMessage.Text = TextValue(row, "Message");
            if (feedbackDetailConcern != null)
            {
                var created = row.IsNull("CreatedAt") ? "Creation time unavailable" : "Created " + Convert.ToDateTime(row["CreatedAt"], CultureInfo.CurrentCulture).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture);
                var notes = TextValue(row, "ResolutionNotes");
                feedbackDetailConcern.Text = created + Environment.NewLine + (string.IsNullOrWhiteSpace(notes) ? "No resolution notes yet." : notes.Replace("\n", Environment.NewLine));
            }
        }

        private void ClearFeedbackDetails()
        {
            selectedId = 0;
            if (feedbackDetailCode != null) feedbackDetailCode.Text = "Select a feedback case";
            if (feedbackDetailSubject != null) feedbackDetailSubject.Text = string.Empty;
            if (feedbackDetailMeta != null) feedbackDetailMeta.Text = string.Empty;
            if (feedbackDetailMessage != null) feedbackDetailMessage.Text = string.Empty;
            if (feedbackDetailConcern != null) feedbackDetailConcern.Text = string.Empty;
            if (feedbackDetailStatus != null) { feedbackDetailStatus.Text = "Pending"; feedbackDetailStatus.SetColors(ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309")); }
            if (feedbackNote != null) feedbackNote.Clear();
        }

        private void AddFeedbackNote()
        {
            var row = SelectedDataRow();
            if (selectedId == 0 || row == null) { WarnSelectCase(); return; }
            if (IsArchived(row)) return;
            if (string.IsNullOrWhiteSpace(feedbackNote.Text))
            {
                MessageBox.Show(this, "Enter a resolution note before adding it.", "Note required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show(this, "Add this note to the case timeline?", "Confirm note", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPost<MutationResponse>("api/frontdesk/feedback-complaints/cases/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/notes", new { StaffUserId = staffUserId, Note = feedbackNote.Text.Trim() });
                feedbackNote.Clear();
                LoadInbox();
                MessageBox.Show(this, "The case note was added successfully.", "Note added", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowApiError("The case note could not be added.", exception); }
        }

        private void ResolveFeedback()
        {
            var row = SelectedDataRow();
            if (selectedId == 0 || row == null) { WarnSelectCase(); return; }
            if (IsArchived(row)) return;
            if (MessageBox.Show(this, "Mark this customer case as resolved?", "Confirm resolution", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPut<MutationResponse>("api/frontdesk/feedback-complaints/cases/" + selectedId.ToString(CultureInfo.InvariantCulture), new { StaffUserId = staffUserId, Type = TextValue(row, "Type"), Subject = TextValue(row, "Subject"), Message = TextValue(row, "Message"), ResolutionStatus = "Resolved" });
                LoadInbox();
                MessageBox.Show(this, "The customer case was marked as resolved.", "Case resolved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowApiError("The customer case could not be marked as resolved.", exception); }
        }

        private void OpenFeedbackCreateDialog()
        {
            if (options == null) { ShowApiError("Feedback form options are not available.", new InvalidOperationException("Reload the page and try again.")); return; }
            using (var dialog = new Form { Text = "Log feedback", ClientSize = new Size(720, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = true, Font = Font, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi })
            {
                dialog.Controls.Add(new Label { Text = "Log feedback", Location = new Point(28, 22), Size = new Size(664, 30), AutoSize = false, ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Record customer feedback or service complaints and link to a print order.", Location = new Point(28, 56), Size = new Size(664, 20), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent });
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(664, 348), Radius = 12, BackColor = ColorTranslator.FromHtml("#F8FAFC"), BorderColor = ColorTranslator.FromHtml("#E2E8F0") };
                var client = CreateOptionCombo(24, 40, 300, options.Clients, "DisplayName", "ClientId");
                var ticket = CreateOptionCombo(340, 40, 300, options.Orders, "TicketNumber", "PrintOrderId");
                var type = CreateDropDown(24, 126, 200); type.Items.AddRange(new object[] { "Feedback", "Complaint" }); type.SelectedIndex = 0;
                var status = CreateDropDown(242, 126, 200); status.Items.AddRange(new object[] { "Pending", "In Progress" }); status.SelectedIndex = 0;
                var subject = CreateDropDown(460, 126, 180);
                subject.Items.AddRange(new object[] { "Print Quality / Color Issue", "Late Turnaround / Delivery", "Wrong Size or Finishing", "Billing / Invoice Inquiry", "General Service Feedback", "Other" });
                subject.SelectedIndex = 0;
                var message = new TextBox { Location = new Point(24, 212), Size = new Size(616, 96), Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9.5F), MaxLength = 1000 };
                foreach (var combo in new[] { client, ticket, type, status }) combo.DrawItem += OrderFilterDrawItem;
                Action filterTicketsForClient = delegate
                {
                    var clientId = client.SelectedValue == null ? 0 : Convert.ToInt32(client.SelectedValue, CultureInfo.InvariantCulture);
                    var clientOrders = options.Orders.Where(order => order.ClientId == clientId).ToList();
                    ticket.DataSource = null;
                    ticket.Items.Clear();
                    ticket.DataSource = clientOrders;
                    ticket.DisplayMember = "TicketNumber";
                    ticket.ValueMember = "PrintOrderId";
                    ticket.Enabled = clientOrders.Count > 0;
                    if (clientOrders.Count > 0) ticket.SelectedIndex = 0;
                };
                client.SelectedValueChanged += delegate { filterTicketsForClient(); };
                filterTicketsForClient();
                SetCue(message, "Describe the customer's feedback or issue...");
                card.Controls.Add(FeedbackFormLabel("Client *", 24, 20, 300));
                card.Controls.Add(FeedbackFormLabel("Print Order Ticket *", 340, 20, 300));
                card.Controls.Add(FeedbackFormLabel("Type *", 24, 106, 200));
                card.Controls.Add(FeedbackFormLabel("Resolution Status *", 242, 106, 200));
                card.Controls.Add(FeedbackFormLabel("Subject *", 460, 106, 180));
                card.Controls.Add(FeedbackFormLabel("Customer Message / Concern *", 24, 192, 616));
                card.Controls.Add(client); card.Controls.Add(ticket); card.Controls.Add(type); card.Controls.Add(status); card.Controls.Add(subject); card.Controls.Add(message);
                dialog.Controls.Add(card);
                var cancel = ActionButton("Cancel", false);
                cancel.Location = new Point(460, 458); cancel.Size = new Size(96, 38); cancel.FlatStyle = FlatStyle.Flat; cancel.BackColor = Color.White; cancel.ForeColor = ColorTranslator.FromHtml("#64748B"); cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1; cancel.DialogResult = DialogResult.Cancel;
                var create = ActionButton("Create case", true);
                create.Location = new Point(568, 458); create.Size = new Size(124, 38); create.BackColor = Orange; create.ForeColor = Color.White; create.FlatAppearance.BorderColor = Orange;
                create.Click += delegate
                {
                    if (client.SelectedValue == null || ticket.SelectedValue == null || type.SelectedItem == null || status.SelectedItem == null || subject.SelectedItem == null || string.IsNullOrWhiteSpace(message.Text))
                    {
                        MessageBox.Show(dialog, "Please complete all required fields before creating the case.", "Feedback details required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (MessageBox.Show(dialog, "Are you sure you want to create this customer case?", "Confirm create", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        ApiPost<MutationResponse>("api/frontdesk/feedback-complaints/cases", new { StaffUserId = staffUserId, ClientId = Convert.ToInt32(client.SelectedValue, CultureInfo.InvariantCulture), PrintOrderId = Convert.ToInt32(ticket.SelectedValue, CultureInfo.InvariantCulture), Type = Convert.ToString(type.SelectedItem), Subject = Convert.ToString(subject.SelectedItem), Message = message.Text.Trim(), ResolutionStatus = Convert.ToString(status.SelectedItem) });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { ShowApiError("The customer case could not be created.", exception, dialog); }
                };
                dialog.Controls.Add(cancel); dialog.Controls.Add(create); dialog.CancelButton = cancel; dialog.AcceptButton = create;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Log feedback", "Record customer feedback or service complaints and link to a print order.");
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadInbox();
            }
        }

        private void OpenFeedbackDetailsDialog(DataRow row)
        {
            if (row == null) return;
            var feedbackId = IntValue(row, "FeedbackId");
            using (var dialog = new Form { Text = "Feedback case details", ClientSize = new Size(720, 540), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = true, Font = Font, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi })
            {
                dialog.Controls.Add(new Label { Text = "Feedback case details", Location = new Point(28, 22), Size = new Size(664, 30), AutoSize = false, ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Review case information and update the resolution details.", Location = new Point(28, 56), Size = new Size(664, 20), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent });
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(664, 428), Radius = 12, BackColor = ColorTranslator.FromHtml("#F8FAFC"), BorderColor = ColorTranslator.FromHtml("#E2E8F0") };
                Func<string, int, int, int, TextBox> valueBox = delegate(string text, int x, int y, int width) { return new TextBox { Text = string.IsNullOrWhiteSpace(text) ? "N/A" : text, Location = new Point(x, y), Size = new Size(width, 30), ReadOnly = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Font = new Font("Segoe UI", 9F) }; };
                var client = valueBox(TextValue(row, "ClientName"), 24, 40, 300);
                var company = valueBox(TextValue(row, "CompanyName"), 340, 40, 300);
                var ticket = valueBox(TextValue(row, "TicketNumber"), 24, 104, 300);
                var created = valueBox(row.IsNull("CreatedAt") ? string.Empty : Convert.ToDateTime(row["CreatedAt"], CultureInfo.CurrentCulture).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture), 340, 104, 300);
                var type = CreateDropDown(24, 168, 200); type.Items.AddRange(new object[] { "Feedback", "Complaint" }); SelectText(type, TextValue(row, "Type"));
                var status = CreateDropDown(242, 168, 200); status.Items.AddRange(new object[] { "Pending", "In Progress", "Resolved" }); SelectText(status, TextValue(row, "ResolutionStatus"));
                type.DrawItem += OrderFilterDrawItem; status.DrawItem += OrderFilterDrawItem;
                var subject = new TextBox { Text = TextValue(row, "Subject"), Location = new Point(24, 232), Size = new Size(616, 32), Font = new Font("Segoe UI", 9.5F), MaxLength = 150 };
                var message = new TextBox { Text = TextValue(row, "Message"), Location = new Point(24, 298), Size = new Size(616, 108), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 1000, Font = new Font("Segoe UI", 9.5F) };
                SetCue(subject, "Enter concise subject...");
                SetCue(message, "Describe the customer's feedback or issue...");
                card.Controls.Add(FeedbackFormLabel("Client Name", 24, 20, 300)); card.Controls.Add(FeedbackFormLabel("Company", 340, 20, 300));
                card.Controls.Add(FeedbackFormLabel("Print Order", 24, 84, 300)); card.Controls.Add(FeedbackFormLabel("Created At", 340, 84, 300));
                card.Controls.Add(FeedbackFormLabel("Case Type *", 24, 148, 200)); card.Controls.Add(FeedbackFormLabel("Resolution Status *", 242, 148, 200));
                card.Controls.Add(FeedbackFormLabel("Subject *", 24, 212, 616)); card.Controls.Add(FeedbackFormLabel("Customer Message *", 24, 278, 616));
                card.Controls.Add(client); card.Controls.Add(company); card.Controls.Add(ticket); card.Controls.Add(created); card.Controls.Add(type); card.Controls.Add(status); card.Controls.Add(subject); card.Controls.Add(message); dialog.Controls.Add(card);
                var archive = ActionButton("Archive case", false);
                archive.Location = new Point(28, 548); archive.Size = new Size(136, 38); archive.FlatStyle = FlatStyle.Flat; archive.BackColor = Color.White; archive.ForeColor = ColorTranslator.FromHtml("#DC2626"); archive.Font = new Font("Segoe UI", 9F, FontStyle.Bold); archive.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#DC2626"); archive.FlatAppearance.BorderSize = 1;
                var cancel = ActionButton("Cancel", false);
                cancel.Location = new Point(460, 548); cancel.Size = new Size(96, 38); cancel.FlatStyle = FlatStyle.Flat; cancel.BackColor = Color.White; cancel.ForeColor = ColorTranslator.FromHtml("#64748B"); cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1; cancel.DialogResult = DialogResult.Cancel;
                var save = ActionButton("Save changes", true);
                save.Location = new Point(568, 548); save.Size = new Size(124, 38); save.BackColor = Orange; save.ForeColor = Color.White; save.FlatAppearance.BorderColor = Orange;
                archive.Click += delegate
                {
                    if (MessageBox.Show(dialog, "Archive this feedback case? It will remain available under Archived.", "Confirm archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (SetArchived(feedbackId, true)) { dialog.DialogResult = DialogResult.OK; dialog.Close(); }
                };
                save.Click += delegate
                {
                    if (type.SelectedItem == null || status.SelectedItem == null || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text))
                    {
                        MessageBox.Show(dialog, "Please complete all required fields before saving.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (MessageBox.Show(dialog, "Save changes to this feedback case?", "Confirm changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        ApiPut<MutationResponse>("api/frontdesk/feedback-complaints/cases/" + feedbackId.ToString(CultureInfo.InvariantCulture), new { StaffUserId = staffUserId, Type = Convert.ToString(type.SelectedItem), Subject = subject.Text.Trim(), Message = message.Text.Trim(), ResolutionStatus = Convert.ToString(status.SelectedItem) });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { ShowApiError("The feedback case could not be updated.", exception, dialog); }
                };
                dialog.Controls.Add(archive); dialog.Controls.Add(cancel); dialog.Controls.Add(save); dialog.CancelButton = cancel; dialog.AcceptButton = save;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Feedback case details", "Review case information and update the resolution details.");
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadInbox();
            }
        }

        private bool SetArchived(int feedbackId, bool archived)
        {
            try
            {
                ApiPut<MutationResponse>("api/frontdesk/feedback-complaints/cases/" + feedbackId.ToString(CultureInfo.InvariantCulture) + "/archive", new { StaffUserId = staffUserId, Archived = archived });
                LoadInbox();
                return true;
            }
            catch (Exception exception)
            {
                ShowApiError("The feedback case could not be updated.", exception);
                return false;
            }
        }

        private void SendFeedbackNotification()
        {
            var row = SelectedDataRow();
            if (selectedId == 0 || row == null) { WarnSelectCase(); return; }
            var orderId = IntValue(row, "PrintOrderId");
            var email = TextValue(row, "EmailAddress");
            if (orderId <= 0 || string.IsNullOrWhiteSpace(email)) { MessageBox.Show(this, "This case needs a linked print order and customer email address before an email can be sent.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Send a feedback update to " + email + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var message = "Update on '" + TextValue(row, "Subject") + "': " + TextValue(row, "ResolutionStatus") + ".";
                var result = ApiPost<EmailResult>("api/frontdesk/feedback-complaints/cases/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/email", new { StaffUserId = staffUserId, Subject = "Update on your PrintCraft feedback case", Message = message });
                ShowEmailResult(result);
            }
            catch (Exception exception) { ShowApiError("The feedback email could not be processed.", exception); }
        }

        private void ShowNotificationDialog()
        {
            if (options == null) { ShowApiError("Customer email options are not available.", new InvalidOperationException("Reload the page and try again.")); return; }
            using (var dialog = new Form { Text = "Send Customer Email", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ClientSize = new Size(420, 270), Font = Font, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var clients = options.Clients.ToList();
                var client = new ComboBox { Left = 22, Top = 45, Width = 370, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = clients, DisplayMember = "DisplayName", ValueMember = "ClientId" };
                var subject = new TextBox { Left = 22, Top = 100, Width = 370, Height = 30, Text = "An update from PrintCraft", MaxLength = 200 };
                var message = new TextBox { Left = 22, Top = 142, Width = 370, Height = 55, Multiline = true, Text = "Thank you for choosing PrintCraft. Please contact our front desk if you need help with your order.", MaxLength = 1000 };
                SetCue(subject, "Enter an email subject...");
                SetCue(message, "Write a message for the customer...");
                var send = ActionButton("Send Email", true); send.Left = 252; send.Top = 218; send.Width = 140;
                send.Click += delegate
                {
                    if (client.SelectedValue == null || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text))
                    {
                        MessageBox.Show(this, "Select a customer and enter an email subject and message.", "Email details required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var clientId = Convert.ToInt32(client.SelectedValue, CultureInfo.InvariantCulture);
                    var email = clients.Where(candidate => candidate.ClientId == clientId).Select(candidate => candidate.EmailAddress).FirstOrDefault();
                    var order = options.Orders.FirstOrDefault(candidate => candidate.ClientId == clientId && !candidate.IsArchived);
                    if (string.IsNullOrWhiteSpace(email) || order == null)
                    {
                        MessageBox.Show(this, "The selected customer needs a valid email address and a linked print order before email can be sent.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (MessageBox.Show(this, "Send this email to " + email + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        var result = ApiPost<EmailResult>("api/frontdesk/feedback-complaints/emails", new { StaffUserId = staffUserId, PrintOrderId = order.PrintOrderId, Subject = subject.Text.Trim(), Message = message.Text.Trim() });
                        ShowEmailResult(result, dialog);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { ShowApiError("The customer email could not be processed.", exception, dialog); }
                };
                dialog.Controls.Add(new Label { Text = "Customer", Left = 22, Top = 20, AutoSize = true }); dialog.Controls.Add(client);
                dialog.Controls.Add(new Label { Text = "Email subject", Left = 22, Top = 82, AutoSize = true }); dialog.Controls.Add(subject);
                dialog.Controls.Add(new Label { Text = "Email message", Left = 22, Top = 124, AutoSize = true }); dialog.Controls.Add(message); dialog.Controls.Add(send);
                dialog.ShowDialog(this);
            }
        }

        private void Form_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.E && e.Shift)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ShowNotificationDialog();
            }
            else if (e.Control && e.KeyCode == Keys.E)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                SendFeedbackNotification();
            }
        }

        private void ShowEmailResult(EmailResult result, IWin32Window owner = null)
        {
            var message = result != null && result.Delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo).";
            MessageBox.Show(owner ?? this, message, result != null && result.Delivered ? "Email sent" : "Email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UpdateTabStyles()
        {
            foreach (Button tab in tabs.Controls) tab.ForeColor = Equals(tab.Tag, tabs.Tag) ? Blue : Muted;
            tabs.Invalidate();
        }

        private void OrderFilterDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            e.DrawBackground();
            var combo = (ComboBox)sender;
            var text = combo.GetItemText(combo.Items[e.Index]);
            TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, ColorTranslator.FromHtml("#1E293B"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.LeftAndRightPadding);
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus) e.DrawFocusRectangle();
        }

        private T ApiGet<T>(string relativeUrl) { return SendApiRequest<T>("GET", relativeUrl, null); }
        private T ApiPost<T>(string relativeUrl, object body) { return SendApiRequest<T>("POST", relativeUrl, body); }
        private T ApiPut<T>(string relativeUrl, object body) { return SendApiRequest<T>("PUT", relativeUrl, body); }

        private T SendApiRequest<T>(string method, string relativeUrl, object body)
        {
            var baseUri = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri();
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
                    var detail = ApiErrorMessage(reader.ReadToEnd());
                    throw new InvalidOperationException("PrintCraft API returned HTTP " + (int)response.StatusCode + " " + response.StatusDescription + (string.IsNullOrWhiteSpace(detail) ? string.Empty : ": " + detail), exception);
                }
            }
        }

        private static string ApiErrorMessage(string json)
        {
            try
            {
                var values = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
                if (values == null) return json;
                foreach (var key in new[] { "error", "detail", "title", "message" })
                    if (values.ContainsKey(key) && values[key] != null && !string.IsNullOrWhiteSpace(Convert.ToString(values[key], CultureInfo.InvariantCulture))) return Convert.ToString(values[key], CultureInfo.InvariantCulture);
            }
            catch { }
            return json;
        }

        private static DataTable ToCaseTable(IList<FeedbackCase> cases)
        {
            var table = new DataTable();
            table.Columns.Add("FeedbackId", typeof(int));
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("PrintOrderId", typeof(int));
            table.Columns.Add("ClientName", typeof(string));
            table.Columns.Add("CompanyName", typeof(string));
            table.Columns.Add("EmailAddress", typeof(string));
            table.Columns.Add("TicketNumber", typeof(string));
            table.Columns.Add("Type", typeof(string));
            table.Columns.Add("Subject", typeof(string));
            table.Columns.Add("Message", typeof(string));
            table.Columns.Add("ResolutionStatus", typeof(string));
            table.Columns.Add("CreatedAt", typeof(DateTime));
            table.Columns.Add("IsArchived", typeof(bool));
            table.Columns.Add("ResolutionNotes", typeof(string));
            foreach (var item in cases)
            {
                var row = table.NewRow();
                row["FeedbackId"] = item.FeedbackId;
                row["ClientId"] = item.ClientId;
                row["PrintOrderId"] = item.PrintOrderId;
                row["ClientName"] = item.ClientName ?? string.Empty;
                row["CompanyName"] = item.CompanyName ?? string.Empty;
                row["EmailAddress"] = item.EmailAddress ?? string.Empty;
                row["TicketNumber"] = item.TicketNumber ?? string.Empty;
                row["Type"] = item.Type ?? string.Empty;
                row["Subject"] = item.Subject ?? string.Empty;
                row["Message"] = item.Message ?? string.Empty;
                row["ResolutionStatus"] = item.ResolutionStatus ?? string.Empty;
                row["CreatedAt"] = item.CreatedAt.HasValue ? (object)item.CreatedAt.Value : DBNull.Value;
                row["IsArchived"] = item.IsArchived;
                row["ResolutionNotes"] = item.ResolutionNotes ?? string.Empty;
                table.Rows.Add(row);
            }
            return table;
        }

        private DataRow SelectedDataRow(int rowIndex = -1)
        {
            if (grid == null) return null;
            DataGridViewRow selected = rowIndex >= 0 && rowIndex < grid.Rows.Count ? grid.Rows[rowIndex] : grid.SelectedRows.Count > 0 ? grid.SelectedRows[0] : null;
            var view = selected == null ? null : selected.DataBoundItem as DataRowView;
            return view == null ? null : view.Row;
        }

        private static bool IsArchived(DataRow row)
        {
            return row != null && row.Table.Columns.Contains("IsArchived") && !row.IsNull("IsArchived") && Convert.ToBoolean(row["IsArchived"], CultureInfo.InvariantCulture);
        }

        private static int GetCompanyId(DataRow row)
        {
            if (row == null || row.Table == null || !row.Table.Columns.Contains("CompanyId") || row.IsNull("CompanyId")) return 1;
            int value;
            return int.TryParse(Convert.ToString(row["CompanyId"], CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value > 0 ? value : 1;
        }

        private static int GetInt(DataRow row, string column)
        {
            if (row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column)) return 0;
            return Convert.ToInt32(row[column], CultureInfo.InvariantCulture);
        }

        private static string GetText(DataRow row, string column)
        {
            return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? string.Empty : Convert.ToString(row[column], CultureInfo.CurrentCulture);
        }

        private static int IntValue(DataRow row, string column) { return GetInt(row, column); }
        private static string TextValue(DataRow row, string column) { return GetText(row, column); }

        private void WarnSelectCase()
        {
            MessageBox.Show(this, "Select a feedback case first.", "Feedback case required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ShowApiError(string message, Exception exception, IWin32Window owner = null)
        {
            MessageBox.Show(owner ?? this, message + " " + exception.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void SetCue(TextBox textBox, string placeholder)
        {
            textBox.HandleCreated += delegate { SendMessage(textBox.Handle, EmSetCueBanner, new IntPtr(1), placeholder); };
            if (textBox.IsHandleCreated) SendMessage(textBox.Handle, EmSetCueBanner, new IntPtr(1), placeholder);
        }

        private static ComboBox CreateDropDown(int x, int y, int width)
        {
            return new ComboBox { Location = new Point(x, y), Size = new Size(width, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F) };
        }

        private static ComboBox CreateOptionCombo<T>(int x, int y, int width, IList<T> items, string displayMember, string valueMember)
        {
            return new ComboBox { Location = new Point(x, y), Size = new Size(width, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F), DataSource = items.ToList(), DisplayMember = displayMember, ValueMember = valueMember };
        }

        private static void SelectText(ComboBox combo, string value)
        {
            for (var index = 0; index < combo.Items.Count; index++)
                if (string.Equals(combo.GetItemText(combo.Items[index]), value, StringComparison.OrdinalIgnoreCase)) { combo.SelectedIndex = index; return; }
        }

        private void AddNavButton(Control parent, string text, bool current)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += NavButtonPaint;
            button.Click += delegate { Navigate(text); };
            navigationButtons.Add(button);
            parent.Controls.Add(button);
            if (current) { activeNavButton = button; button.Invalidate(); }
        }

        private void Navigate(string target)
        {
            if (target == "Feedback & Complaints") return;
            Form form = null;
            foreach (Form openForm in Application.OpenForms.Cast<Form>().ToArray())
                if (openForm != null && !openForm.IsDisposed && FormTypeNames(target).Contains(openForm.GetType().Name)) { form = openForm; break; }
            if (form == null)
            {
                Type targetType = null;
                var assembly = Assembly.GetExecutingAssembly();
                foreach (var typeName in FormTypeNames(target))
                {
                    targetType = assembly.GetType("PrintCraftCrm.Forms.FrontDesk." + typeName, false);
                    if (targetType != null) break;
                }
                if (targetType == null || !typeof(Form).IsAssignableFrom(targetType))
                {
                    MessageBox.Show(this, "The " + target + " page is not available yet.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try { form = (Form)Activator.CreateInstance(targetType, new object[] { currentUser, loginForm }); }
                catch (Exception exception)
                {
                    var cause = exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                    MessageBox.Show(this, "The " + target + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            if (form == null || form.IsDisposed) return;
            var dashboard = form as FrontDeskDashboardForm;
            if (dashboard != null) dashboard.ActivateDashboard();
            else
            {
                form.Show();
                form.WindowState = FormWindowState.Maximized;
                form.BringToFront();
                form.Activate();
            }
            Hide();
        }

        private static string[] FormTypeNames(string destination)
        {
            if (destination == "Dashboard") return new[] { "FrontDeskDashboardForm" };
            if (destination == "Client Profiles") return new[] { "ManageClientProfilesForm", "FrontDeskClientProfilesForm", "FrontDeskClientsForm" };
            if (destination == "Inquiries & Quotes") return new[] { "InquiriesQuotesForm", "FrontDeskInquiriesQuotesForm", "FrontDeskInquiriesForm" };
            if (destination == "Print Orders") return new[] { "PrintOrdersForm", "FrontDeskPrintOrdersForm", "FrontDeskOrdersForm" };
            if (destination == "Invoices & Payments") return new[] { "InvoicesPaymentsForm", "FrontDeskInvoicesPaymentsForm", "FrontDeskPaymentsForm" };
            return new string[0];
        }

        private void SignOut()
        {
            var forms = Application.OpenForms.Cast<Form>().Where(form => form != null && form != loginForm && form.GetType().Namespace != null && form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.FrontDesk", StringComparison.Ordinal)).ToArray();
            foreach (var form in forms) if (!form.IsDisposed) form.Close();
            if (!IsDisposed) Close();
            if (loginForm != null && !loginForm.IsDisposed)
            {
                if (loginForm.WindowState == FormWindowState.Minimized) loginForm.WindowState = FormWindowState.Normal;
                loginForm.Show(); loginForm.BringToFront(); loginForm.Activate();
            }
        }

        private void AttachWindowDrag(Control control)
        {
            control.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left || WindowState != FormWindowState.Normal) return;
                ReleaseCapture();
                SendWindowMessage(Handle, 0x00A1, new IntPtr(2), IntPtr.Zero);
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
            foreach (Control child in control.Controls)
            {
                var label = child as Label;
                if (label != null) label.UseMnemonic = false;
                if (child.HasChildren) DisableMnemonics(child);
            }
        }

        private static void SendMessage(IntPtr handle, int message, IntPtr wParam, string text)
        {
            SendWindowMessage(handle, message, wParam, text);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessage", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, string text);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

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
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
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

        private sealed class FeedbackInbox
        {
            public List<FeedbackCase> Cases { get; set; }
            public int ArchivedCount { get; set; }
        }

        private sealed class FeedbackCase
        {
            public int FeedbackId { get; set; }
            public int ClientId { get; set; }
            public int PrintOrderId { get; set; }
            public string ClientName { get; set; }
            public string CompanyName { get; set; }
            public string EmailAddress { get; set; }
            public string TicketNumber { get; set; }
            public string Type { get; set; }
            public string Subject { get; set; }
            public string Message { get; set; }
            public string ResolutionStatus { get; set; }
            public DateTime? CreatedAt { get; set; }
            public bool IsArchived { get; set; }
            public string ResolutionNotes { get; set; }
        }

        private sealed class FeedbackOptions
        {
            public List<ClientOption> Clients { get; set; }
            public List<OrderOption> Orders { get; set; }
        }

        private sealed class ClientOption
        {
            public int ClientId { get; set; }
            public string DisplayName { get; set; }
            public string EmailAddress { get; set; }
        }

        private sealed class OrderOption
        {
            public int PrintOrderId { get; set; }
            public int ClientId { get; set; }
            public string TicketNumber { get; set; }
            public bool IsArchived { get; set; }
        }

        private sealed class MutationResponse { public int FeedbackId { get; set; } }
        private sealed class EmailResult { public bool Delivered { get; set; } public string DeliveryStatus { get; set; } public string RecipientEmail { get; set; } }
    }
}
