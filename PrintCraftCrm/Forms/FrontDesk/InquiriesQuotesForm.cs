using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml.Linq;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;
using PrintCraftCrm.UI;
namespace PrintCraftCrm.Forms.FrontDesk
{
    public sealed class InquiriesQuotesForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 41, 59);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color GridSelection = Color.FromArgb(239, 246, 255);
        private static readonly Color GridDivider = Color.FromArgb(241, 245, 249);
        private static readonly HttpClient ApiClient = CreateApiClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        private readonly DataRow currentUser;
        private readonly LoginForm loginForm;
        private readonly List<Button> navigationButtons = new List<Button>();
        private readonly List<string> lookupCategories = new List<string>();
        private DataTable lookupClients;
        private DataTable lookupMaterials;
        private Panel pageHostPanel;
        private Panel inquiryContentHost;
        private FlowLayoutPanel editorFlow;
        private Button activeNavButton, inquiryBoardButton, inquiryListButton;
        private TextBox inquirySearchBox;
        private ComboBox inquiryCategoryFilter, inquiryDateFilter, enquiryArchiveView;
        private ComboBox enquiryClient, enquiryCategory, enquiryMaterial, enquirySpecifications, enquiryQuantity, enquiryStatus;
        private NumericUpDown enquiryCost;
        private DateTimePicker enquiryFollowUp;
        private DataGridView inquiryListGrid;
        private DataTable inquiryViewData;
        private DataTable inquiryNewData;
        private DataTable inquiryQuotedData;
        private DataTable inquiryFollowUpData;
        private DataRow selectedEnquiry;
        private int selectedId;
        private bool inquiryListView;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string text);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        private const int WmNcLButtonDown = 0x00A1;
        private const int EmSetCueBanner = 0x1501;
        private static readonly IntPtr HtCaption = new IntPtr(2);

        public InquiriesQuotesForm(DataRow user, LoginForm loginForm)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            currentUser = user;
            this.loginForm = loginForm;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Front Desk";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            LoadInquiryLookups();
            BuildShell();
            BuildInquiryPage();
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
            var brand = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            brand.Controls.Add(new BrandMark { Location = new Point(16, 20), Size = new Size(40, 40) });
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
            var operatorName = SaaSThemeHelper.FrontDeskTheme.GetOperatorName(currentUser) + " · Front Desk";
            var badge = new BorderPanel { Size = new Size(258, 34), Radius = 18, BackColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 15) };
            var lblUserBadge = new Label { Text = operatorName, Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, BackColor = Color.Transparent };
            SaaSThemeHelper.FrontDeskTheme.ProtectOperatorBadge(this, lblUserBadge);
            badge.Controls.Add(lblUserBadge);
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            signOut.FlatAppearance.BorderColor = Border;
            signOut.FlatAppearance.BorderSize = 1;
            signOut.Click += delegate { ReturnToLogin(); };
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

        private void BuildInquiryPage()
        {
            editorFlow = new FlowLayoutPanel { Size = new Size(1, 1), Visible = false, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            enquiryClient = AddClientSelector("Client Name");
            enquiryCategory = AddComboField("Product Category", lookupCategories.ToArray());
            enquiryMaterial = AddMaterialSelector("Material");
            enquirySpecifications = AddPresetSelector("Print Size / Finish", new[] { "A4 tri-fold · 170gsm gloss", "A5 · 250gsm matte", "A3 · 128gsm gloss", "12 x 18 in · standard finish", "24 x 36 in · outdoor finish", "Custom size · confirm with customer" });
            enquiryQuantity = AddPresetSelector("Quantity", new[] { "1 piece", "10 pieces", "50 pieces", "100 pieces", "250 pieces", "500 pieces", "1,000 pieces", "2,000 pieces", "Custom quantity" });
            enquiryQuantity.DropDownStyle = ComboBoxStyle.DropDown;
            enquiryCost = AddNumberField("Estimated Total (PHP)", 155, 0, 100000000, 2);
            enquiryStatus = AddComboField("Status", new[] { "New", "Quoted", "Follow-Up", "Converted" });
            enquiryFollowUp = AddDateField("Follow-Up Date");
            enquiryCategory.SelectedValueChanged += delegate { UpdateEnquiryEstimate(); };
            enquiryMaterial.SelectedValueChanged += delegate { UpdateEnquiryEstimate(); };
            enquiryQuantity.SelectedValueChanged += delegate { UpdateEnquiryEstimate(); };
            Controls.Add(editorFlow);

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(BuildInquiryHeader(), 0, 0);
            page.Controls.Add(BuildInquiryToolbar(), 0, 1);
            inquiryContentHost = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.Controls.Add(inquiryContentHost, 0, 2);
            pageHostPanel.Controls.Add(page);
            UpdateEnquiryEstimate();
            LoadEnquiries();
        }

        private Control BuildInquiryHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  INQUIRIES & QUOTES", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Inquiries & Quotes", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var add = ActionButton("＋  New inquiry", true);
            add.Size = new Size(148, 38);
            add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            add.Click += delegate { OpenInquiryEditor(null, false, null); };
            header.Controls.Add(add);
            header.Resize += delegate { add.Left = header.ClientSize.Width - add.Width; };
            return header;
        }

        private Control BuildInquiryToolbar()
        {
            var tools = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184F));
            tools.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = false, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            var searchContainer = new Panel { Size = new Size(340, 36), Location = new Point(0, 8), BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
            searchContainer.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchContainer.Width - 1, searchContainer.Height - 1); };
            inquirySearchBox = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), Location = new Point(12, 9), Width = 314, AccessibleName = "Search inquiries, quotes or clients" };
            SetPlaceholder(inquirySearchBox, "Search inquiry, quote, or client...");
            inquirySearchBox.TextChanged += delegate { LoadEnquiries(); };
            searchContainer.Controls.Add(inquirySearchBox);
            inquiryCategoryFilter = CreateFilter(140, "Filter inquiries by product category");
            inquiryCategoryFilter.Items.Add("All categories");
            foreach (var category in lookupCategories) inquiryCategoryFilter.Items.Add(category);
            inquiryCategoryFilter.SelectedIndex = 0;
            inquiryCategoryFilter.SelectedIndexChanged += delegate { LoadEnquiries(); };
            inquiryDateFilter = CreateFilter(130, "Filter inquiries by date");
            inquiryDateFilter.Items.AddRange(new object[] { "This month", "Last 30 days", "All time" });
            inquiryDateFilter.SelectedIndex = 0;
            inquiryDateFilter.SelectedIndexChanged += delegate { LoadEnquiries(); };
            enquiryArchiveView = CreateFilter(145, "Filter active and archived inquiries");
            enquiryArchiveView.Margin = Padding.Empty;
            enquiryArchiveView.Items.AddRange(new object[] { "Active inquiries", "Archived inquiries", "All inquiries" });
            enquiryArchiveView.SelectedIndex = 0;
            enquiryArchiveView.SelectedIndexChanged += delegate { LoadEnquiries(); };
            filters.Controls.Add(searchContainer);
            filters.Controls.Add(inquiryCategoryFilter);
            filters.Controls.Add(inquiryDateFilter);
            filters.Controls.Add(enquiryArchiveView);
            inquiryBoardButton = new Button { Text = "Board view", Size = new Size(92, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty, Cursor = Cursors.Hand };
            inquiryListButton = new Button { Text = "List view", Size = new Size(92, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty, Cursor = Cursors.Hand };
            inquiryBoardButton.FlatAppearance.BorderColor = Border;
            inquiryListButton.FlatAppearance.BorderColor = Border;
            inquiryBoardButton.Click += delegate { SetInquiryView(false); };
            inquiryListButton.Click += delegate { SetInquiryView(true); };
            var toggle = new TableLayoutPanel { Dock = DockStyle.Right, Size = new Size(184, 36), ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 4, 0, 0), Padding = Padding.Empty };
            toggle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            toggle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            toggle.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            toggle.Controls.Add(inquiryBoardButton, 0, 0);
            toggle.Controls.Add(inquiryListButton, 1, 0);
            tools.Controls.Add(filters, 0, 0);
            tools.Controls.Add(toggle, 1, 0);
            SetInquiryView(inquiryListView);
            return tools;
        }

        private ComboBox CreateFilter(int width, string accessibleName)
        {
            var combo = new ComboBox { Width = width, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 0, 8, 0), AccessibleName = accessibleName };
            combo.DrawItem += InquiryFilterDrawItem;
            return combo;
        }

        private void InquiryFilterDrawItem(object sender, DrawItemEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null || e.Index < -1) return;
            using (var background = new SolidBrush(Color.White)) e.Graphics.FillRectangle(background, e.Bounds);
            var text = e.Index < 0 ? combo.Text : combo.GetItemText(combo.Items[e.Index]);
            TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, ColorTranslator.FromHtml("#1E293B"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }

        private void SetInquiryView(bool listView)
        {
            inquiryListView = listView;
            if (inquiryBoardButton != null)
            {
                inquiryBoardButton.BackColor = listView ? Color.White : ColorTranslator.FromHtml("#F8FAFC");
                inquiryBoardButton.ForeColor = listView ? Muted : Blue;
                inquiryBoardButton.Font = new Font("Segoe UI", 8.5F, listView ? FontStyle.Regular : FontStyle.Bold);
            }
            if (inquiryListButton != null)
            {
                inquiryListButton.BackColor = listView ? ColorTranslator.FromHtml("#F8FAFC") : Color.White;
                inquiryListButton.ForeColor = listView ? Blue : Muted;
                inquiryListButton.Font = new Font("Segoe UI", 8.5F, listView ? FontStyle.Bold : FontStyle.Regular);
            }
            RenderInquiryContent();
        }

        private void LoadEnquiries()
        {
            if (inquiryContentHost == null || inquiryContentHost.IsDisposed || enquiryArchiveView == null || enquiryArchiveView.IsDisposed) return;
            try
            {
                var category = inquiryCategoryFilter == null || inquiryCategoryFilter.SelectedIndex <= 0 ? string.Empty : Convert.ToString(inquiryCategoryFilter.SelectedItem);
                var response = ApiGet<InquiryListResponseDto>("api/frontdesk/inquiries?search=" + Uri.EscapeDataString(inquirySearchBox == null ? string.Empty : inquirySearchBox.Text) +
                    "&archiveMode=" + enquiryArchiveView.SelectedIndex.ToString(CultureInfo.InvariantCulture) +
                    "&dateMode=" + (inquiryDateFilter == null ? 0 : inquiryDateFilter.SelectedIndex).ToString(CultureInfo.InvariantCulture) +
                    "&category=" + Uri.EscapeDataString(category));
                if (response == null) throw new InvalidOperationException("The inquiry service returned an empty list response.");
                inquiryViewData = ToDataTable(response.Rows);
                inquiryNewData = ToDataTable(response.NewInquiries);
                inquiryQuotedData = ToDataTable(response.QuotedInquiries);
                inquiryFollowUpData = ToDataTable(response.FollowUpInquiries);
                RenderInquiryContent();
            }
            catch (Exception ex)
            {
                ShowApiError(this, "Inquiry and quote records could not be loaded.", ex);
            }
        }

        private void RenderInquiryContent()
        {
            if (inquiryContentHost == null || inquiryContentHost.IsDisposed) return;
            inquiryContentHost.SuspendLayout();
            try
            {
                while (inquiryContentHost.Controls.Count > 0)
                {
                    var old = inquiryContentHost.Controls[0];
                    inquiryContentHost.Controls.RemoveAt(0);
                    old.Dispose();
                }
                if (inquiryListView) RenderInquiryList();
                else RenderInquiryBoard();
            }
            finally { inquiryContentHost.ResumeLayout(true); }
        }

        private void RenderInquiryBoard()
        {
            var board = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 3; i++) board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            board.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            board.Controls.Add(InquiryStageColumn("New inquiries", "New", 0), 0, 0);
            board.Controls.Add(InquiryStageColumn("Quoted", "Quoted", 1), 1, 0);
            board.Controls.Add(InquiryStageColumn("Follow-up", "Follow-Up", 2), 2, 0);
            inquiryContentHost.Controls.Add(board);
        }

        private Control InquiryStageColumn(string title, string stage, int index)
        {
            var column = new RoundedPanel { Dock = DockStyle.Fill, Radius = 10, BackColor = Color.FromArgb(241, 245, 249), BorderColor = Color.FromArgb(241, 245, 249), Padding = new Padding(9), Margin = new Padding(0, 0, index == 2 ? 0 : 12, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.FromArgb(241, 245, 249), Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            var matches = stage == "New" ? inquiryNewData : stage == "Quoted" ? inquiryQuotedData : inquiryFollowUpData;
            var count = matches == null ? 0 : matches.Rows.Count;
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(241, 245, 249) };
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(2, 5), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            var countLabel = new Label { Text = count.ToString("N0"), AutoSize = true, Location = new Point(0, 3), Padding = new Padding(7, 2, 7, 2), BackColor = index == 1 ? Color.FromArgb(219, 234, 254) : Color.FromArgb(254, 243, 199), ForeColor = index == 1 ? Blue : Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
            heading.Controls.Add(countLabel);
            heading.Resize += delegate { countLabel.Left = heading.ClientSize.Width - countLabel.Width - 2; };
            var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown, BackColor = Color.FromArgb(241, 245, 249), Padding = new Padding(0, 2, 3, 4), Margin = Padding.Empty };
            cards.SizeChanged += delegate { foreach (Control item in cards.Controls) item.Width = Math.Max(190, cards.ClientSize.Width - 16); };
            if (matches != null) foreach (DataRow row in matches.Rows) cards.Controls.Add(InquiryCard(row, stage));
            var footer = new LinkLabel { Text = "Showing " + Math.Min(count, 4) + " of " + count + "  ·  View all →", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, LinkColor = Muted, ActiveLinkColor = Blue, Font = new Font("Segoe UI", 6.8F), BackColor = Color.FromArgb(241, 245, 249) };
            footer.LinkClicked += delegate { SetInquiryView(true); };
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(cards, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            column.Controls.Add(layout);
            return column;
        }

        private Control InquiryCard(DataRow row, string stage)
        {
            var card = new RoundedPanel { Width = 250, Height = 136, Radius = 8, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(9), Cursor = Cursors.Hand };
            card.Controls.Add(new Label { Text = RowText(row, "EnquiryCode"), AutoSize = true, Location = new Point(9, 8), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), UseMnemonic = false });
            var clientName = string.IsNullOrWhiteSpace(RowText(row, "CompanyName")) ? RowText(row, "DisplayName") : RowText(row, "CompanyName");
            card.Controls.Add(new Label { Text = clientName, AutoSize = false, Location = new Point(9, 24), Size = new Size(215, 20), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            card.Controls.Add(new Label { Text = RowText(row, "ProductCategory"), AutoSize = false, Location = new Point(9, 48), Size = new Size(215, 17), ForeColor = Navy, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            card.Controls.Add(new Label { Text = InquirySpecSummary(RowText(row, "Specifications")), AutoSize = false, Location = new Point(9, 66), Size = new Size(215, 16), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), AutoEllipsis = true, UseMnemonic = false });
            var dateText = row.IsNull("CreatedAt") ? string.Empty : Convert.ToDateTime(row["CreatedAt"]).ToString("dd MMM, hh:mm tt", CultureInfo.CurrentCulture);
            card.Controls.Add(new Label { Text = dateText, AutoSize = false, Location = new Point(9, 84), Size = new Size(215, 15), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), AutoEllipsis = true, UseMnemonic = false });
            var amount = Number(row, "EstimatedCost");
            var amountLabel = new Label { Text = amount > 0 ? "PHP " + amount.ToString("N2", CultureInfo.CurrentCulture) : "Quote not prepared", AutoSize = false, Location = new Point(9, 103), Size = new Size(108, 18), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
            card.Controls.Add(amountLabel);
            var archived = Convert.ToBoolean(row["IsArchived"]);
            var action = ActionButton(archived ? "Restore →" : stage == "New" ? "Prepare quote →" : stage == "Quoted" ? "View quote →" : "Log follow-up →", !archived);
            action.Size = new Size(108, 25);
            action.Font = new Font("Segoe UI", 6.5F, FontStyle.Bold);
            action.Location = new Point(card.ClientSize.Width - action.Width - 9, 99);
            card.Resize += delegate { action.Left = card.ClientSize.Width - action.Width - 9; amountLabel.Width = Math.Max(55, action.Left - amountLabel.Left - 6); };
            action.Click += delegate { SelectEnquiry(row); OpenInquiryEditor(row, true, stage == "New" && !archived ? "Quoted" : null); };
            card.Controls.Add(action);
            card.Click += delegate { SelectEnquiry(row); };
            return card;
        }

        private static string InquirySpecSummary(string value) { return string.Join(" · ", (value ?? string.Empty).Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries)); }

        private void RenderInquiryList()
        {
            inquiryListGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Vertical, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 48 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EnquiryCode", DataPropertyName = "EnquiryCode", HeaderText = "INQUIRY / CLIENT", FillWeight = 24, MinimumWidth = 170 });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductCategory", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 24, MinimumWidth = 170 });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EstimatedCost", DataPropertyName = "EstimatedCost", HeaderText = "ESTIMATED TOTAL", FillWeight = 13, MinimumWidth = 112, DefaultCellStyle = { Format = "'PHP' #,##0.00", Alignment = DataGridViewContentAlignment.MiddleRight } });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "FollowUpDate", DataPropertyName = "FollowUpDate", HeaderText = "FOLLOW-UP DATE", FillWeight = 11, MinimumWidth = 100, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "InquiryStatus", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 12, MinimumWidth = 88 });
            inquiryListGrid.Columns.Add(new DataGridViewLinkColumn { Name = "InquiryAction", HeaderText = "ACTION", Text = "View / Quote →", UseColumnTextForLinkValue = true, FillWeight = 16, MinimumWidth = 120, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft, ForeColor = Blue, SelectionForeColor = Blue, Padding = new Padding(8, 0, 4, 0), Font = new Font("Segoe UI", 8F, FontStyle.Bold) } });
            StyleGrid(inquiryListGrid);
            inquiryListGrid.DataSource = inquiryViewData;
            inquiryListGrid.CellFormatting += InquiryListCellFormatting;
            inquiryListGrid.CellClick += InquiryListCellClick;
            inquiryListGrid.CellPainting += InquiryListCellPainting;
            inquiryListGrid.SelectionChanged += InquiryListSelectionChanged;
            inquiryListGrid.CellDoubleClick += delegate { if (selectedEnquiry != null) OpenInquiryEditor(selectedEnquiry, true, null); };
            inquiryContentHost.Controls.Add(inquiryListGrid);
        }

        private void InquiryListCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (inquiryListGrid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || inquiryListGrid.Columns[e.ColumnIndex].Name != "InquiryAction") return;
            var view = inquiryListGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var archived = Convert.ToBoolean(view.Row["IsArchived"]);
            var actionColor = archived ? Color.FromArgb(21, 128, 61) : Blue;
            e.Value = archived ? "Restore →" : "View / Quote →";
            e.CellStyle.ForeColor = actionColor;
            e.CellStyle.SelectionForeColor = actionColor;
            var linkCell = inquiryListGrid.Rows[e.RowIndex].Cells[e.ColumnIndex] as DataGridViewLinkCell;
            if (linkCell != null) { linkCell.LinkColor = actionColor; linkCell.ActiveLinkColor = actionColor; linkCell.VisitedLinkColor = actionColor; }
            e.FormattingApplied = true;
        }

        private void InquiryListCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (inquiryListGrid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || inquiryListGrid.Columns[e.ColumnIndex].Name != "InquiryAction") return;
            var view = inquiryListGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            SelectEnquiry(row);
            if (Convert.ToBoolean(row["IsArchived"])) ArchiveSelectedEnquiry(this);
            else OpenInquiryEditor(row, true, null);
        }

        private void InquiryListCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (inquiryListGrid == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var view = inquiryListGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            var column = inquiryListGrid.Columns[e.ColumnIndex].Name;
            if (column == "EnquiryCode" || column == "ProductCategory")
            {
                e.PaintBackground(e.CellBounds, true);
                var primary = column == "EnquiryCode" ? RowText(row, "EnquiryCode") : RowText(row, "ProductCategory");
                var client = RowText(row, "DisplayName");
                var company = RowText(row, "CompanyName");
                var secondary = column == "EnquiryCode" ? client + (string.IsNullOrWhiteSpace(company) ? string.Empty : " · " + company) : InquirySpecSummary(RowText(row, "Specifications"));
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, 18);
                using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, primary, bold, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                bounds.Y += 18;
                using (var regular = new Font("Segoe UI", 7F)) TextRenderer.DrawText(e.Graphics, secondary, regular, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "InquiryStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = Convert.ToBoolean(row["IsArchived"]);
                var status = archived ? "Archived" : RowText(row, "Status");
                Color fill;
                Color text;
                if (archived) { fill = ColorTranslator.FromHtml("#F1F5F9"); text = ColorTranslator.FromHtml("#64748B"); }
                else if (string.Equals(status, "New", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#F1F5F9"); text = ColorTranslator.FromHtml("#64748B"); }
                else if (string.Equals(status, "Quoted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#F8FAFC"); text = Color.FromArgb(30, 41, 59); }
                else if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#FEF3C7"); text = ColorTranslator.FromHtml("#B45309"); }
                else { fill = ColorTranslator.FromHtml("#DCFCE7"); text = ColorTranslator.FromHtml("#15803D"); }
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 13, Math.Min(e.CellBounds.Width - 12, 92), 22);
                using (var path = RoundedPath(pill, 10)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void InquiryListSelectionChanged(object sender, EventArgs e)
        {
            if (inquiryListGrid == null || inquiryListGrid.SelectedRows.Count == 0) return;
            var view = inquiryListGrid.SelectedRows[0].DataBoundItem as DataRowView;
            if (view != null) SelectEnquiry(view.Row);
        }

        private void SelectEnquiry(DataRow row)
        {
            selectedEnquiry = row;
            selectedId = Int(row, "EnquiryId");
        }

        private void OpenInquiryEditor(DataRow row, bool editing, string forcedStatus)
        {
            if (editing && row == null) return;
            if (!editing) { selectedId = 0; selectedEnquiry = null; ResetEditorInputs(); }
            else
            {
                SelectEnquiry(row);
                SelectValue(enquiryClient, Int(row, "ClientId"));
                SelectText(enquiryCategory, RowText(row, "ProductCategory"));
                SetEnquirySpecifications(RowText(row, "Specifications"));
                SetNumber(enquiryCost, row, "EstimatedCost");
                var status = RowText(row, "Status");
                if (string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase)) status = "Quoted";
                else if (string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase)) status = "Follow-Up";
                SelectText(enquiryStatus, status);
                if (!row.IsNull("FollowUpDate"))
                {
                    var followUp = Convert.ToDateTime(row["FollowUpDate"]);
                    if (followUp >= enquiryFollowUp.MinDate && followUp <= enquiryFollowUp.MaxDate) enquiryFollowUp.Value = followUp;
                }
            }
            if (!string.IsNullOrEmpty(forcedStatus)) SelectText(enquiryStatus, forcedStatus);
            if (!editing) UpdateEnquiryEstimate();
            ShowInquiryEditorDialog(editing);
        }

        private void ShowInquiryEditorDialog(bool editing)
        {
            var inputs = new Control[] { enquiryClient, enquiryCategory, enquiryMaterial, enquirySpecifications, enquiryQuantity, enquiryCost, enquiryStatus, enquiryFollowUp };
            var fieldPanels = new Panel[inputs.Length];
            for (var index = 0; index < inputs.Length; index++) fieldPanels[index] = inputs[index].Parent as Panel;
            var title = editing ? "Prepare quote / edit inquiry" : "New customer inquiry";
            using (var dialog = new Form { Text = title, ClientSize = new Size(740, 570), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Color.White, AutoScroll = true, AutoScaleMode = AutoScaleMode.Dpi })
            {
                dialog.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(28, 22), ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Complete the details and save to keep customer operations up to date.", AutoSize = true, Location = new Point(28, 56), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent });
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(684, 340), Radius = 12, BackColor = Canvas, BorderColor = Border, Padding = Padding.Empty, AutoScroll = false };
                dialog.Controls.Add(card);
                var labels = new[] { "Client *", "Product Category *", "Material *", "Print Size / Finish *", "Quantity *", "Estimated Total (PHP) *", "Status", "Follow-Up Date" };
                var positions = new[] { new Point(24, 16), new Point(350, 16), new Point(24, 94), new Point(350, 94), new Point(24, 172), new Point(350, 172), new Point(24, 250), new Point(350, 250) };
                for (var index = 0; index < inputs.Length; index++)
                {
                    ConfigureInquiryEditorField(inputs[index], labels[index], positions[index].X, positions[index].Y, 310);
                    if (fieldPanels[index] != null) card.Controls.Add(fieldPanels[index]);
                }
                Button cancelButton;
                Button saveButton;
                if (editing)
                {
                    var archived = Convert.ToBoolean(selectedEnquiry["IsArchived"]);
                    var archiveColor = archived ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#DC2626");
                    var archive = new Button { Text = archived ? "Restore inquiry" : "Archive inquiry", Size = new Size(136, 38), Location = new Point(28, 452), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = archiveColor, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    archive.FlatAppearance.BorderColor = archiveColor;
                    archive.FlatAppearance.BorderSize = 1;
                    archive.Click += delegate { if (ArchiveSelectedEnquiry(dialog)) { dialog.DialogResult = DialogResult.OK; dialog.Close(); } };
                    dialog.Controls.Add(archive);
                    cancelButton = new Button { Text = "Cancel", Size = new Size(94, 38), Location = new Point(280, 452), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    cancelButton.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1");
                    cancelButton.FlatAppearance.BorderSize = 1;
                    cancelButton.DialogResult = DialogResult.Cancel;
                    saveButton = new Button { Text = "Save changes", Size = new Size(126, 38), Location = new Point(386, 452), FlatStyle = FlatStyle.Flat, BackColor = Blue, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    saveButton.FlatAppearance.BorderColor = Blue;
                    saveButton.FlatAppearance.BorderSize = 0;
                    saveButton.Click += delegate { SaveEditorChanges(dialog, true); };
                    var convertButton = new Button { Text = "Convert to Print Order →", Size = new Size(188, 38), Location = new Point(524, 452), FlatStyle = FlatStyle.Flat, BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, Enabled = !archived && !string.Equals(RowText(selectedEnquiry, "Status"), "Converted", StringComparison.OrdinalIgnoreCase) };
                    convertButton.FlatAppearance.BorderColor = Orange;
                    convertButton.FlatAppearance.BorderSize = 0;
                    convertButton.Click += delegate { ConvertSelectedEnquiry(dialog); };
                    dialog.Controls.Add(cancelButton);
                    dialog.Controls.Add(saveButton);
                    dialog.Controls.Add(convertButton);
                    var followUp = ActionButton("Send Quote / Follow-up Email", false);
                    followUp.Size = new Size(206, 36);
                    followUp.Location = new Point(28, 500);
                    followUp.Click += async delegate { await SendInquiryFollowUpAsync(dialog); };
                    dialog.Controls.Add(followUp);
                }

                else
                {
                    cancelButton = ActionButton("Cancel", false);
                    cancelButton.Size = new Size(94, 38);
                    cancelButton.Location = new Point(480, 452);
                    cancelButton.DialogResult = DialogResult.Cancel;
                    saveButton = ActionButton("Create inquiry", true);
                    saveButton.Size = new Size(126, 38);
                    saveButton.Location = new Point(586, 452);
                    saveButton.BackColor = Blue;
                    saveButton.FlatAppearance.BorderColor = Blue;
                    saveButton.Click += delegate { SaveEditorChanges(dialog, false); };
                    dialog.Controls.Add(cancelButton);
                    dialog.Controls.Add(saveButton);
                }
                dialog.AcceptButton = saveButton;
                dialog.CancelButton = cancelButton;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, title, "Complete the details and save to keep customer operations up to date.");
                try { dialog.ShowDialog(this); }
                finally
                {
                    foreach (Panel panel in fieldPanels)
                    {
                        if (panel != null)
                        {
                            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                            editorFlow.Controls.Add(panel);
                        }
                    }
                }
            }
        }

        private async Task SendInquiryFollowUpAsync(IWin32Window owner)
        {
            if (selectedEnquiry == null) return;
            var clientId = Int(selectedEnquiry, "ClientId");
            var clientName = RowText(selectedEnquiry, "DisplayName");
            var reference = RowText(selectedEnquiry, "EnquiryCode");
            var repository = new FrontDeskRepository();
            var recipient = repository.GetClientEmail(clientId);
            if (string.IsNullOrWhiteSpace(recipient))
            {
                MessageBox.Show(owner, "The selected client has no email address. Add one to the client profile before sending a follow-up.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var amount = enquiryCost.Value.ToString("N2", CultureInfo.CurrentCulture);
            var details = "We are following up on your " + RowText(selectedEnquiry, "ProductCategory") + " inquiry. Quote estimate: PHP " + amount + ". Details: " + RowText(selectedEnquiry, "Specifications") + ". Current status: " + Convert.ToString(enquiryStatus.SelectedItem, CultureInfo.CurrentCulture) + ".";
            var subject = "Quote follow-up - " + reference;
            if (MessageBox.Show(owner, "Send this quote follow-up to " + recipient + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var result = await new EmailNotificationService(repository).SendFollowUpEmailAsync(clientId, clientName, repository.GetBranchNameForStaff(GetUserInt("StaffUserId")), reference, recipient, subject, details, GetUserValue("Username"));
                var resultText = result.Delivered ? "Sent via Gmail" : "Offline Queued";
                if (!result.Delivered && !string.IsNullOrWhiteSpace(result.Diagnostic)) resultText += Environment.NewLine + result.Diagnostic;
                MessageBox.Show(owner, resultText, "Customer follow-up", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowApiError(owner, "The quote follow-up could not be sent or logged.", exception); }
        }

        private void SaveEditorChanges(IWin32Window owner, bool editing)
        {
            if (!ValidateInquiryInput(owner)) return;
            if (MessageBox.Show(owner, "Are you sure you want to save this inquiry?", "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var input = BuildInput();
                var result = editing
                    ? ApiPut<MutationResponseDto>("api/frontdesk/inquiries/" + selectedId.ToString(CultureInfo.InvariantCulture), input)
                    : ApiPost<MutationResponseDto>("api/frontdesk/inquiries", input);
                if (result == null || result.EnquiryId <= 0)
                    throw new InvalidOperationException("The inquiry service returned no saved inquiry identifier.");
            }
            catch (Exception ex)
            {
                ShowApiError(owner, "The inquiry could not be saved.", ex);
                return;
            }
            if (enquiryArchiveView != null && !editing) enquiryArchiveView.SelectedIndex = 0;
            if (inquiryCategoryFilter != null && !editing) inquiryCategoryFilter.SelectedIndex = 0;
            selectedId = 0;
            selectedEnquiry = null;
            LoadEnquiries();
            MessageBox.Show(owner, "The inquiry was saved successfully.", "Inquiry saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            var dialog = owner as Form;
            if (dialog != null) { dialog.DialogResult = DialogResult.OK; dialog.Close(); }
        }

        private void ConfigureInquiryEditorField(Control input, string labelText, int x, int y, int width)
        {
            var panel = input.Parent as Panel;
            if (panel == null) return;
            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, 62);
            panel.Margin = Padding.Empty;
            panel.Padding = Padding.Empty;
            panel.BackColor = Canvas;
            foreach (Control child in panel.Controls)
            {
                var label = child as Label;
                if (label != null)
                {
                    label.Text = labelText;
                    label.Dock = DockStyle.None;
                    label.Location = Point.Empty;
                    label.Size = new Size(width, 20);
                    label.ForeColor = Color.FromArgb(51, 65, 85);
                    label.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                }
            }
            input.Dock = DockStyle.None;
            input.Location = new Point(0, 25);
            input.Size = new Size(width, 32);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            input.Font = new Font("Segoe UI", 9F);
        }

        private bool ValidateInquiryInput(IWin32Window owner)
        {
            try
            {
                ApiRequest("POST", "api/frontdesk/inquiries/validate", BuildInput(), true);
                return true;
            }
            catch (Exception ex)
            {
                ShowApiError(owner, "The inquiry details could not be validated.", ex);
                var apiError = ex as ApiFailureException;
                if (apiError != null) FocusValidationField(apiError.Title);
                return false;
            }
        }

        private InquiriesQuotesForm.InquiryMutationRequestDto BuildInput()
        {
            return new InquiriesQuotesForm.InquiryMutationRequestDto
            {
                ClientId = ComboInt(enquiryClient),
                Category = ComboText(enquiryCategory),
                MaterialId = ComboInt(enquiryMaterial),
                Material = ComboText(enquiryMaterial),
                Specification = ComboText(enquirySpecifications),
                Quantity = ComboText(enquiryQuantity),
                EstimatedCost = enquiryCost.Value,
                Status = ComboText(enquiryStatus),
                FollowUpDate = enquiryFollowUp.Value.ToString("o", CultureInfo.InvariantCulture),
                StaffUserId = GetUserInt("StaffUserId")
            };
        }

        private bool ArchiveSelectedEnquiry(IWin32Window owner)
        {
            if (selectedEnquiry == null || selectedId == 0) return false;
            var archived = Convert.ToBoolean(selectedEnquiry["IsArchived"]);
            var action = archived ? "restore" : "archive";
            if (MessageBox.Show(owner, "Are you sure you want to " + action + " inquiry " + RowText(selectedEnquiry, "EnquiryCode") + "? The record and its history will be preserved.", "Confirm " + action, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            try
            {
                ApiRequest("PATCH", "api/frontdesk/inquiries/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/archive",
                    new ArchiveInquiryRequestDto { IsArchived = !archived, StaffUserId = GetUserInt("StaffUserId") }, true);
            }
            catch (Exception ex)
            {
                ShowApiError(owner, "The inquiry could not be updated.", ex);
                return false;
            }
            selectedId = 0;
            selectedEnquiry = null;
            LoadEnquiries();
            MessageBox.Show(owner, "The inquiry was " + (archived ? "restored" : "archived") + " successfully.", "Inquiry updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private bool ConvertSelectedEnquiry(IWin32Window owner)
        {
            if (selectedId == 0 || selectedEnquiry == null) return false;
            if (!ValidateInquiryInput(owner)) return false;
            if (MessageBox.Show(owner, "Convert inquiry " + RowText(selectedEnquiry, "EnquiryCode") + " into a print order?", "Confirm conversion", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            MutationResponseDto response;
            try
            {
                response = ApiPost<MutationResponseDto>("api/frontdesk/inquiries/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/convert", BuildInput());
            }
            catch (Exception ex)
            {
                ShowApiError(owner, "The inquiry could not be converted.", ex);
                return false;
            }
            if (response == null || string.IsNullOrWhiteSpace(response.TicketNumber))
            {
                ShowApiError(owner, "The inquiry could not be converted.", new InvalidOperationException("The inquiry service returned no print order ticket number."));
                return false;
            }
            selectedId = 0;
            selectedEnquiry = null;
            LoadEnquiries();
            MessageBox.Show(owner, "Inquiry converted to print order " + response.TicketNumber + ".", "Converted", MessageBoxButtons.OK, MessageBoxIcon.Information);
            var dialog = owner as Form;
            if (dialog != null) { dialog.DialogResult = DialogResult.OK; dialog.Close(); }
            return true;
        }

        private void UpdateEnquiryEstimate()
        {
            if (enquiryCost == null || enquiryMaterial == null || enquiryQuantity == null) return;
            var materialId = ComboInt(enquiryMaterial);
            var quantity = ComboText(enquiryQuantity);
            if (materialId <= 0 || string.IsNullOrWhiteSpace(quantity)) return;
            enquiryCost.Value = 0;
            try
            {
                var result = ApiGet<EstimateResponseDto>("api/frontdesk/inquiries/estimate?materialId=" + materialId.ToString(CultureInfo.InvariantCulture) + "&quantity=" + Uri.EscapeDataString(quantity));
                if (result == null) throw new InvalidOperationException("The inquiry service returned an empty estimate response.");
                enquiryCost.Value = Math.Min(enquiryCost.Maximum, Math.Max(enquiryCost.Minimum, result.Amount));
            }
            catch (Exception ex)
            {
                ShowApiError(this, "The estimate could not be calculated.", ex);
            }
        }

        private void ResetEditorInputs()
        {
            SelectValue(enquiryClient, null);
            if (enquiryCategory.Items.Count > 0) enquiryCategory.SelectedIndex = 0;
            if (enquiryMaterial.Items.Count > 0) enquiryMaterial.SelectedIndex = 0;
            if (enquirySpecifications.Items.Count > 0) enquirySpecifications.SelectedIndex = 0;
            if (enquiryQuantity.Items.Count > 0) enquiryQuantity.SelectedIndex = 0;
            if (enquiryStatus.Items.Count > 0) enquiryStatus.SelectedIndex = 0;
            enquiryCost.Value = 0;
            enquiryFollowUp.Value = DateTime.Today;
        }

        private void SetEnquirySpecifications(string value)
        {
            var parts = (value ?? string.Empty).Split(new[] { " | " }, StringSplitOptions.None);
            SelectPreset(enquirySpecifications, parts.Length > 0 ? parts[0] : string.Empty);
            SelectPreset(enquiryQuantity, parts.Length > 1 ? parts[1] : string.Empty);
            SelectPreset(enquiryMaterial, parts.Length > 2 ? parts[2] : string.Empty);
            if (parts.Length <= 1 && !string.IsNullOrWhiteSpace(value)) SelectPreset(enquirySpecifications, value);
        }

        private static void SelectPreset(ComboBox combo, string value)
        {
            if (combo == null || string.IsNullOrWhiteSpace(value)) return;
            var index = combo.FindStringExact(value);
            if (index < 0)
            {
                if (combo.DataSource != null) return;
                combo.Items.Add(value);
                index = combo.Items.Count - 1;
            }
            combo.SelectedIndex = index;
        }

        private ComboBox AddClientSelector(string label)
        {
            var field = NewFieldPanel(label, 205);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = lookupClients, DisplayMember = "DisplayName", ValueMember = "ClientId", IntegralHeight = false };
            field.Controls.Add(combo);
            editorFlow.Controls.Add(field);
            return combo;
        }

        private ComboBox AddMaterialSelector(string label)
        {
            var field = NewFieldPanel(label, 225);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = lookupMaterials, DisplayMember = "MaterialName", ValueMember = "MaterialId", IntegralHeight = false };
            field.Controls.Add(combo);
            editorFlow.Controls.Add(field);
            return combo;
        }

        private ComboBox AddPresetSelector(string label, string[] choices)
        {
            var field = NewFieldPanel(label, 185);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 8.5F), DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false };
            combo.Items.AddRange(choices);
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            field.Controls.Add(combo);
            editorFlow.Controls.Add(field);
            return combo;
        }

        private ComboBox AddComboField(string label, string[] items)
        {
            var field = NewFieldPanel(label, 185);
            var input = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false };
            input.Items.AddRange(items);
            if (input.Items.Count > 0) input.SelectedIndex = 0;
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

        private DateTimePicker AddDateField(string label)
        {
            var field = NewFieldPanel(label, 185);
            var input = new DateTimePicker { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), Format = DateTimePickerFormat.Short };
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

        private void AddNavButton(Control parent, string text)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += NavButtonPaint;
            button.Click += delegate { Navigate(button); };
            navigationButtons.Add(button);
            parent.Controls.Add(button);
            if (text == "Inquiries & Quotes") { activeNavButton = button; button.Invalidate(); }
        }

        private void Navigate(Button button)
        {
            if (string.Equals(button.Text.Trim(), "Inquiries & Quotes", StringComparison.OrdinalIgnoreCase)) return;
            var destinationName = button.Text.Trim() == "Dashboard" ? "FrontDeskDashboardForm"
                : button.Text.Trim() == "Client Profiles" ? "ManageClientProfilesForm"
                : button.Text.Trim() == "Print Orders" ? "PrintOrdersForm"
                : button.Text.Trim() == "Invoices & Payments" ? "InvoicesPaymentsForm"
                : button.Text.Trim() == "Feedback & Complaints" ? "LogFeedbackComplaintsForm"
                : null;
            if (destinationName == null)
            {
                MessageBox.Show(this, "The selected Front Desk page is not available.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var destinationType = Assembly.GetExecutingAssembly().GetType("PrintCraftCrm.Forms.FrontDesk." + destinationName, false);
            if (destinationType == null || !typeof(Form).IsAssignableFrom(destinationType))
            {
                MessageBox.Show(this, "The " + button.Text.Trim() + " page is not available yet.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Form destination = null;
            foreach (Form openForm in Application.OpenForms)
            {
                if (openForm != null && !openForm.IsDisposed && openForm.GetType().Name == destinationName)
                {
                    destination = openForm;
                    break;
                }
            }

            try
            {
                if (destination == null)
                    destination = (Form)Activator.CreateInstance(destinationType, new object[] { currentUser, loginForm });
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
            catch (Exception exception)
            {
                var cause = exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                MessageBox.Show(this, "The " + button.Text.Trim() + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReturnToLogin()
        {
            var openForms = Application.OpenForms.Cast<Form>().Where(form => form != null && form != loginForm &&
                form.GetType().Namespace != null && form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.FrontDesk", StringComparison.Ordinal)).ToArray();
            foreach (var form in openForms)
                if (!form.IsDisposed) form.Close();
            if (loginForm.WindowState == FormWindowState.Minimized) loginForm.WindowState = FormWindowState.Normal;
            loginForm.Show();
            loginForm.BringToFront();
            loginForm.Activate();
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
                if (button == activeNavButton) using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
            }
            TextRenderer.DrawText(e.Graphics, button.Text, button.Font, new Rectangle(14, 0, button.Width - 22, button.Height), button.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", primary ? 9.5F : 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : Color.FromArgb(203, 213, 225);
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            return button;
        }

        private static void StyleGrid(DataGridView table)
        {
            table.DataBindingComplete += delegate { ApplyGridStyle(table); };
            ApplyGridStyle(table);
        }

        private static void ApplyGridStyle(DataGridView dgv)
        {
            if (dgv == null) return;
            dgv.EnableHeadersVisualStyles = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ScrollBars = ScrollBars.Vertical;
            dgv.ColumnHeadersHeight = 38;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            dgv.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgv.DefaultCellStyle.SelectionBackColor = GridSelection;
            dgv.DefaultCellStyle.SelectionForeColor = Navy;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.GridColor = GridDivider;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.RowTemplate.Height = 48;
            foreach (DataGridViewColumn column in dgv.Columns) if (!string.IsNullOrWhiteSpace(column.HeaderText)) column.HeaderText = column.HeaderText.ToUpperInvariant();
        }

        private void SetPlaceholder(TextBox box, string text) { SendMessage(box.Handle, EmSetCueBanner, new IntPtr(1), text); }
        private string GetUserValue(string column) { return currentUser == null || currentUser.Table == null || !currentUser.Table.Columns.Contains(column) || currentUser.IsNull(column) ? string.Empty : Convert.ToString(currentUser[column]); }
        private static string RowText(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? string.Empty : Convert.ToString(row[column]); }
        private static int Int(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0 : Convert.ToInt32(row[column], CultureInfo.InvariantCulture); }
        private static decimal Number(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0m : Convert.ToDecimal(row[column], CultureInfo.InvariantCulture); }
        private static string ComboText(ComboBox combo) { return combo == null || combo.SelectedItem == null ? string.Empty : combo.Text; }
        private static int ComboInt(ComboBox combo) { return combo == null || combo.SelectedValue == null || combo.SelectedValue is DataRowView ? 0 : Convert.ToInt32(combo.SelectedValue); }
        private static void SelectValue(ComboBox combo, object value) { if (combo == null || combo.DataSource == null || value == null) return; try { combo.SelectedValue = value; } catch (ArgumentException) { } }
        private static void SelectText(ComboBox combo, string value) { if (combo == null) return; var index = combo.FindStringExact(value); if (index >= 0) combo.SelectedIndex = index; }
        private static void SetNumber(NumericUpDown control, DataRow row, string column) { var value = Number(row, column); control.Value = Math.Min(control.Maximum, Math.Max(control.Minimum, value)); }

        private static HttpClient CreateApiClient()
        {
            return new HttpClient { BaseAddress = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri() };
        }

        private void LoadInquiryLookups()
        {
            try
            {
                var lookups = ApiGet<InquiryLookupsDto>("api/frontdesk/inquiries/lookups");
                if (lookups == null || lookups.Categories == null || lookups.Clients == null || lookups.Materials == null)
                    throw new InvalidOperationException("The inquiry service returned incomplete lookup data.");
                lookupCategories.AddRange(lookups.Categories);
                lookupClients = CreateLookupTable("ClientId", "DisplayName", lookups.Clients, delegate(ClientOptionDto item) { return new object[] { item.ClientId, item.DisplayName, item.CompanyName }; });
                lookupMaterials = CreateMaterialTable(lookups.Materials);
            }
            catch (Exception ex)
            {
                ShowApiError(this, "Inquiry form options could not be loaded.", ex);
                lookupClients = CreateEmptyLookupTable("ClientId", "DisplayName", typeof(int), typeof(string));
                lookupMaterials = CreateEmptyLookupTable("MaterialId", "MaterialName", typeof(int), typeof(string));
            }
        }

        private static DataTable CreateLookupTable<T>(string idColumn, string nameColumn, IEnumerable<T> items, Func<T, object[]> values)
        {
            var table = new DataTable();
            table.Columns.Add(idColumn, typeof(int));
            table.Columns.Add(nameColumn, typeof(string));
            if (typeof(T) == typeof(ClientOptionDto)) table.Columns.Add("CompanyName", typeof(string));
            foreach (var item in items) table.Rows.Add(values(item));
            return table;
        }

        private static DataTable CreateMaterialTable(IEnumerable<MaterialOptionDto> materials)
        {
            var table = CreateEmptyLookupTable("MaterialId", "MaterialName", typeof(int), typeof(string));
            table.Columns.Add("Category", typeof(string));
            table.Columns.Add("UnitCost", typeof(decimal));
            foreach (var item in materials) table.Rows.Add(item.MaterialId, item.MaterialName, item.Category, item.UnitCost);
            return table;
        }

        private static DataTable CreateEmptyLookupTable(string idColumn, string nameColumn, Type idType, Type nameType)
        {
            var table = new DataTable();
            table.Columns.Add(idColumn, idType);
            table.Columns.Add(nameColumn, nameType);
            return table;
        }

        private T ApiGet<T>(string path)
        {
            return DeserializeApiResponse<T>(ApiRequest("GET", path, null, false));
        }

        private T ApiPost<T>(string path, object payload)
        {
            return DeserializeApiResponse<T>(ApiRequest("POST", path, payload, false));
        }

        private T ApiPut<T>(string path, object payload)
        {
            return DeserializeApiResponse<T>(ApiRequest("PUT", path, payload, false));
        }

        private string ApiRequest(string method, string path, object payload, bool allowEmptyResponse)
        {
            using (var request = new HttpRequestMessage(new HttpMethod(method), path))
            {
                request.Headers.Add("X-Company-Id", GetCompanyId().ToString(CultureInfo.InvariantCulture));
                request.Headers.Add("X-Staff-User-Id", GetUserInt("StaffUserId").ToString(CultureInfo.InvariantCulture));
                request.Headers.Accept.ParseAdd("application/json");
                if (payload != null)
                    request.Content = new StringContent(Json.Serialize(payload), Encoding.UTF8, "application/json");
                using (var response = ApiClient.SendAsync(request).GetAwaiter().GetResult())
                {
                    var content = response.Content == null ? string.Empty : response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    if (!response.IsSuccessStatusCode) throw CreateApiFailure(response, content);
                    if (allowEmptyResponse && response.StatusCode != System.Net.HttpStatusCode.NoContent)
                        throw new InvalidOperationException("The inquiry service returned an unexpected success status for " + method + " " + path + ".");
                    if (!allowEmptyResponse && string.IsNullOrWhiteSpace(content))
                        throw new InvalidOperationException("The inquiry service returned an empty response for " + method + " " + path + ".");
                    return content;
                }
            }
        }

        private static T DeserializeApiResponse<T>(string content)
        {
            try
            {
                return Json.Deserialize<T>(content);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("The inquiry service returned an unreadable response.", ex);
            }
        }

        private static ApiFailureException CreateApiFailure(HttpResponseMessage response, string content)
        {
            var title = "API request failed";
            var detail = string.Empty;
            if (!string.IsNullOrWhiteSpace(content))
            {
                try
                {
                    var problem = Json.Deserialize<ApiErrorResponseDto>(content);
                    if (problem != null)
                    {
                        if (!string.IsNullOrWhiteSpace(problem.Title)) title = problem.Title;
                        detail = !string.IsNullOrWhiteSpace(problem.Detail) ? problem.Detail : problem.Message;
                    }
                }
                catch (Exception)
                {
                    try
                    {
                        var values = Json.Deserialize<Dictionary<string, object>>(content);
                        if (values != null)
                        {
                            object value;
                            if (values.TryGetValue("title", out value) && value != null) title = Convert.ToString(value);
                            if (values.TryGetValue("detail", out value) && value != null) detail = Convert.ToString(value);
                            else if (values.TryGetValue("message", out value) && value != null) detail = Convert.ToString(value);
                        }
                    }
                    catch (Exception) { detail = content; }
                }
            }
            return new ApiFailureException((int)response.StatusCode, title, detail);
        }

        private int GetCompanyId()
        {
            var value = GetUserValue("CompanyId");
            if (string.IsNullOrWhiteSpace(value)) value = GetUserValue("CompanyID");
            int companyId;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out companyId) && companyId > 0 ? companyId : 1;
        }

        private int GetUserInt(string column)
        {
            int value;
            return int.TryParse(GetUserValue(column), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        private static DataTable CreateInquiryTable()
        {
            var table = new DataTable();
            table.Columns.Add("EnquiryId", typeof(int));
            table.Columns.Add("EnquiryCode", typeof(string));
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("DisplayName", typeof(string));
            table.Columns.Add("CompanyName", typeof(string));
            table.Columns.Add("ProductCategory", typeof(string));
            table.Columns.Add("Specifications", typeof(string));
            table.Columns.Add("EstimatedCost", typeof(decimal));
            table.Columns.Add("Status", typeof(string));
            table.Columns.Add("FollowUpDate", typeof(DateTime));
            table.Columns.Add("CreatedAt", typeof(DateTime));
            table.Columns.Add("IsArchived", typeof(bool));
            table.Columns.Add("BoardStage", typeof(string));
            return table;
        }

        private static DataTable ToDataTable(IEnumerable<InquiryRecordDto> records)
        {
            if (records == null) throw new InvalidOperationException("The inquiry service omitted an inquiry collection.");
            var table = CreateInquiryTable();
            foreach (var record in records)
            {
                if (record == null) throw new InvalidOperationException("The inquiry service returned an invalid inquiry record.");
                DateTime createdAt;
                if (!DateTime.TryParse(record.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out createdAt))
                    throw new InvalidOperationException("The inquiry service returned an invalid inquiry creation date.");
                DateTime followUpDate;
                var row = table.NewRow();
                row["EnquiryId"] = record.EnquiryId;
                row["EnquiryCode"] = record.EnquiryCode ?? string.Empty;
                row["ClientId"] = record.ClientId;
                row["DisplayName"] = record.DisplayName ?? string.Empty;
                row["CompanyName"] = record.CompanyName ?? string.Empty;
                row["ProductCategory"] = record.ProductCategory ?? string.Empty;
                row["Specifications"] = record.Specifications ?? string.Empty;
                row["EstimatedCost"] = record.EstimatedCost;
                row["Status"] = record.Status ?? string.Empty;
                row["FollowUpDate"] = DateTime.TryParse(record.FollowUpDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out followUpDate) ? (object)followUpDate : DBNull.Value;
                row["CreatedAt"] = createdAt;
                row["IsArchived"] = record.IsArchived;
                row["BoardStage"] = record.BoardStage ?? string.Empty;
                table.Rows.Add(row);
            }
            return table;
        }

        private void FocusValidationField(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return;
            var value = title.ToLowerInvariant();
            Control control = null;
            if (value.Contains("client")) control = enquiryClient;
            else if (value.Contains("category")) control = enquiryCategory;
            else if (value.Contains("material")) control = enquiryMaterial;
            else if (value.Contains("specification") || value.Contains("print size")) control = enquirySpecifications;
            else if (value.Contains("quantity")) control = enquiryQuantity;
            else if (value.Contains("estimated")) control = enquiryCost;
            if (control != null) control.Focus();
        }

        private static void ShowApiError(IWin32Window owner, string context, Exception exception)
        {
            var failure = exception as ApiFailureException;
            var message = context + " " + (failure == null ? exception.Message : failure.Message);
            MessageBox.Show(owner, message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public sealed class InquiryLookupsDto
        {
            public List<string> Categories { get; set; }
            public List<ClientOptionDto> Clients { get; set; }
            public List<MaterialOptionDto> Materials { get; set; }
        }

        public sealed class ClientOptionDto
        {
            public int ClientId { get; set; }
            public string DisplayName { get; set; }
            public string CompanyName { get; set; }
        }

        public sealed class MaterialOptionDto
        {
            public int MaterialId { get; set; }
            public string MaterialName { get; set; }
            public string Category { get; set; }
            public decimal UnitCost { get; set; }
        }

        public sealed class InquiryListResponseDto
        {
            public List<InquiryRecordDto> Rows { get; set; }
            public List<InquiryRecordDto> NewInquiries { get; set; }
            public List<InquiryRecordDto> QuotedInquiries { get; set; }
            public List<InquiryRecordDto> FollowUpInquiries { get; set; }
        }

        public sealed class InquiryRecordDto
        {
            public int EnquiryId { get; set; }
            public string EnquiryCode { get; set; }
            public int ClientId { get; set; }
            public string DisplayName { get; set; }
            public string CompanyName { get; set; }
            public string ProductCategory { get; set; }
            public string Specifications { get; set; }
            public decimal EstimatedCost { get; set; }
            public string Status { get; set; }
            public string FollowUpDate { get; set; }
            public string CreatedAt { get; set; }
            public bool IsArchived { get; set; }
            public string BoardStage { get; set; }
        }

        public sealed class EstimateResponseDto
        {
            public decimal Amount { get; set; }
        }

        public sealed class InquiryMutationRequestDto
        {
            public int ClientId { get; set; }
            public string Category { get; set; }
            public int MaterialId { get; set; }
            public string Material { get; set; }
            public string Specification { get; set; }
            public string Quantity { get; set; }
            public decimal EstimatedCost { get; set; }
            public string Status { get; set; }
            public string FollowUpDate { get; set; }
            public int StaffUserId { get; set; }
        }

        public sealed class ArchiveInquiryRequestDto
        {
            public bool IsArchived { get; set; }
            public int StaffUserId { get; set; }
        }

        public sealed class MutationResponseDto
        {
            public int EnquiryId { get; set; }
            public string EnquiryCode { get; set; }
            public string TicketNumber { get; set; }
        }

        public sealed class ApiErrorResponseDto
        {
            public string Title { get; set; }
            public string Detail { get; set; }
            public string Message { get; set; }
        }

        private sealed class ApiFailureException : Exception
        {
            public int StatusCode { get; private set; }
            public string Title { get; private set; }

            public ApiFailureException(int statusCode, string title, string detail)
                : base("HTTP " + statusCode.ToString(CultureInfo.InvariantCulture) + ": " + title + (string.IsNullOrWhiteSpace(detail) ? string.Empty : " — " + detail))
            {
                StatusCode = statusCode;
                Title = title;
            }
        }

        private void AttachWindowDrag(Control control)
        {
            control.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendWindowMessage(Handle, WmNcLButtonDown, HtCaption, IntPtr.Zero);
            };
        }

        private void DisableMnemonics(Control root)
        {
            var label = root as Label;
            if (label != null) label.UseMnemonic = false;
            foreach (Control child in root.Controls) DisableMnemonics(child);
        }

        private static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            var diameter = radius * 2;
            if (diameter <= 0) { path.AddRectangle(rect); return path; }
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private sealed class RoundedPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }
            public RoundedPanel() { Radius = 0; BorderColor = Border; BorderStyle = BorderStyle.FixedSingle; DoubleBuffered = true; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
        }

        private sealed class BorderPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }
            public BorderPanel() { BorderColor = Border; BorderStyle = BorderStyle.FixedSingle; DoubleBuffered = true; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
        }

        private sealed class BrandMark : Control
        {
            public BrandMark() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); BackColor = Color.White; }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (var path = RoundedPath(bounds, 8))
                using (var background = new SolidBrush(Color.White))
                {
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
