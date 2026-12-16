using System;
using System.Collections.Generic;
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
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml.Linq;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms.FrontDesk
{
    public class PrintOrdersForm : Form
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
        private readonly List<string> serviceCategories = new List<string>();
        private DataTable clients;
        private DataTable materials;
        private DataTable services;
        private Panel pageHostPanel;
        private Panel orderQueueHost;
        private FlowLayoutPanel editorFlow;
        private Button activeNavButton;
        private Button[] orderStatusTabs;
        private TextBox orderSearchBox;
        private ComboBox orderServiceFilter;
        private ComboBox orderDueFilter;
        private ComboBox orderClient;
        private ComboBox orderService;
        private ComboBox orderMaterial;
        private ComboBox orderStatus;
        private NumericUpDown orderWidth;
        private NumericUpDown orderHeight;
        private NumericUpDown orderQuantity;
        private NumericUpDown orderDiscount;
        private TextBox orderArtwork;
        private DateTimePicker orderDueDate;
        private StatusPill orderStock;
        private Label orderSubtotal;
        private Label orderTotal;
        private Label orderArea;
        private Button createOrderButton;
        private bool orderPreviewReady;
        private bool orderMaterialOutOfStock;
        private Label orderQueueFooter;
        private DataGridView orderQueueGrid;
        private DataTable orderQueueData;
        private DataRow selectedOrder;
        private int selectedId;
        private bool loadingSelection;
        private bool applyingOrder;
        private string orderStatusFilter = "All orders";
        private Timer queueTimer;
        private Timer previewTimer;
        private int previewRequestVersion;
        private const int EmSetCueBanner = 0x1501;
        private const int WmNcLButtonDown = 0x00A1;
        private static readonly IntPtr HtCaption = new IntPtr(2);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string text);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        public PrintOrdersForm(DataRow user, LoginForm loginForm) : this(user, loginForm, 0)
        {
        }

        public PrintOrdersForm(DataRow user, LoginForm loginForm, int clientId)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            currentUser = user;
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
            KeyPreview = true;
            KeyDown += PrintOrdersForm_KeyDown;
            BuildShell();
            try
            {
                LoadCatalog();
            }
            catch (Exception exception)
            {
                InitializeEmptyCatalog();
                ShowApiError(this, "Print-order catalog could not be loaded.", exception);
            }
            BuildOrderPage();
            if (clientId > 0) orderClient.SelectedValue = clientId;
            DisableMnemonics(this);
            LoadOrderQueue();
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
            var sidebarFooter = new Label { Text = "PRINTCRAFT / FRONT DESK\nFront Desk workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            sidebarLayout.Controls.Add(brand, 0, 0);
            sidebarLayout.Controls.Add(workspace, 0, 1);
            sidebarLayout.Controls.Add(nav, 0, 2);
            sidebarLayout.Controls.Add(sidebarFooter, 0, 3);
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

        private void BuildOrderPage()
        {
            orderStatusFilter = "All orders";
            editorFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            orderClient = AddClientSelector("Client");
            orderClient.SelectedValueChanged += delegate { UpdateCreateButtonAvailability(); };
            orderService = AddServiceSelector("Service");
            orderMaterial = AddMaterialSelector("Material");
            orderMaterial.SelectedValueChanged += delegate { if (!applyingOrder) { UpdateMaterialAvailability(); UpdateOrderPrice(); } };
            orderService.SelectedValueChanged += delegate { if (!applyingOrder) { ConfigureSelectedService(); UpdateOrderPrice(); } };
            orderStock = AddMaterialStockField();
            orderWidth = AddNumberField("Width (in)", 105, 0, 10000, 2);
            orderHeight = AddNumberField("Height (in)", 105, 0, 10000, 2);
            orderQuantity = AddNumberField("Quantity", 105, 1, 100000, 0);
            orderArtwork = AddTextField("Artwork Notes", 260);
            SetPlaceholder(orderArtwork, "Enter artwork file name, size, or finishing notes...");
            orderStatus = AddComboField("Status", new[] { "Queued", "Pending", "Printing", "In Production", "Ready for Pickup", "Completed" });
            var dueDateField = NewFieldPanel("Due Date", 194);
            orderDueDate = new DateTimePicker { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(7) };
            dueDateField.Controls.Add(orderDueDate);
            editorFlow.Controls.Add(dueDateField);
            orderSubtotal = AddInlineStatusField("Subtotal", "PHP 0.00");
            orderDiscount = AddNumberField("Discount (PHP)", 125, 0, 100000000, 2);
            orderTotal = AddInlineStatusField("Total Amount", "PHP 0.00");
            orderWidth.ValueChanged += delegate { if (!applyingOrder) { UpdateAreaBadge(); UpdateOrderPrice(); } };
            orderHeight.ValueChanged += delegate { if (!applyingOrder) { UpdateAreaBadge(); UpdateOrderPrice(); } };
            orderQuantity.ValueChanged += delegate { if (!applyingOrder) UpdateOrderPrice(); };
            orderDiscount.ValueChanged += delegate { if (!applyingOrder) UpdateOrderPrice(); };

            queueTimer = new Timer { Interval = 300 };
            queueTimer.Tick += delegate { queueTimer.Stop(); LoadOrderQueue(); };
            previewTimer = new Timer { Interval = 250 };
            previewTimer.Tick += delegate { previewTimer.Stop(); LoadPricePreview(); };

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(BuildOrderPageHeader(), 0, 0);
            page.Controls.Add(BuildOrderToolbar(), 0, 1);
            page.Controls.Add(BuildOrderQueueCard(), 0, 2);
            pageHostPanel.Controls.Add(page);
            ConfigureSelectedService();
            UpdateMaterialAvailability();
            UpdateOrderPrice();
        }

        private Control BuildOrderPageHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  PRINT ORDERS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Print Orders", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var create = ActionButton("＋  Create order", true);
            create.Size = new Size(148, 38);
            create.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            create.Click += delegate { OpenOrderEditor(null, false); };
            header.Controls.Add(create);
            header.Resize += delegate { create.Left = header.ClientSize.Width - create.Width; };
            return header;
        }

        private Control BuildOrderToolbar()
        {
            var tools = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
            tools.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var searchHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 3, 8, 3) };
            searchHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1); };
            searchHost.Controls.Add(new Label { Text = "⌕", Size = new Size(18, 18), Location = new Point(12, 9), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Font = new Font("Segoe UI", 12F), BackColor = Color.White, UseMnemonic = false });
            orderSearchBox = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), Location = new Point(36, 9), Size = new Size(392, 20), AutoSize = false, AccessibleName = "Search order ID, client or print job" };
            SetPlaceholder(orderSearchBox, "Search order ID, client, or print job...");
            orderSearchBox.TextChanged += delegate { ScheduleQueueLoad(); };
            searchHost.Resize += delegate { if (orderSearchBox != null) orderSearchBox.Width = Math.Max(100, searchHost.ClientSize.Width - 48); };
            searchHost.Controls.Add(orderSearchBox);
            orderServiceFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 3, 0, 3), AccessibleName = "Filter print orders by service" };
            orderServiceFilter.DrawItem += OrderFilterDrawItem;
            orderServiceFilter.Items.Add("All services");
            foreach (var category in serviceCategories) orderServiceFilter.Items.Add(category);
            orderServiceFilter.SelectedIndex = 0;
            orderServiceFilter.SelectedIndexChanged += delegate { ScheduleQueueLoad(); };
            orderDueFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 3, 0, 3), AccessibleName = "Filter print orders by due date" };
            orderDueFilter.DrawItem += OrderFilterDrawItem;
            orderDueFilter.Items.AddRange(new object[] { "Any due date", "Due today", "Overdue", "Next 7 days" });
            orderDueFilter.SelectedIndex = 0;
            orderDueFilter.SelectedIndexChanged += delegate { ScheduleQueueLoad(); };
            tools.Controls.Add(searchHost, 0, 0);
            tools.Controls.Add(orderServiceFilter, 1, 0);
            tools.Controls.Add(orderDueFilter, 2, 0);
            return tools;
        }

        private Control BuildOrderQueueCard()
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            var labels = new[] { "All orders", "Queued", "Printing", "Complete", "Ready", "Archived" };
            orderStatusTabs = new Button[labels.Length];
            for (var i = 0; i < labels.Length; i++)
            {
                var status = labels[i];
                var index = i;
                var tab = new Button { Text = status, Tag = status, Size = new Size(i == 0 ? 106 : status == "Archived" ? 90 : 82, 31), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand, UseMnemonic = false };
                tab.FlatAppearance.BorderSize = 0;
                tab.Height = 34;
                tab.Click += delegate { SetOrderStatusFilter(status); };
                tab.Paint += delegate(object sender, PaintEventArgs e)
                {
                    var item = (Button)sender;
                    if (Convert.ToString(item.Tag) == orderStatusFilter)
                        using (var brush = new SolidBrush(Blue)) e.Graphics.FillRectangle(brush, 0, item.Height - 3, item.Width, 3);
                };
                orderStatusTabs[index] = tab;
                tabs.Controls.Add(tab);
            }
            orderQueueGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Vertical, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 32, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 54 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "ORDER / CLIENT", FillWeight = 122, MinimumWidth = 142 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductCategory", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 112, MinimumWidth = 105 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", DataPropertyName = "Quantity", HeaderText = "QTY", FillWeight = 50, MinimumWidth = 48 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DueDate", DataPropertyName = "DueDate", HeaderText = "DUE DATE", FillWeight = 80, MinimumWidth = 78, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TotalAmount", DataPropertyName = "TotalAmount", HeaderText = "ORDER TOTAL", FillWeight = 82, MinimumWidth = 90, DefaultCellStyle = { Format = "'PHP' #,##0.00" } });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 74, MinimumWidth = 75 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Action", DataPropertyName = "TicketNumber", HeaderText = "ACTION", FillWeight = 78, MinimumWidth = 82 });
            StyleGrid(orderQueueGrid);
            orderQueueGrid.RowTemplate.Height = 54;
            orderQueueGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            orderQueueGrid.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.Single;
            orderQueueGrid.CellPainting += OrderQueueCellPainting;
            orderQueueGrid.SelectionChanged += OrderQueueSelectionChanged;
            orderQueueGrid.CellDoubleClick += delegate { if (selectedOrder != null) OpenOrderEditor(selectedOrder, true); };
            orderQueueGrid.CellClick += OrderQueueCellClick;
            orderQueueHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            orderQueueHost.Controls.Add(orderQueueGrid);
            orderQueueFooter = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.White };
            layout.Controls.Add(tabs, 0, 0);
            layout.Controls.Add(orderQueueHost, 0, 1);
            layout.Controls.Add(orderQueueFooter, 0, 2);
            card.Controls.Add(layout);
            UpdateOrderTabStyles();
            return card;
        }

        private void SetOrderStatusFilter(string status)
        {
            orderStatusFilter = status;
            UpdateOrderTabStyles();
            ScheduleQueueLoad();
        }

        private void UpdateOrderTabStyles()
        {
            if (orderStatusTabs == null) return;
            foreach (var tab in orderStatusTabs)
            {
                var active = Convert.ToString(tab.Tag) == orderStatusFilter;
                tab.ForeColor = active ? Blue : Muted;
                tab.BackColor = Color.White;
                tab.FlatAppearance.BorderColor = active ? Blue : Color.White;
            }
            if (orderQueueGrid != null) orderQueueGrid.Invalidate();
        }

        private void ScheduleQueueLoad()
        {
            if (queueTimer == null || IsDisposed) return;
            queueTimer.Stop();
            queueTimer.Start();
        }

        private void LoadOrderQueue()
        {
            if (orderQueueGrid == null || orderQueueGrid.IsDisposed) return;
            try
            {
                var search = orderSearchBox == null ? string.Empty : orderSearchBox.Text.Trim();
                var service = orderServiceFilter == null || orderServiceFilter.SelectedIndex <= 0 ? string.Empty : Convert.ToString(orderServiceFilter.SelectedItem);
                var dueFilter = orderDueFilter == null || orderDueFilter.SelectedIndex < 0 ? 0 : orderDueFilter.SelectedIndex;
                var path = "api/frontdesk/print-orders?search=" + Uri.EscapeDataString(search) +
                    "&statusFilter=" + Uri.EscapeDataString(orderStatusFilter) +
                    "&serviceFilter=" + Uri.EscapeDataString(service) +
                    "&dueFilter=" + dueFilter.ToString(CultureInfo.InvariantCulture);
                var response = ApiGet<QueueResponse>(path);
                if (response == null || response.Orders == null || response.Counts == null)
                    throw new InvalidOperationException("The PrintCraft API returned incomplete print-order queue data.");
                orderQueueData = ToOrderTable(response.Orders);
                UpdateOrderTabCounts(response.Counts);
                loadingSelection = true;
                orderQueueGrid.DataSource = orderQueueData;
                loadingSelection = false;
                selectedOrder = null;
                selectedId = 0;
                orderQueueFooter.Text = string.IsNullOrWhiteSpace(response.ShowingText) ? "Showing " + orderQueueData.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " orders" : response.ShowingText;
                UpdateOrderActionState();
            }
            catch (Exception exception)
            {
                loadingSelection = false;
                orderQueueFooter.Text = "Print orders could not be loaded.";
                ShowApiError(this, "Print orders could not be loaded.", exception);
            }
        }

        private void UpdateOrderTabCounts(QueueCounts counts)
        {
            if (counts == null || orderStatusTabs == null) return;
            orderStatusTabs[0].Text = "All orders (" + counts.AllCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
            orderStatusTabs[1].Text = "Queued (" + counts.QueuedCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
            orderStatusTabs[2].Text = "Printing (" + counts.PrintingCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
            orderStatusTabs[3].Text = "Complete (" + counts.CompleteCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
            orderStatusTabs[4].Text = "Ready (" + counts.ReadyCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
            orderStatusTabs[5].Text = "Archived (" + counts.ArchivedCount.ToString("N0", CultureInfo.CurrentCulture) + ")";
        }

        private void OrderQueueSelectionChanged(object sender, EventArgs e)
        {
            if (loadingSelection || orderQueueGrid == null || orderQueueGrid.SelectedRows.Count == 0) return;
            var view = orderQueueGrid.SelectedRows[0].DataBoundItem as DataRowView;
            if (view == null) return;
            selectedOrder = view.Row;
            selectedId = IntValue(selectedOrder, "PrintOrderId");
            UpdateOrderActionState();
        }

        private void UpdateOrderActionState()
        {
            if (orderQueueGrid != null) orderQueueGrid.Invalidate();
        }

        private void OrderQueueCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || orderQueueGrid.Columns[e.ColumnIndex].Name != "Action") return;
            var view = orderQueueGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            selectedOrder = view.Row;
            selectedId = IntValue(selectedOrder, "PrintOrderId");
            if (IsOrderArchived(selectedOrder))
            {
                if (MessageBox.Show(this, "Restore this print order to the active queue?", "Restore order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    SetOrderArchived(selectedOrder, false, this);
                return;
            }
            OpenOrderEditor(selectedOrder, true);
        }

        private void OrderQueueCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var column = orderQueueGrid.Columns[e.ColumnIndex].Name;
            var rowView = orderQueueGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (rowView == null) return;
            var row = rowView.Row;
            if (column == "DueDate")
            {
                e.PaintBackground(e.CellBounds, true);
                var dueDate = row.IsNull("DueDate") ? DateTime.MaxValue : Convert.ToDateTime(row["DueDate"]).Date;
                var urgent = dueDate <= DateTime.Today && !IsOrderArchived(row) && !string.Equals(OrderStatusValue(row), "Completed", StringComparison.OrdinalIgnoreCase);
                TextRenderer.DrawText(e.Graphics, dueDate == DateTime.MaxValue ? string.Empty : dueDate.ToString("dd MMM yyyy", CultureInfo.CurrentCulture), orderQueueGrid.Font, e.CellBounds, urgent ? Color.FromArgb(194, 65, 12) : Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.LeftAndRightPadding);
                e.Handled = true;
                return;
            }
            if (column == "Status")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsOrderArchived(row);
                var status = NormalizeOrderStatus(OrderStatusValue(row));
                var fill = archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Complete" ? Color.FromArgb(220, 252, 231) : status == "Queued" ? Color.FromArgb(254, 243, 199) : Color.FromArgb(219, 234, 254);
                var fore = archived ? ColorTranslator.FromHtml("#64748B") : status == "Complete" ? Color.FromArgb(21, 128, 61) : status == "Queued" ? Color.FromArgb(180, 83, 9) : Blue;
                var text = archived ? "Archived" : status == "Complete" ? "Complete" : status == "Queued" ? "Queued" : "Printing";
                var width = Math.Min(e.CellBounds.Width - 10, Math.Max(58, TextRenderer.MeasureText(text, orderQueueGrid.Font).Width + 18));
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 20) / 2, width, 20);
                using (var path = RoundedPath(pill, 9)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
                return;
            }
            if (column == "TicketNumber" || column == "ProductCategory")
            {
                e.PaintBackground(e.CellBounds, true);
                var primary = column == "TicketNumber" ? TextValue(row, "TicketNumber") : TextValue(row, "ProductCategory");
                var secondary = column == "TicketNumber" ? TextValue(row, "ClientName") : TextValue(row, "MaterialName");
                if (column == "ProductCategory")
                {
                    var width = TextValue(row, "WidthInches");
                    var height = TextValue(row, "HeightInches");
                    var size = width + " × " + height + " in";
                    if (width == "0" || height == "0") size = string.Empty;
                    secondary = string.IsNullOrWhiteSpace(secondary) ? size : secondary + (string.IsNullOrWhiteSpace(size) ? string.Empty : " · " + size);
                }
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 8, e.CellBounds.Width - 14, 18);
                using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, primary, bold, bounds, ColorTranslator.FromHtml("#0F172A"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                bounds.Y += 20;
                using (var regular = new Font("Segoe UI", 7F)) TextRenderer.DrawText(e.Graphics, secondary, regular, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
                return;
            }
            if (column == "Action")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsOrderArchived(row);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, archived ? "Restore →" : "View order →", font, e.CellBounds, archived ? ColorTranslator.FromHtml("#15803D") : Blue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void OpenOrderEditor(DataRow row, bool editing)
        {
            if (editorFlow == null || orderQueueGrid == null) return;
            if (editing && row == null) { WarnSelectRow(); return; }
            applyingOrder = true;
            if (editing)
            {
                selectedOrder = row;
                selectedId = IntValue(row, "PrintOrderId");
                SelectValue(orderClient, IntValue(row, "ClientId"));
                SelectValue(orderMaterial, IntValue(row, "MaterialId"));
                SelectServiceCategory(TextValue(row, "ProductCategory"));
                SelectText(orderStatus, ToEditorStatus(OrderStatusValue(row)));
                SetNumber(orderWidth, row, "WidthInches");
                SetNumber(orderHeight, row, "HeightInches");
                SetNumber(orderQuantity, row, "Quantity");
                SetText(orderArtwork, row, "ArtworkNotes");
                SetNumber(orderDiscount, row, "DiscountAmount");
                if (!row.IsNull("DueDate"))
                {
                    var dueDate = Convert.ToDateTime(row["DueDate"]).Date;
                    orderDueDate.Value = dueDate < orderDueDate.MinDate ? orderDueDate.MinDate : dueDate > orderDueDate.MaxDate ? orderDueDate.MaxDate : dueDate;
                }
            }
            else
            {
                selectedOrder = null;
                selectedId = 0;
                ResetEditorInputs();
                orderDueDate.Value = DateTime.Today.AddDays(7);
                SelectText(orderStatus, "Queued");
            }
            applyingOrder = false;
            ConfigureSelectedService();
            UpdateMaterialAvailability();
            LoadPricePreview();
            if (editing) OpenEditOrderDialog(row); else OpenCreateOrderDialog();
        }

        private void OpenEditOrderDialog(DataRow row)
        {
            using (var dialog = new Form { Text = "View order · " + TextValue(row, "TicketNumber"), ClientSize = new Size(740, 540), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, AutoScroll = true, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var title = new Label { Text = "View order", Location = new Point(28, 22), Size = new Size(684, 30), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent };
                var subtitle = new Label { Text = TextValue(row, "TicketNumber") + " · " + TextValue(row, "ClientName"), Location = new Point(28, 56), Size = new Size(684, 24), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9.5F), BackColor = Color.Transparent };
                var card = CreateEditorCard();
                var panels = GetEditorPanels();
                ConfigureEditorFields(card, true);
                orderClient.Enabled = false;
                orderStatus.Enabled = false;
                orderStock.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                orderArtwork.Height = 34;
                orderArtwork.Multiline = false;
                orderArtwork.Font = new Font("Segoe UI", 9.5F);
                orderArtwork.BorderStyle = BorderStyle.FixedSingle;
                var archived = IsOrderArchived(row);
                var archive = new Button { Text = archived ? "Restore order" : "Archive order", Location = new Point(28, 502), Size = new Size(136, 38), BackColor = Color.White, ForeColor = archived ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#DC2626"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseMnemonic = false };
                archive.FlatAppearance.BorderColor = archive.ForeColor;
                archive.FlatAppearance.BorderSize = 1;
                archive.Click += delegate
                {
                    var prompt = archived ? "Restore this print order to the active queue?" : "Archive this print order?";
                    if (MessageBox.Show(dialog, prompt, archived ? "Restore order" : "Archive order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (SetOrderArchived(row, !archived, dialog)) { dialog.DialogResult = DialogResult.OK; dialog.Close(); }
                };
                var released = row.Table.Columns.Contains("IsReleased") && Convert.ToBoolean(row["IsReleased"], CultureInfo.InvariantCulture);
                var productionStatus = row.Table.Columns.Contains("ProductionStatus") ? TextValue(row, "ProductionStatus") : OrderStatusValue(row);
                var canRelease = !archived && !released && (IsReadyForPickup(productionStatus) || string.Equals(productionStatus, "Completed", StringComparison.OrdinalIgnoreCase)) && string.Equals(TextValue(row, "PaymentStatus"), "Paid", StringComparison.OrdinalIgnoreCase);
                var release = new Button { Text = "Release / picked up", Location = new Point(174, 502), Size = new Size(166, 38), BackColor = ColorTranslator.FromHtml("#15803D"), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = canRelease ? Cursors.Hand : Cursors.Default, UseMnemonic = false, Enabled = canRelease };
                release.FlatAppearance.BorderSize = 0;
                release.Click += delegate
                {
                    if (MessageBox.Show(dialog, "Confirm that this paid order has been released to the customer?", "Release order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        ApiPost<MutationResponse>("api/frontdesk/print-orders/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/release", new { StaffUserId = GetUserInt("StaffUserId") });
                        PrintCraftCrm.Forms.BranchManager.BranchManagerPageForm.NotifyPerformanceDataChanged();
                        LoadOrderQueue();
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { ShowApiError(dialog, "The print order could not be released.", exception); }
                };
                var cancel = new Button { Text = "Cancel", Location = new Point(472, 502), Size = new Size(104, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand, UseMnemonic = false };
                cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1");
                cancel.FlatAppearance.BorderSize = 1;
                var save = new Button { Text = "Save changes", Location = new Point(588, 502), Size = new Size(124, 38), BackColor = ColorTranslator.FromHtml("#F97316"), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseMnemonic = false };
                save.FlatAppearance.BorderSize = 0;
                save.Click += delegate
                {
                    if (MessageBox.Show(dialog, "Are you sure you want to save these order changes?", "Confirm changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (!SaveOrder(true, dialog)) return;
                    MessageBox.Show(dialog, "The print order was updated successfully.", "Order updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };
                dialog.Controls.Add(card);
                dialog.Controls.Add(title);
                dialog.Controls.Add(subtitle);
                dialog.Controls.Add(archive);
                dialog.Controls.Add(release);
                dialog.Controls.Add(cancel);
                dialog.Controls.Add(save);
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "View order", subtitle.Text);
                try { dialog.ShowDialog(this); }
                finally
                {
                    orderClient.Enabled = true;
                    orderStatus.Enabled = true;
                    RestoreEditorPanels(panels);
                }
            }
        }

        private void OpenCreateOrderDialog()
        {
            using (var dialog = new Form { Text = "Create print order", ClientSize = new Size(740, 540), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, AutoScroll = true, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var title = new Label { Text = "Create print order", Location = new Point(28, 22), Size = new Size(684, 30), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent };
                var subtitle = new Label { Text = "Complete the details and save to keep customer operations up to date.", Location = new Point(28, 56), Size = new Size(684, 24), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9.5F), BackColor = Color.Transparent };
                var card = CreateEditorCard();
                var panels = GetEditorPanels();
                ConfigureEditorFields(card, false);
                orderStock.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                orderTotal.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
                orderTotal.ForeColor = ColorTranslator.FromHtml("#0F172A");
                orderTotal.TextAlign = ContentAlignment.MiddleCenter;
                orderArtwork.Height = 34;
                orderArtwork.Multiline = false;
                orderArtwork.Font = new Font("Segoe UI", 9.5F);
                orderArtwork.BorderStyle = BorderStyle.FixedSingle;
                var cancel = new Button { Text = "Cancel", Location = new Point(480, 502), Size = new Size(96, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand, UseMnemonic = false };
                cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1");
                cancel.FlatAppearance.BorderSize = 1;
                var create = new Button { Text = "Create order", Location = new Point(588, 502), Size = new Size(124, 38), BackColor = ColorTranslator.FromHtml("#F97316"), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseMnemonic = false, Enabled = false };
                createOrderButton = create;
                UpdateCreateButtonAvailability();
                create.FlatAppearance.BorderSize = 0;
                create.Click += delegate
                {
                    if (!create.Enabled) return;
                    if (string.IsNullOrWhiteSpace(orderArtwork.Text))
                    {
                        MessageBox.Show(dialog, "Enter artwork notes before creating the print order.", "Artwork notes required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        orderArtwork.Focus();
                        return;
                    }
                    if (MessageBox.Show(dialog, "Are you sure you want to create this print order?", "Confirm order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (!SaveOrder(false, dialog)) return;
                    MessageBox.Show(dialog, "The print order was created successfully.", "Order created", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };
                dialog.Controls.Add(card);
                dialog.Controls.Add(title);
                dialog.Controls.Add(subtitle);
                dialog.Controls.Add(cancel);
                dialog.Controls.Add(create);
                dialog.AcceptButton = create;
                dialog.CancelButton = cancel;
                SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Create print order", "Complete the details and save to keep customer operations up to date.");
                try { dialog.ShowDialog(this); }
                finally
                {
                    createOrderButton = null;
                    orderArea = null;
                    RestoreEditorPanels(panels);
                }
            }
        }

        private Panel CreateEditorCard()
        {
            var card = new Panel { Location = new Point(28, 92), Size = new Size(684, 392), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = Padding.Empty };
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Border))
                using (var path = RoundedPath(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 12)) e.Graphics.DrawPath(pen, path);
            };
            return card;
        }

        private Control[] GetEditorPanels()
        {
            return new Control[] { orderClient.Parent, orderService.Parent, orderMaterial.Parent, orderStock.Parent, orderWidth.Parent, orderHeight.Parent, orderQuantity.Parent, orderDueDate.Parent, orderArtwork.Parent, orderStatus.Parent, orderDiscount.Parent, orderTotal.Parent };
        }

        private void ConfigureEditorFields(Control card, bool editing)
        {
            var service = SelectedServiceRow();
            var dimensionBased = service != null && IsDimensionBasedService(service);
            ConfigureOrderEditorField(card, orderClient, "Client *", 24, 20, 200);
            ConfigureOrderEditorField(card, orderService, "Service *", 242, 20, 200);
            ConfigureOrderEditorField(card, orderMaterial, "Material *", 460, 20, 200);
            ConfigureOrderEditorField(card, orderStock, "Material Stock Availability", 24, 106, 200);
            ConfigureOrderEditorField(card, orderWidth, dimensionBased ? "Width (in) *" : "Width (in)", 242, 106, 130);
            ConfigureOrderEditorField(card, orderHeight, dimensionBased ? "Height (in) *" : "Height (in)", 386, 106, 130);
            ConfigureOrderEditorField(card, orderQuantity, "Quantity *", 530, 106, 130);
            ConfigureOrderEditorField(card, orderDueDate, "Due Date *", 24, 192, 200);
            ConfigureOrderEditorField(card, orderArtwork, "Artwork Notes *", 242, 192, 268);
            ConfigureOrderEditorField(card, orderStatus, editing ? "Status *" : "Initial Status *", 524, 192, 136);
            if (editing) ConfigureOrderEditorField(card, orderDiscount, "Discount (PHP)", 24, 278, 310);
            ConfigureOrderEditorField(card, orderTotal, "Total Amount", editing ? 350 : 24, 278, editing ? 310 : 636);
            var totalPanel = orderTotal.Parent as Panel;
            if (totalPanel != null)
            {
                totalPanel.BackColor = editing ? ColorTranslator.FromHtml("#F8FAFC") : Color.White;
                totalPanel.BorderStyle = BorderStyle.FixedSingle;
                if (editing)
                {
                    totalPanel.Location = new Point(350, 289);
                    totalPanel.Size = new Size(310, 48);
                    totalPanel.Padding = new Padding(12, 0, 12, 0);
                    var totalLabel = totalPanel.Controls.OfType<Label>().FirstOrDefault(label => label != orderTotal);
                    if (totalLabel != null)
                    {
                        totalLabel.Text = "TOTAL AMOUNT";
                        totalLabel.Location = new Point(12, 0);
                        totalLabel.Size = new Size(122, 46);
                        totalLabel.TextAlign = ContentAlignment.MiddleLeft;
                        totalLabel.ForeColor = ColorTranslator.FromHtml("#64748B");
                        totalLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                    }
                    orderTotal.Location = new Point(132, 0);
                    orderTotal.Size = new Size(166, 46);
                    orderTotal.TextAlign = ContentAlignment.MiddleRight;
                    orderTotal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
                    orderTotal.ForeColor = ColorTranslator.FromHtml("#0F172A");
                }
            }
            orderTotal.BackColor = Color.White;
            orderTotal.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            orderTotal.ForeColor = Navy;
            orderTotal.TextAlign = ContentAlignment.MiddleCenter;
            if (editing)
            {
                orderTotal.BackColor = ColorTranslator.FromHtml("#F8FAFC");
                orderTotal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
                orderTotal.ForeColor = ColorTranslator.FromHtml("#0F172A");
                orderTotal.TextAlign = ContentAlignment.MiddleRight;
            }
            if (orderArea == null || orderArea.IsDisposed) orderArea = new Label();
            orderArea.Location = new Point(242, 166);
            orderArea.Size = new Size(274, 18);
            orderArea.BackColor = Color.FromArgb(248, 250, 252);
            orderArea.ForeColor = Muted;
            orderArea.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            orderArea.TextAlign = ContentAlignment.MiddleCenter;
            orderArea.Visible = dimensionBased;
            card.Controls.Add(orderArea);
            UpdateAreaBadge();
        }

        private void ConfigureOrderEditorField(Control parent, Control input, string labelText, int x, int y, int width)
        {
            var panel = input.Parent as Panel;
            if (panel == null) return;
            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, 70);
            panel.Margin = Padding.Empty;
            panel.Padding = Padding.Empty;
            panel.BackColor = parent.BackColor;
            foreach (Control child in panel.Controls)
            {
                var fieldLabel = child as Label;
                if (fieldLabel == null || child == input) continue;
                fieldLabel.Text = labelText;
                fieldLabel.Dock = DockStyle.None;
                fieldLabel.Location = Point.Empty;
                fieldLabel.Size = new Size(width, 20);
                fieldLabel.ForeColor = ColorTranslator.FromHtml("#1E293B");
                fieldLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                fieldLabel.BackColor = Color.Transparent;
            }
            input.Dock = DockStyle.None;
            input.Location = new Point(0, 24);
            input.Size = new Size(width, 34);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            if (!(input is DateTimePicker)) input.Font = new Font("Segoe UI", 9.5F);
            var textBox = input as TextBox;
            if (textBox != null) textBox.AutoSize = false;
            var label = input as Label;
            if (label != null) { label.AutoSize = false; label.TextAlign = ContentAlignment.MiddleLeft; }
            parent.Controls.Add(panel);
        }

        private void RestoreEditorPanels(IEnumerable<Control> panels)
        {
            foreach (var panel in panels)
            {
                if (panel == null) continue;
                if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                panel.Location = Point.Empty;
                editorFlow.Controls.Add(panel);
            }
        }

        private bool SaveOrder(bool editing, IWin32Window owner)
        {
            var payload = new SaveOrderRequest
            {
                ClientId = ComboInt(orderClient),
                ServiceId = ComboInt(orderService),
                MaterialId = ComboInt(orderMaterial),
                Width = IsCurrentServiceDimensionBased() ? orderWidth.Value : 0m,
                Height = IsCurrentServiceDimensionBased() ? orderHeight.Value : 0m,
                Quantity = (int)orderQuantity.Value,
                ArtworkNotes = orderArtwork.Text.Trim(),
                Status = ComboText(orderStatus),
                Discount = editing ? orderDiscount.Value : 0m,
                DueDate = orderDueDate.Value.Date.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
                StaffUserId = GetUserInt("StaffUserId")
            };
            try
            {
                if (editing)
                {
                    if (selectedId <= 0) { WarnSelectRow(); return false; }
                    ApiPut<MutationResponse>("api/frontdesk/print-orders/" + selectedId.ToString(CultureInfo.InvariantCulture), payload);
                }
                else
                {
                    ApiPost<MutationResponse>("api/frontdesk/print-orders", payload);
                }
                selectedOrder = null;
                selectedId = 0;
                PrintCraftCrm.Forms.BranchManager.BranchManagerPageForm.NotifyPerformanceDataChanged();
                LoadOrderQueue();
                return true;
            }
            catch (Exception exception)
            {
                ShowApiError(owner, editing ? "The print order could not be updated." : "The print order could not be created.", exception);
                return false;
            }
        }

        private bool SetOrderArchived(DataRow row, bool archived, IWin32Window owner)
        {
            if (row == null) return false;
            var staffUserId = GetUserInt("StaffUserId");
            var orderId = IntValue(row, "PrintOrderId");
            try
            {
                ApiPut<MutationResponse>("api/frontdesk/print-orders/" + orderId.ToString(CultureInfo.InvariantCulture) + "/archive", new ArchiveRequest { Archived = archived, StaffUserId = staffUserId });
                PrintCraftCrm.Forms.BranchManager.BranchManagerPageForm.NotifyPerformanceDataChanged();
                selectedOrder = null;
                selectedId = 0;
                LoadOrderQueue();
                return true;
            }
            catch (Exception exception)
            {
                ShowApiError(owner, archived ? "The print order could not be archived." : "The print order could not be restored.", exception);
                return false;
            }
        }

        private void NotifySelectedOrder()
        {
            var row = selectedOrder;
            if (row == null) { WarnSelectRow(); return; }
            var email = TextValue(row, "ClientEmail");
            if (string.IsNullOrWhiteSpace(email)) { MessageBox.Show(this, "The selected client has no email address. Add an email address before sending a pickup update.", "Email address required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var staffUserId = GetUserInt("StaffUserId");
            if (staffUserId <= 0) { MessageBox.Show(this, "The signed-in Front Desk account does not contain a valid StaffUserId. Sign in again before sending a pickup update.", "Staff account required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Send a pickup update to " + email + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var orderId = IntValue(row, "PrintOrderId");
                var response = ApiPost<NotificationResponse>("api/frontdesk/print-orders/" + orderId.ToString(CultureInfo.InvariantCulture) + "/pickup-notification", new StaffRequest { StaffUserId = staffUserId });
                var delivered = response != null && response.Delivered;
                var message = response == null || string.IsNullOrWhiteSpace(response.Message)
                    ? delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo)."
                    : response.Message;
                MessageBox.Show(this, message, delivered ? "Email sent" : "Email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadOrderQueue();
            }
            catch (Exception exception) { ShowApiError(this, "The pickup email could not be processed.", exception); }
        }

        private void PrintOrdersForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control || e.KeyCode != Keys.E) return;
            e.Handled = true;
            e.SuppressKeyPress = true;
            NotifySelectedOrder();
        }

        private void UpdateOrderPrice()
        {
            if (orderSubtotal == null || orderTotal == null || previewTimer == null) return;
            orderPreviewReady = false;
            UpdateCreateButtonAvailability();
            previewTimer.Stop();
            previewTimer.Start();
        }

        private void LoadPricePreview()
        {
            if (orderSubtotal == null || orderTotal == null || IsDisposed) return;
            var requestVersion = ++previewRequestVersion;
            var materialId = ComboInt(orderMaterial);
            var serviceId = ComboInt(orderService);
            var dimensionBased = IsCurrentServiceDimensionBased();
            var width = dimensionBased && orderWidth != null ? orderWidth.Value : 0m;
            var height = dimensionBased && orderHeight != null ? orderHeight.Value : 0m;
            var quantity = orderQuantity == null ? 1 : (int)orderQuantity.Value;
            var discount = createOrderButton != null || orderDiscount == null ? 0m : orderDiscount.Value;
            if (serviceId <= 0 || materialId <= 0)
            {
                orderPreviewReady = false;
                orderSubtotal.Text = Php(0m);
                orderTotal.Text = Php(0m);
                UpdateCreateButtonAvailability();
                return;
            }
            var path = "api/frontdesk/print-orders/price-preview?materialId=" + materialId.ToString(CultureInfo.InvariantCulture) +
                "&serviceId=" + serviceId.ToString(CultureInfo.InvariantCulture) +
                "&width=" + Uri.EscapeDataString(width.ToString(CultureInfo.InvariantCulture)) +
                "&height=" + Uri.EscapeDataString(height.ToString(CultureInfo.InvariantCulture)) +
                "&quantity=" + quantity.ToString(CultureInfo.InvariantCulture) +
                "&discount=" + Uri.EscapeDataString(discount.ToString(CultureInfo.InvariantCulture));
            try
            {
                var preview = ApiGet<PricePreview>(path);
                if (requestVersion != previewRequestVersion || preview == null) return;
                orderSubtotal.Text = Php(preview.Subtotal);
                orderTotal.Text = Php(preview.Total);
                orderMaterialOutOfStock = preview.OutOfStock;
                orderStock.Text = preview.AvailabilityText ?? string.Empty;
                orderStock.SetColors(SafeColor(preview.AvailabilityBackColor, ColorTranslator.FromHtml("#F8FAFC")), SafeColor(preview.AvailabilityForeColor, Blue));
                orderPreviewReady = !preview.OutOfStock && preview.Total > 0m;
                UpdateCreateButtonAvailability();
            }
            catch (Exception exception)
            {
                if (requestVersion != previewRequestVersion) return;
                orderPreviewReady = false;
                orderStock.Text = "Stock check unavailable";
                orderStock.SetColors(ColorTranslator.FromHtml("#FEE2E2"), ColorTranslator.FromHtml("#DC2626"));
                UpdateCreateButtonAvailability();
                ShowApiError(this, "The order estimate and material availability could not be refreshed.", exception);
            }
        }

        private void UpdateMaterialAvailability()
        {
            if (orderStock == null) return;
            var material = SelectedMaterialRow();
            if (material == null)
            {
                orderMaterialOutOfStock = false;
                orderStock.Text = "Choose a compatible material";
                orderStock.SetColors(ColorTranslator.FromHtml("#F8FAFC"), Muted);
                UpdateCreateButtonAvailability();
                return;
            }
            var quantity = DecimalValue(material, "QuantityOnHand");
            var unit = TextValue(material, "UnitOfMeasure");
            var stockText = quantity.ToString("0.##", CultureInfo.CurrentCulture) + (string.IsNullOrWhiteSpace(unit) ? string.Empty : " " + unit);
            if (quantity <= 0m)
            {
                orderMaterialOutOfStock = true;
                orderStock.Text = "Out of Stock · " + stockText;
                orderStock.SetColors(ColorTranslator.FromHtml("#FEE2E2"), ColorTranslator.FromHtml("#DC2626"));
            }
            else if (quantity <= DecimalValue(material, "ReorderLevel"))
            {
                orderMaterialOutOfStock = false;
                orderStock.Text = "Low Stock · " + stockText;
                orderStock.SetColors(ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#D97706"));
            }
            else
            {
                orderMaterialOutOfStock = false;
                orderStock.Text = "In Stock · " + stockText;
                orderStock.SetColors(ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#16A34A"));
            }
            UpdateCreateButtonAvailability();
        }

        private void ConfigureSelectedService()
        {
            var service = SelectedServiceRow();
            var dimensionBased = service != null && IsDimensionBasedService(service);
            if (orderWidth != null) orderWidth.Enabled = dimensionBased;
            if (orderHeight != null) orderHeight.Enabled = dimensionBased;
            if (!dimensionBased && orderWidth != null && orderHeight != null)
            {
                applyingOrder = true;
                orderWidth.Value = 0m;
                orderHeight.Value = 0m;
                applyingOrder = false;
            }
            if (orderArea != null) orderArea.Visible = dimensionBased;

            if (orderMaterial != null && materials != null)
            {
                var previousMaterialId = ComboInt(orderMaterial);
                var compatibleMaterials = materials.Clone();
                if (service != null)
                    foreach (DataRow material in materials.Rows)
                        if (IsMaterialCompatible(service, material)) compatibleMaterials.ImportRow(material);
                applyingOrder = true;
                orderMaterial.DataSource = compatibleMaterials;
                orderMaterial.DisplayMember = "MaterialName";
                orderMaterial.ValueMember = "MaterialId";
                if (compatibleMaterials.Rows.Count == 0)
                {
                    orderMaterial.SelectedIndex = -1;
                    orderMaterial.Enabled = false;
                }
                else
                {
                    orderMaterial.Enabled = true;
                    var hasPrevious = compatibleMaterials.AsEnumerable().Any(row => IntValue(row, "MaterialId") == previousMaterialId);
                    orderMaterial.SelectedValue = hasPrevious ? (object)previousMaterialId : IntValue(compatibleMaterials.Rows[0], "MaterialId");
                }
                applyingOrder = false;
            }
            UpdateAreaBadge();
            UpdateMaterialAvailability();
        }

        private void UpdateAreaBadge()
        {
            if (orderArea == null || orderArea.IsDisposed) return;
            if (!IsCurrentServiceDimensionBased())
            {
                orderArea.Visible = false;
                return;
            }
            orderArea.Visible = true;
            var width = orderWidth == null ? 0m : orderWidth.Value;
            var height = orderHeight == null ? 0m : orderHeight.Value;
            orderArea.Text = width > 0m && height > 0m
                ? width.ToString("0.##", CultureInfo.CurrentCulture) + " × " + height.ToString("0.##", CultureInfo.CurrentCulture) + " in = " + (width * height / 144m).ToString("0.00", CultureInfo.CurrentCulture) + " sq.ft"
                : "Enter width and height to calculate area";
        }

        private void UpdateCreateButtonAvailability()
        {
            if (createOrderButton == null || createOrderButton.IsDisposed) return;
            var dimensionsValid = !IsCurrentServiceDimensionBased() || (orderWidth != null && orderHeight != null && orderWidth.Value > 0m && orderHeight.Value > 0m);
            createOrderButton.Enabled = orderPreviewReady && !orderMaterialOutOfStock && ComboInt(orderClient) > 0 && ComboInt(orderService) > 0 && ComboInt(orderMaterial) > 0 && dimensionsValid;
        }

        private DataRow SelectedServiceRow()
        {
            var selected = orderService == null ? null : orderService.SelectedItem as DataRowView;
            return selected == null ? null : selected.Row;
        }

        private DataRow SelectedMaterialRow()
        {
            var selected = orderMaterial == null ? null : orderMaterial.SelectedItem as DataRowView;
            return selected == null ? null : selected.Row;
        }

        private bool IsCurrentServiceDimensionBased()
        {
            var service = SelectedServiceRow();
            return service != null && IsDimensionBasedService(service);
        }

        private static bool IsDimensionBasedService(DataRow service)
        {
            var description = (TextValue(service, "ServiceName") + " " + TextValue(service, "Category")).ToLowerInvariant();
            if (new[] { "banner", "tarpaulin", "large format", "large-format", "vinyl", "sticker", "canvas", "poster" }.Any(description.Contains)) return true;
            var unit = TextValue(service, "UnitOfMeasure").Trim();
            return unit.IndexOf("square", StringComparison.OrdinalIgnoreCase) >= 0
                || unit.IndexOf("sq.ft", StringComparison.OrdinalIgnoreCase) >= 0
                || unit.IndexOf("area", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsMaterialCompatible(DataRow service, DataRow material)
        {
            var category = TextValue(service, "Category").Trim();
            var serviceText = (TextValue(service, "ServiceName") + " " + category).ToLowerInvariant();
            var materialText = (TextValue(material, "Category") + " " + TextValue(material, "MaterialName")).ToLowerInvariant();
            if (new[] { "banner", "tarpaulin", "large format", "large-format" }.Any(serviceText.Contains))
                return new[] { "banner", "tarpaulin", "flex", "vinyl", "canvas" }.Any(materialText.Contains);
            if (new[] { "apparel", "shirt", "t-shirt", "tshirt" }.Any(serviceText.Contains))
                return new[] { "shirt", "apparel", "transfer" }.Any(materialText.Contains);
            if (new[] { "sticker", "vinyl" }.Any(serviceText.Contains))
                return new[] { "sticker", "vinyl", "adhesive" }.Any(materialText.Contains);
            if (new[] { "business card", "cardstock", "card stock" }.Any(serviceText.Contains))
                return new[] { "paper", "cardstock", "card stock" }.Any(materialText.Contains);
            return string.Equals(category, TextValue(material, "Category"), StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(category) && materialText.Contains(category.ToLowerInvariant()));
        }

        private void LoadCatalog()
        {
            var catalog = ApiGet<CatalogResponse>("api/frontdesk/print-orders/catalog");
            if (catalog == null || catalog.Clients == null || catalog.Materials == null || catalog.Services == null || catalog.Categories == null)
                throw new InvalidOperationException("The PrintCraft API returned incomplete print-order catalog data.");
            clients = CreateClientTable(catalog.Clients);
            materials = CreateMaterialTable(catalog.Materials);
            services = CreateServiceTable(catalog.Services);
            serviceCategories.Clear();
            foreach (var category in catalog.Categories)
                if (!string.IsNullOrWhiteSpace(category) && !serviceCategories.Contains(category, StringComparer.OrdinalIgnoreCase)) serviceCategories.Add(category);
        }

        private void InitializeEmptyCatalog()
        {
            clients = CreateClientTable(new List<ClientOption>());
            materials = CreateMaterialTable(new List<MaterialOption>());
            services = CreateServiceTable(new List<ServiceOption>());
            serviceCategories.Clear();
        }

        private ComboBox AddClientSelector(string label)
        {
            var field = NewFieldPanel(label, 205);
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DataSource = clients, DisplayMember = "DisplayName", ValueMember = "ClientId", IntegralHeight = false, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2) };
            AddInput(field, combo);
            return combo;
        }

        private ComboBox AddServiceSelector(string label)
        {
            var field = NewFieldPanel(label, 205);
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DataSource = services, DisplayMember = "ServiceName", ValueMember = "ServiceId", IntegralHeight = false, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2) };
            AddInput(field, combo);
            return combo;
        }

        private ComboBox AddMaterialSelector(string label)
        {
            var field = NewFieldPanel(label, 205);
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DataSource = materials, DisplayMember = "MaterialName", ValueMember = "MaterialId", IntegralHeight = false, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2) };
            AddInput(field, combo);
            return combo;
        }

        private ComboBox AddComboField(string label, IEnumerable<string> values)
        {
            var field = NewFieldPanel(label, 185);
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2) };
            foreach (var value in values) combo.Items.Add(value);
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            AddInput(field, combo);
            return combo;
        }

        private NumericUpDown AddNumberField(string label, int width, decimal minimum, decimal maximum, int decimals)
        {
            var field = NewFieldPanel(label, width);
            var input = new NumericUpDown { Minimum = minimum, Maximum = maximum, DecimalPlaces = decimals, ThousandsSeparator = true, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2), Increment = decimals == 0 ? 1m : 0.25m };
            AddInput(field, input);
            return input;
        }

        private TextBox AddTextField(string label, int width)
        {
            var field = NewFieldPanel(label, width);
            var input = new TextBox { Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(input, "Enter " + label.ToLowerInvariant() + "...");
            AddInput(field, input);
            return input;
        }

        private Label AddInlineStatusField(string label, string value)
        {
            var field = NewFieldPanel(label, 205);
            var input = new Label { Text = value, AutoSize = false, Height = 30, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Blue, BackColor = ColorTranslator.FromHtml("#F8FAFC"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Margin = new Padding(0, 0, 0, 2) };
            AddInput(field, input);
            return input;
        }

        private StatusPill AddMaterialStockField()
        {
            var field = NewFieldPanel("Material Stock Availability", 205);
            var pill = new StatusPill("Choose a compatible material", ColorTranslator.FromHtml("#F8FAFC"), Muted) { Height = 30, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0, 0, 0, 2) };
            AddInput(field, pill);
            return pill;
        }

        private static Panel NewFieldPanel(string label, int width)
        {
            var panel = new Panel { Width = width, Height = 62, Margin = new Padding(0, 0, 10, 8), BackColor = Color.White, Padding = new Padding(0, 0, 0, 2) };
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 23, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            return panel;
        }

        private static void AddInput(Panel field, Control input)
        {
            input.Dock = DockStyle.Fill;
            field.Controls.Add(input);
            field.Controls.SetChildIndex(input, 0);
        }

        private void ResetEditorInputs()
        {
            if (orderClient != null) orderClient.SelectedIndex = -1;
            if (orderService != null) orderService.SelectedIndex = -1;
            if (orderMaterial != null) orderMaterial.SelectedIndex = -1;
            if (orderWidth != null) orderWidth.Value = 0;
            if (orderHeight != null) orderHeight.Value = 0;
            if (orderQuantity != null) orderQuantity.Value = 1;
            if (orderArtwork != null) orderArtwork.Clear();
            if (orderDiscount != null) orderDiscount.Value = 0;
            if (orderDueDate != null) orderDueDate.Value = DateTime.Today.AddDays(7);
        }

        private void SelectServiceCategory(string category)
        {
            if (orderService == null || services == null) return;
            foreach (DataRow service in services.Rows)
            {
                if (!string.Equals(TextValue(service, "Category"), category, StringComparison.OrdinalIgnoreCase)) continue;
                orderService.SelectedValue = IntValue(service, "ServiceId");
                return;
            }
            orderService.SelectedIndex = -1;
        }

        private static void SelectValue(ComboBox combo, object value)
        {
            if (combo == null || combo.DataSource == null || value == null) return;
            try { combo.SelectedValue = value; } catch (ArgumentException) { }
        }

        private static void SelectText(ComboBox combo, string value)
        {
            if (combo == null) return;
            var index = combo.FindStringExact(value);
            if (index >= 0) combo.SelectedIndex = index;
        }

        private static void SetNumber(NumericUpDown control, DataRow row, string column)
        {
            if (control == null) return;
            var value = DecimalValue(row, column);
            control.Value = Math.Min(control.Maximum, Math.Max(control.Minimum, value));
        }

        private static void SetText(TextBox control, DataRow row, string column)
        {
            if (control != null) control.Text = TextValue(row, column);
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
            if (text == "Print Orders") { activeNavButton = button; button.Invalidate(); }
        }

        private void Navigate(Button button)
        {
            var destination = button.Text.Trim();
            if (string.Equals(destination, "Print Orders", StringComparison.OrdinalIgnoreCase)) return;
            var candidates = FormTypeNames(destination);
            if (candidates.Length == 0)
            {
                MessageBox.Show(this, "The " + destination + " page is not available yet.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Form target = null;
            foreach (Form openForm in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (openForm == null || openForm.IsDisposed) continue;
                if (candidates.Contains(openForm.GetType().Name)) { target = openForm; break; }
            }
            if (target == null)
            {
                Type targetType = null;
                var assembly = Assembly.GetExecutingAssembly();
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
                try { target = (Form)Activator.CreateInstance(targetType, new object[] { currentUser, loginForm }); }
                catch (Exception exception)
                {
                    var cause = exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                    MessageBox.Show(this, "The " + destination + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            if (target == null || target.IsDisposed) return;
            var dashboard = target as FrontDeskDashboardForm;
            if (dashboard != null) dashboard.ActivateDashboard();
            else
            {
                target.Show();
                target.WindowState = FormWindowState.Maximized;
                target.BringToFront();
                target.Activate();
            }
            Hide();
        }

        private static string[] FormTypeNames(string destination)
        {
            if (destination == "Dashboard") return new[] { "FrontDeskDashboardForm" };
            if (destination == "Client Profiles") return new[] { "ManageClientProfilesForm", "FrontDeskClientProfilesForm", "FrontDeskClientsForm" };
            if (destination == "Inquiries & Quotes") return new[] { "InquiriesQuotesForm", "FrontDeskInquiriesQuotesForm", "FrontDeskInquiriesForm" };
            if (destination == "Print Orders") return new[] { "PrintOrdersForm", "FrontDeskPrintOrdersForm" };
            if (destination == "Invoices & Payments") return new[] { "InvoicesPaymentsForm" };
            if (destination == "Feedback & Complaints") return new[] { "LogFeedbackComplaintsForm" };
            return new string[0];
        }

        private void SignOut()
        {
            var forms = Application.OpenForms.Cast<Form>().Where(form => form != null && form != loginForm && form.GetType().Namespace != null && form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.FrontDesk", StringComparison.Ordinal)).ToArray();
            foreach (var form in forms) if (!form.IsDisposed) form.Close();
            if (loginForm != null && !loginForm.IsDisposed)
            {
                if (loginForm.WindowState == FormWindowState.Minimized) loginForm.WindowState = FormWindowState.Normal;
                loginForm.Show();
                loginForm.BringToFront();
                loginForm.Activate();
            }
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
            }
            if (button == activeNavButton)
            {
                using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
            }
            TextRenderer.DrawText(e.Graphics, button.Text, button.Font, new Rectangle(14, 0, button.Width - 22, button.Height), button.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void OrderFilterDrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index >= 0)
            {
                var combo = sender as ComboBox;
                TextRenderer.DrawText(e.Graphics, Convert.ToString(combo.Items[e.Index]), e.Font, e.Bounds, e.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.LeftAndRightPadding);
            }
            e.DrawFocusRectangle();
        }

        private static void StyleGrid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ScrollBars = ScrollBars.Vertical;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            grid.DefaultCellStyle.SelectionBackColor = GridSelection;
            grid.DefaultCellStyle.SelectionForeColor = Navy;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.GridColor = GridDivider;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.RowTemplate.Height = 48;
            foreach (DataGridViewColumn column in grid.Columns) if (!string.IsNullOrWhiteSpace(column.HeaderText)) column.HeaderText = column.HeaderText.ToUpperInvariant();
        }

        private static DataTable CreateClientTable(IEnumerable<ClientOption> options)
        {
            var table = new DataTable();
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("FirstName", typeof(string));
            table.Columns.Add("MiddleName", typeof(string));
            table.Columns.Add("LastName", typeof(string));
            table.Columns.Add("CompanyName", typeof(string));
            table.Columns.Add("EmailAddress", typeof(string));
            table.Columns.Add("IsActive", typeof(bool));
            table.Columns.Add("DisplayName", typeof(string));
            foreach (var item in options) table.Rows.Add(item.ClientId, item.FirstName ?? string.Empty, item.MiddleName ?? string.Empty, item.LastName ?? string.Empty, item.CompanyName ?? string.Empty, item.EmailAddress ?? string.Empty, item.IsActive, item.DisplayName ?? string.Empty);
            return table;
        }

        private static DataTable CreateMaterialTable(IEnumerable<MaterialOption> options)
        {
            var table = new DataTable();
            table.Columns.Add("MaterialId", typeof(int));
            table.Columns.Add("MaterialCode", typeof(string));
            table.Columns.Add("MaterialName", typeof(string));
            table.Columns.Add("Category", typeof(string));
            table.Columns.Add("UnitOfMeasure", typeof(string));
            table.Columns.Add("UnitCost", typeof(decimal));
            table.Columns.Add("QuantityOnHand", typeof(decimal));
            table.Columns.Add("ReorderLevel", typeof(decimal));
            foreach (var item in options) table.Rows.Add(item.MaterialId, item.MaterialCode ?? string.Empty, item.MaterialName ?? string.Empty, item.Category ?? string.Empty, item.UnitOfMeasure ?? string.Empty, item.UnitCost, item.QuantityOnHand, item.ReorderLevel);
            return table;
        }

        private static DataTable CreateServiceTable(IEnumerable<ServiceOption> options)
        {
            var table = new DataTable();
            table.Columns.Add("ServiceId", typeof(int));
            table.Columns.Add("ServiceName", typeof(string));
            table.Columns.Add("Category", typeof(string));
            table.Columns.Add("UnitOfMeasure", typeof(string));
            table.Columns.Add("SellingPrice", typeof(decimal));
            table.Columns.Add("MaterialCost", typeof(decimal));
            foreach (var item in options) table.Rows.Add(item.ServiceId, item.ServiceName ?? string.Empty, item.Category ?? string.Empty, item.UnitOfMeasure ?? string.Empty, item.SellingPrice, item.MaterialCost);
            return table;
        }

        private static DataTable ToOrderTable(IEnumerable<PrintOrder> orders)
        {
            var table = new DataTable();
            table.Columns.Add("PrintOrderId", typeof(int));
            table.Columns.Add("TicketNumber", typeof(string));
            table.Columns.Add("ClientId", typeof(int));
            table.Columns.Add("BranchId", typeof(int));
            table.Columns.Add("MaterialId", typeof(int));
            table.Columns.Add("ClientName", typeof(string));
            table.Columns.Add("ClientEmail", typeof(string));
            table.Columns.Add("ProductCategory", typeof(string));
            table.Columns.Add("MaterialType", typeof(string));
            table.Columns.Add("MaterialName", typeof(string));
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
            table.Columns.Add("ProductionStatus", typeof(string));
            table.Columns.Add("IsReleased", typeof(bool));
            foreach (var order in orders)
            {
                var row = table.NewRow();
                row["PrintOrderId"] = order.PrintOrderId;
                row["TicketNumber"] = order.TicketNumber ?? string.Empty;
                row["ClientId"] = order.ClientId;
                row["BranchId"] = order.BranchId;
                row["MaterialId"] = order.MaterialId;
                row["ClientName"] = order.ClientName ?? string.Empty;
                row["ClientEmail"] = order.ClientEmail ?? string.Empty;
                row["ProductCategory"] = order.ProductCategory ?? string.Empty;
                row["MaterialType"] = order.MaterialType ?? string.Empty;
                row["MaterialName"] = order.MaterialName ?? string.Empty;
                row["WidthInches"] = order.WidthInches;
                row["HeightInches"] = order.HeightInches;
                row["Quantity"] = order.Quantity;
                row["ArtworkNotes"] = order.ArtworkNotes ?? string.Empty;
                row["Status"] = order.Status ?? string.Empty;
                row["Subtotal"] = order.Subtotal;
                row["DiscountAmount"] = order.DiscountAmount;
                row["TotalAmount"] = order.TotalAmount;
                row["PaymentStatus"] = order.PaymentStatus ?? string.Empty;
                row["DueDate"] = order.DueDate.HasValue ? (object)order.DueDate.Value : DBNull.Value;
                row["CreatedAt"] = order.CreatedAt.HasValue ? (object)order.CreatedAt.Value : DBNull.Value;
                row["ProductionStatus"] = order.ProductionStatus ?? string.Empty;
                row["IsReleased"] = order.IsReleased;
                table.Rows.Add(row);
            }
            return table;
        }

        private T ApiGet<T>(string path) { return DeserializeApiResponse<T>(ApiRequest("GET", path, null)); }
        private T ApiPost<T>(string path, object payload) { return DeserializeApiResponse<T>(ApiRequest("POST", path, payload)); }
        private T ApiPut<T>(string path, object payload) { return DeserializeApiResponse<T>(ApiRequest("PUT", path, payload)); }

        private string ApiRequest(string method, string path, object payload)
        {
            var baseUri = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, path.TrimStart('/')));
            request.Method = method;
            request.Accept = "application/json";
            request.ContentType = "application/json; charset=utf-8";
            request.Headers["X-Company-Id"] = companyId.ToString(CultureInfo.InvariantCulture);
            request.Headers["X-Staff-User-Id"] = GetUserInt("StaffUserId").ToString(CultureInfo.InvariantCulture);
            request.Timeout = 20000;
            request.ReadWriteTimeout = 20000;
            if (payload != null)
            {
                var json = Json.Serialize(payload);
                var bytes = Encoding.UTF8.GetBytes(json);
                request.ContentLength = bytes.Length;
                using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) return reader.ReadToEnd();
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null) throw new InvalidOperationException("The PrintCraft API request failed: " + exception.Message, exception);
                using (response)
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                {
                    var detail = reader.ReadToEnd();
                    var message = ExtractApiError(detail);
                    throw new InvalidOperationException("PrintCraft API returned HTTP " + (int)response.StatusCode + " " + response.StatusDescription + (string.IsNullOrWhiteSpace(message) ? string.Empty : ": " + message), exception);
                }
            }
        }

        private static string ExtractApiError(string content)
        {
            if (string.IsNullOrWhiteSpace(content)) return string.Empty;
            try
            {
                var values = Json.Deserialize<Dictionary<string, object>>(content);
                if (values != null)
                {
                    object value;
                    if (values.TryGetValue("error", out value) && value != null) return Convert.ToString(value);
                    if (values.TryGetValue("detail", out value) && value != null) return Convert.ToString(value);
                    if (values.TryGetValue("message", out value) && value != null) return Convert.ToString(value);
                    if (values.TryGetValue("title", out value) && value != null) return Convert.ToString(value);
                }
            }
            catch { }
            return content;
        }

        private static T DeserializeApiResponse<T>(string content)
        {
            try { return Json.Deserialize<T>(content); }
            catch (Exception exception) { throw new InvalidOperationException("The PrintCraft API returned an unreadable response.", exception); }
        }

        private static int GetCompanyId(DataRow row)
        {
            var value = RowText(row, "CompanyId");
            if (string.IsNullOrWhiteSpace(value)) value = RowText(row, "CompanyID");
            int companyId;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out companyId) && companyId > 0 ? companyId : 1;
        }

        private int GetUserInt(string column)
        {
            int value;
            return int.TryParse(GetUserValue(column), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        private string GetUserValue(string column) { return RowText(currentUser, column); }
        private static string RowText(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? string.Empty : Convert.ToString(row[column], CultureInfo.CurrentCulture); }
        private static string TextValue(DataRow row, string column) { return RowText(row, column); }
        private static int IntValue(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0 : Convert.ToInt32(row[column], CultureInfo.InvariantCulture); }
        private static decimal DecimalValue(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0m : Convert.ToDecimal(row[column], CultureInfo.InvariantCulture); }
        private static string ComboText(ComboBox combo) { return combo == null || combo.SelectedItem == null ? string.Empty : combo.Text; }
        private static int ComboInt(ComboBox combo) { return combo == null || combo.SelectedValue == null || combo.SelectedValue is DataRowView ? 0 : Convert.ToInt32(combo.SelectedValue, CultureInfo.InvariantCulture); }
        private static string Php(decimal amount) { return "PHP " + amount.ToString("N2", CultureInfo.CurrentCulture); }
        private static Color SafeColor(string value, Color fallback) { try { return string.IsNullOrWhiteSpace(value) ? fallback : ColorTranslator.FromHtml(value); } catch { return fallback; } }

        private static string NormalizeOrderStatus(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Queued";
            if (string.Equals(value, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "PrePress", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "OnHoldFileIssue", StringComparison.OrdinalIgnoreCase)) return "Queued";
            if (string.Equals(value, "In Production", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Printing", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Pre-Press", StringComparison.OrdinalIgnoreCase)) return "Printing";
            if (IsReadyForPickup(value) || string.Equals(value, "Completed", StringComparison.OrdinalIgnoreCase)) return "Complete";
            return value;
        }

        private static bool IsReadyForPickup(string value) { return string.Equals(value, "Ready for Pickup", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "ReadyForPickup", StringComparison.OrdinalIgnoreCase); }
        private static bool IsOrderArchived(DataRow row) { return row != null && row.Table != null && row.Table.Columns.Contains("Status") && TextValue(row, "Status").StartsWith("Archived|", StringComparison.OrdinalIgnoreCase); }
        private static string OrderStatusValue(DataRow row)
        {
            var status = TextValue(row, "Status");
            return status.StartsWith("Archived|", StringComparison.OrdinalIgnoreCase) ? status.Substring("Archived|".Length) : status;
        }

        private static string ToEditorStatus(string status)
        {
            if (string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "PrePress", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "OnHoldFileIssue", StringComparison.OrdinalIgnoreCase)) return "Pending";
            if (string.Equals(status, "Printing", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pre-Press", StringComparison.OrdinalIgnoreCase)) return "In Production";
            if (string.Equals(status, "ReadyForPickup", StringComparison.OrdinalIgnoreCase)) return "Ready for Pickup";
            if (string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase)) return "Completed";
            if (string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Printing", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "In Production", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Ready for Pickup", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase)) return status;
            return "Pending";
        }

        private static void WarnSelectRow() { MessageBox.Show("Select a print order first.", "Print order required", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        private static void ShowApiError(IWin32Window owner, string message, Exception exception) { MessageBox.Show(owner, message + " " + exception.Message, "PrintCraft API error", MessageBoxButtons.OK, MessageBoxIcon.Error); }

        private static void SetPlaceholder(TextBox box, string text) { SendMessage(box.Handle, EmSetCueBanner, new IntPtr(1), text); }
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

        private static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", primary ? 9.5F : 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : Color.FromArgb(203, 213, 225);
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            return button;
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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (queueTimer != null) queueTimer.Dispose();
            if (previewTimer != null) previewTimer.Dispose();
            base.OnFormClosed(e);
        }

        public sealed class CatalogResponse { public List<ClientOption> Clients { get; set; } public List<MaterialOption> Materials { get; set; } public List<ServiceOption> Services { get; set; } public List<string> Categories { get; set; } }
        public sealed class ClientOption { public int ClientId { get; set; } public string FirstName { get; set; } public string MiddleName { get; set; } public string LastName { get; set; } public string CompanyName { get; set; } public string EmailAddress { get; set; } public bool IsActive { get; set; } public string DisplayName { get; set; } }
        public sealed class MaterialOption { public int MaterialId { get; set; } public string MaterialCode { get; set; } public string MaterialName { get; set; } public string Category { get; set; } public string UnitOfMeasure { get; set; } public decimal UnitCost { get; set; } public decimal QuantityOnHand { get; set; } public decimal ReorderLevel { get; set; } }
        public sealed class ServiceOption { public int ServiceId { get; set; } public string ServiceName { get; set; } public string Category { get; set; } public string UnitOfMeasure { get; set; } public decimal SellingPrice { get; set; } public decimal MaterialCost { get; set; } }
        public sealed class QueueResponse { public List<PrintOrder> Orders { get; set; } public QueueCounts Counts { get; set; } public string ShowingText { get; set; } }
        public sealed class QueueCounts { public int AllCount { get; set; } public int QueuedCount { get; set; } public int PrintingCount { get; set; } public int CompleteCount { get; set; } public int ReadyCount { get; set; } public int ArchivedCount { get; set; } public int DueTodayCount { get; set; } }
        public sealed class PrintOrder { public int PrintOrderId { get; set; } public string TicketNumber { get; set; } public int ClientId { get; set; } public int BranchId { get; set; } public int MaterialId { get; set; } public string ClientName { get; set; } public string ClientEmail { get; set; } public string ProductCategory { get; set; } public string MaterialType { get; set; } public string MaterialName { get; set; } public decimal WidthInches { get; set; } public decimal HeightInches { get; set; } public int Quantity { get; set; } public string ArtworkNotes { get; set; } public string Status { get; set; } public decimal Subtotal { get; set; } public decimal DiscountAmount { get; set; } public decimal TotalAmount { get; set; } public string PaymentStatus { get; set; } public DateTime? DueDate { get; set; } public DateTime? CreatedAt { get; set; } public string ProductionStatus { get; set; } public bool IsReleased { get; set; } }
        public sealed class PricePreview { public decimal Subtotal { get; set; } public decimal Total { get; set; } public string AvailabilityText { get; set; } public string AvailabilityForeColor { get; set; } public string AvailabilityBackColor { get; set; } public bool OutOfStock { get; set; } }
        public sealed class SaveOrderRequest { public int ClientId { get; set; } public int ServiceId { get; set; } public int MaterialId { get; set; } public decimal Width { get; set; } public decimal Height { get; set; } public int Quantity { get; set; } public string ArtworkNotes { get; set; } public string Status { get; set; } public decimal Discount { get; set; } public string DueDate { get; set; } public int StaffUserId { get; set; } }
        public sealed class ArchiveRequest { public bool Archived { get; set; } public int StaffUserId { get; set; } }
        public sealed class StaffRequest { public int StaffUserId { get; set; } }
        public sealed class MutationResponse { public bool Success { get; set; } public int OrderId { get; set; } public string TicketNumber { get; set; } public bool Archived { get; set; } }
        public sealed class NotificationResponse { public bool Delivered { get; set; } public string DeliveryStatus { get; set; } public string Message { get; set; } }
    }

    public sealed class FrontDeskPrintOrdersForm : PrintOrdersForm
    {
        public FrontDeskPrintOrdersForm(DataRow user, LoginForm loginForm) : base(user, loginForm) { }
    }
}
