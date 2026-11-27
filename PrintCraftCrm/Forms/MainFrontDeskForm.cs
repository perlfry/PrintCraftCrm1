using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms
{
    public class MainFrontDeskForm : Form
    {
        private readonly FrontDeskRepository repository;
        private readonly string staffName;
        private Panel contentPanel;
        private Label pageTitle;
        private Label connectionBadge;
        private DataGridView grid;
        private TextBox searchBox;
        private Button activeNavButton;
        private int selectedId;

        private TextBox clientFullName, clientCompany, clientPhone, clientEmail;
        private NumericUpDown clientPoints;
        private ComboBox enquiryClient, enquiryCategory, enquiryStatus;
        private TextBox enquirySpecifications;
        private NumericUpDown enquiryCost;
        private DateTimePicker enquiryFollowUp;
        private ComboBox orderClient, orderCategory, orderStatus;
        private TextBox orderMaterial, orderArtwork;
        private NumericUpDown orderWidth, orderHeight, orderQuantity;
        private Label orderBasePrice;
        private ComboBox paymentOrder, paymentMethod;
        private TextBox paymentAmount, paymentReference;
        private Label paymentClient, paymentInvoice, paymentDiscount, paymentLoyalty, paymentNet, paymentChange, paymentBalance;
        private ComboBox feedbackClient, feedbackType, feedbackStatus;
        private TextBox feedbackTicket, feedbackMessage;

        public MainFrontDeskForm(string loggedInStaffName)
        {
            staffName = loggedInStaffName;
            repository = new FrontDeskRepository();
            AutoScaleMode = AutoScaleMode.Font;
            BuildShell();
            ShowDashboard();
        }

        private void BuildShell()
        {
            Text = "PrintCraft CRM - Front Desk";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1100, 700);
            BackColor = Color.FromArgb(244, 247, 251);
            Font = new Font("Segoe UI", 9F);

            var sidebarPanel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.FromArgb(12, 16, 25) };
            var logoMark = new Panel { Location = new Point(20, 15), Size = new Size(31, 31), BackColor = Color.White };
            logoMark.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var blue = new Pen(Color.FromArgb(38, 91, 178), 4F))
                using (var orange = new Pen(Color.FromArgb(255, 104, 35), 4F))
                {
                    e.Graphics.DrawLine(blue, 8, 7, 22, 7); e.Graphics.DrawLine(blue, 8, 7, 8, 24); e.Graphics.DrawLine(blue, 8, 24, 22, 24); e.Graphics.DrawLine(orange, 22, 7, 22, 16); e.Graphics.DrawLine(orange, 22, 16, 13, 16); e.Graphics.DrawLine(orange, 13, 16, 22, 24);
                }
            };
            sidebarPanel.Controls.Add(logoMark);
            var brand = new Label { Text = "PrintCraft", ForeColor = Color.White, Font = new Font("Segoe UI", 15F, FontStyle.Bold), Location = new Point(59, 16), AutoSize = true };
            sidebarPanel.Controls.Add(brand);
            var brandSubTitle = new Label { Text = "Customer Relationship Management", ForeColor = Color.FromArgb(157, 165, 181), Font = new Font("Segoe UI", 6.5F), Location = new Point(60, 39), AutoSize = true };
            sidebarPanel.Controls.Add(brandSubTitle);
            var role = new Label { Text = "WORKSPACE", ForeColor = Color.FromArgb(121, 132, 151), Location = new Point(22, 78), AutoSize = true, Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
            sidebarPanel.Controls.Add(role);
            var nav = new FlowLayoutPanel { Location = new Point(12, 98), Width = 206, Height = 500, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
            sidebarPanel.Controls.Add(nav);
            AddNavButton(nav, "Dashboard", delegate { ShowDashboard(); });
            AddNavButton(nav, "Manage Clients", delegate { ShowClients(); });
            AddNavButton(nav, "Log Enquiries", delegate { ShowEnquiries(); });
            AddNavButton(nav, "Create Print Order", delegate { ShowOrders(); });
            AddNavButton(nav, "Payments & Invoices", delegate { ShowPayments(); });
            AddNavButton(nav, "Feedback & Complaints", delegate { ShowFeedback(); });

            var topHeaderPanel = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Color.FromArgb(11, 20, 40), Padding = new Padding(18, 12, 18, 10) };
            pageTitle = new Label { Text = "Dashboard", AutoSize = false, Width = 1, Height = 1, Visible = false };
            topHeaderPanel.Controls.Add(pageTitle);
            var branch = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy").ToUpper() + "   |   PrintCraft - Main branch", AutoSize = true, ForeColor = Color.FromArgb(185, 194, 210), Location = new Point(385, 19), Font = new Font("Segoe UI", 7F) };
            topHeaderPanel.Controls.Add(branch);
            connectionBadge = new Label { Text = "●  Local DB Connected", AutoSize = true, ForeColor = Color.FromArgb(104, 221, 159), Location = new Point(18, 19), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            topHeaderPanel.Controls.Add(connectionBadge);
            var user = new Label { Text = "●  " + staffName, AutoSize = true, ForeColor = Color.White, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(760, 18), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            topHeaderPanel.Controls.Add(user);
            topHeaderPanel.Resize += delegate { user.Left = topHeaderPanel.ClientSize.Width - user.Width - 28; branch.Left = Math.Max(280, (topHeaderPanel.ClientSize.Width - branch.Width) / 2); };

            contentPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Margin = new Padding(0), Padding = new Padding(20), BackColor = Color.FromArgb(244, 247, 251) };
            var bodyLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0), BackColor = Color.FromArgb(244, 247, 251) };
            bodyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230F));
            bodyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            bodyLayout.Controls.Add(sidebarPanel, 0, 0);
            bodyLayout.Controls.Add(contentPanel, 1, 0);
            Controls.Add(bodyLayout);
            Controls.Add(topHeaderPanel);
        }

        private void AddNavButton(FlowLayoutPanel nav, string text, EventHandler handler)
        {
            var button = new Button { Text = "  " + text, Width = 206, Height = 44, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(12, 16, 25), ForeColor = Color.FromArgb(222, 227, 237), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0), Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 1, 0, 1) };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Click += delegate(object sender, EventArgs e) { SetActiveNavButton(button); handler(sender, e); };
            nav.Controls.Add(button);
            if (activeNavButton == null) SetActiveNavButton(button);
        }

        private void SetActiveNavButton(Button button)
        {
            if (activeNavButton != null)
            {
                activeNavButton.BackColor = Color.FromArgb(12, 16, 25);
                activeNavButton.FlatAppearance.BorderSize = 0;
            }
            activeNavButton = button;
            activeNavButton.BackColor = Color.FromArgb(30, 41, 59);
            activeNavButton.FlatAppearance.BorderSize = 1;
            activeNavButton.FlatAppearance.BorderColor = Color.FromArgb(249, 115, 22);
        }

        private void ClearPage(string title)
        {
            contentPanel.Controls.Clear();
            pageTitle.Text = title;
            searchBox = null;
            grid = null;
            selectedId = 0;
        }

        private Label Heading(string text, int top)
        {
            var label = new Label { Text = text, AutoSize = true, Location = new Point(0, top), Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            contentPanel.Controls.Add(label);
            return label;
        }

        private Button ActionButton(string text, int left, int top, EventHandler handler, bool primary)
        {
            var button = new Button { Text = text, Location = new Point(left, top), Width = 120, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Color.FromArgb(38, 91, 178) : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(55, 65, 85), Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            button.FlatAppearance.BorderColor = Color.FromArgb(210, 216, 226);
            button.Click += handler;
            contentPanel.Controls.Add(button);
            return button;
        }

        private TextBox Search(int top, EventHandler changed)
        {
            var box = new TextBox { Location = new Point(0, top), Width = 340, Height = 32, Font = new Font("Segoe UI", 10F) };
            box.TextChanged += changed;
            contentPanel.Controls.Add(box);
            return box;
        }

        private DataGridView CreateGrid(int top, int height)
        {
            var result = new DataGridView { Location = new Point(0, top), Width = Math.Max(700, contentPanel.ClientSize.Width), Height = height, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, RowTemplate = { Height = 34 } };
            StyleGrid(result);
            result.SelectionChanged += Grid_SelectionChanged;
            contentPanel.Controls.Add(result);
            return result;
        }

        private void SetGrid(DataTable table)
        {
            if (grid != null)
            {
                grid.DataSource = table;
                if (grid.Columns["ClientId"] != null) grid.Columns["ClientId"].Visible = false;
                if (grid.Columns["PrintOrderId"] != null) grid.Columns["PrintOrderId"].Visible = false;
                if (grid.Columns["EnquiryId"] != null) grid.Columns["EnquiryId"].Visible = false;
                if (grid.Columns["FeedbackId"] != null) grid.Columns["FeedbackId"].Visible = false;
                if (grid.Columns["PaymentId"] != null) grid.Columns["PaymentId"].Visible = false;
                FormatGridColumns(grid);
                ConfigureCrudColumns(grid);
            }
        }

        private static void StyleGrid(DataGridView table)
        {
            table.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 58, 138);
            table.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            table.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            table.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            table.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            table.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            table.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
            table.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            table.GridColor = Color.FromArgb(226, 232, 240);
            foreach (DataGridViewColumn column in table.Columns)
            {
                column.MinimumWidth = 100;
            }
        }

        private static void ConfigureCrudColumns(DataGridView table)
        {
            table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
            DataGridViewColumn lastVisible = null;
            foreach (DataGridViewColumn column in table.Columns)
            {
                if (column.Visible) lastVisible = column;
            }
            if (lastVisible != null)
            {
                lastVisible.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
        }

        private static void FormatGridColumns(DataGridView table)
        {
            foreach (DataGridViewColumn column in table.Columns)
            {
                if (column.Name.IndexOf("Amount", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.IndexOf("Cost", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.IndexOf("Price", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.IndexOf("Revenue", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    column.DefaultCellStyle.Format = "N2";
                }
                if (column.Name.IndexOf("Date", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.EndsWith("At", StringComparison.OrdinalIgnoreCase))
                {
                    column.DefaultCellStyle.Format = "MMM dd, yyyy";
                }
            }
        }

        private static void ConfigureDashboardColumns(DataGridView table)
        {
            foreach (DataGridViewColumn column in table.Columns)
            {
                column.MinimumWidth = 100;
                if (column.Name == "ClientName") column.FillWeight = 125F;
                if (column.Name == "Message") column.FillWeight = 180F;
                if (column.Name == "ProductCategory" || column.Name == "TicketNumber") column.FillWeight = 115F;
                if (column.Name == "EstimatedCost")
                {
                    column.FillWeight = 110F;
                    column.DefaultCellStyle.Format = "₱#,##0.00";
                }
                if (column.Name == "FollowUpDate")
                {
                    column.FillWeight = 105F;
                    column.DefaultCellStyle.Format = "MMM dd";
                }
            }
        }

        private void Grid_SelectionChanged(object sender, EventArgs e)
        {
            if (grid == null || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].DataBoundItem == null) return;
            var row = ((DataRowView)grid.SelectedRows[0].DataBoundItem).Row;
            if (row.Table.Columns.Contains("ClientId") && pageTitle.Text == "Manage Clients") selectedId = Convert.ToInt32(row["ClientId"]);
            if (row.Table.Columns.Contains("EnquiryId")) selectedId = Convert.ToInt32(row["EnquiryId"]);
            if (row.Table.Columns.Contains("PrintOrderId")) selectedId = Convert.ToInt32(row["PrintOrderId"]);
            if (row.Table.Columns.Contains("PaymentId")) selectedId = Convert.ToInt32(row["PaymentId"]);
            if (row.Table.Columns.Contains("FeedbackId")) selectedId = Convert.ToInt32(row["FeedbackId"]);
            FillSelectedRow(row);
        }

        private void FillSelectedRow(DataRow row)
        {
            if (pageTitle.Text == "Manage Clients")
            {
                clientFullName.Text = TextValue(row, "FullName"); clientCompany.Text = TextValue(row, "CompanyName"); clientPhone.Text = TextValue(row, "Phone"); clientEmail.Text = TextValue(row, "Email"); clientPoints.Value = DecimalValue(row, "LoyaltyPoints");
            }
            else if (pageTitle.Text == "Log Enquiries")
            {
                SelectValue(enquiryClient, IntValue(row, "ClientId")); SelectValue(enquiryCategory, TextValue(row, "ProductCategory")); enquirySpecifications.Text = TextValue(row, "Specifications"); enquiryCost.Value = DecimalValue(row, "EstimatedCost"); SelectValue(enquiryStatus, TextValue(row, "Status")); if (!row.IsNull("FollowUpDate")) enquiryFollowUp.Value = Convert.ToDateTime(row["FollowUpDate"]);
            }
            else if (pageTitle.Text == "Create Print Order")
            {
                SelectValue(orderClient, IntValue(row, "ClientId")); SelectValue(orderCategory, TextValue(row, "ProductCategory")); orderMaterial.Text = TextValue(row, "MaterialType"); orderWidth.Value = DecimalValue(row, "WidthInches"); orderHeight.Value = DecimalValue(row, "HeightInches"); orderQuantity.Value = DecimalValue(row, "Quantity"); orderArtwork.Text = TextValue(row, "ArtworkNotes"); SelectValue(orderStatus, TextValue(row, "Status")); UpdateOrderPrice();
            }
            else if (pageTitle.Text == "Payments & Invoices")
            {
                SelectValue(paymentOrder, TextValue(row, "TicketNumber")); paymentAmount.Text = DecimalValue(row, "AmountPaid").ToString("0.00"); paymentReference.Text = TextValue(row, "ReferenceNo"); SelectValue(paymentMethod, TextValue(row, "PaymentMethod")); UpdatePaymentSummary();
            }
            else if (pageTitle.Text == "Feedback & Complaints")
            {
                SelectValue(feedbackClient, IntValue(row, "ClientId")); feedbackTicket.Text = TextValue(row, "TicketNumber"); SelectValue(feedbackType, TextValue(row, "Type")); feedbackMessage.Text = TextValue(row, "Message"); SelectValue(feedbackStatus, TextValue(row, "ResolutionStatus"));
            }
        }

        private void ShowDashboard()
        {
            ClearPage("Dashboard");
            var title = new Label { Text = "Front Desk Dashboard", AutoSize = true, Location = new Point(0, 18), Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            var subtitle = new Label { Text = "A clear view of customer requests, print jobs, and follow-ups.", AutoSize = true, Location = new Point(1, 48), Font = new Font("Segoe UI", 10F), ForeColor = Color.FromArgb(100, 116, 139) };
            contentPanel.Controls.Add(title);
            contentPanel.Controls.Add(subtitle);
            var cards = new TableLayoutPanel { Location = new Point(0, 82), Width = Math.Max(760, contentPanel.ClientSize.Width), Height = 105, ColumnCount = 4, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            for (var cardColumn = 0; cardColumn < 4; cardColumn++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            contentPanel.Controls.Add(cards);
            AddCard(cards, "Total Transactions", repository.TotalOrders().ToString("N0"), "Records", Color.FromArgb(38, 91, 178));
            AddCard(cards, "Open Enquiries", repository.PendingEnquiries().ToString("N0"), "Quotes", Color.FromArgb(255, 104, 35));
            AddCard(cards, "Print Orders", repository.TotalOrders().ToString("N0"), "Active Jobs", Color.FromArgb(38, 91, 178));
            AddCard(cards, "Feedback & Complaints", repository.OpenComplaints().ToString("N0"), "Cases", Color.FromArgb(255, 104, 35));

            var dashboardWidth = Math.Max(760, contentPanel.ClientSize.Width);
            var panelWidth = (dashboardWidth - 12) / 2;
            var enquiriesPanel = DashboardPanel("Customer Enquiries & Follow-Ups", "Recent quotes and requests awaiting a reply", 0, 205, panelWidth, 330);
            var feedbackPanel = DashboardPanel("Recent Feedback & Complaints", "Customer cases and service recovery", panelWidth + 12, 205, panelWidth, 330);
            CreateDashboardGrid(enquiriesPanel, repository.GetAllEnquiries(), new[] { "ClientName", "ProductCategory", "EstimatedCost", "Status", "FollowUpDate" });
            CreateDashboardGrid(feedbackPanel, repository.GetAllFeedback(), new[] { "ClientName", "TicketNumber", "Type", "Message", "ResolutionStatus" });

            var footer = new Panel { Location = new Point(0, 550), Width = dashboardWidth, Height = 72, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = Color.White, Padding = new Padding(18) };
            contentPanel.Controls.Add(footer);
            footer.Controls.Add(new Label { Text = "Keep every customer in the loop", AutoSize = true, Location = new Point(18, 12), Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) });
            footer.Controls.Add(new Label { Text = "Use the send icon beside a request or case to notify the customer with an update.", AutoSize = true, Location = new Point(18, 39), Font = new Font("Segoe UI", 10F), ForeColor = Color.FromArgb(100, 116, 139) });
            var notify = new Button { Text = "➤  Send Notification", Width = 180, Height = 40, Location = new Point(Math.Max(500, dashboardWidth - 200), 16), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.FromArgb(31, 65, 145), Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            notify.FlatAppearance.BorderColor = Color.FromArgb(220, 226, 236);
            notify.Click += delegate { MessageBox.Show("Notification workflow is ready for customer updates.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            footer.Controls.Add(notify);
        }

        private Panel DashboardPanel(string title, string subtitle, int left, int top, int width, int height)
        {
            var panel = new Panel { Location = new Point(left, top), Width = width, Height = height, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = Color.White, Padding = new Padding(12) };
            contentPanel.Controls.Add(panel);
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(16, 12), Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) });
            panel.Controls.Add(new Label { Text = subtitle, AutoSize = true, Location = new Point(16, 38), Font = new Font("Segoe UI", 9F), ForeColor = Color.FromArgb(100, 116, 139) });
            return panel;
        }

        private void CreateDashboardGrid(Panel parent, DataTable data, string[] visibleColumns)
        {
            var table = new DataGridView { Location = new Point(0, 72), Width = parent.Width, Height = parent.Height - 72, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, DataSource = data, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, BorderStyle = BorderStyle.None, BackgroundColor = Color.White, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, RowTemplate = { Height = 34 } };
            StyleGrid(table);
            foreach (DataGridViewColumn column in table.Columns)
            {
                column.Visible = false;
                foreach (var visible in visibleColumns) if (column.Name == visible) column.Visible = true;
            }
            FormatGridColumns(table);
            ConfigureDashboardColumns(table);
            parent.Controls.Add(table);
        }

        private void AddCard(Control panel, string title, string value, string suffix, Color accent)
        {
            var card = new Panel { Dock = DockStyle.Fill, Height = 105, BackColor = Color.White, Margin = new Padding(0, 0, 16, 0), Padding = new Padding(16) };
            var accentBar = new Panel { Dock = DockStyle.Top, Height = 2, BackColor = accent };
            card.Controls.Add(accentBar);
            card.Controls.Add(new Label { Text = title, AutoSize = true, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(16, 23) });
            card.Controls.Add(new Label { Text = value, AutoSize = true, ForeColor = Color.FromArgb(30, 58, 138), Font = new Font("Segoe UI", 24F, FontStyle.Bold), Location = new Point(16, 50) });
            card.Controls.Add(new Label { Text = suffix, AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 9.5F), Location = new Point(105, 68) });
            panel.Controls.Add(card);
        }

        private void ShowClients()
        {
            ClearPage("Manage Clients");
            Heading("Client Directory", 28);
            searchBox = Search(62, delegate { SetGrid(repository.SearchClients(searchBox.Text)); });
            searchBox.Tag = "Search clients...";
            ActionButton("Add", 330, 60, delegate { AddClient(); }, true); ActionButton("Update", 430, 60, delegate { UpdateClient(); }, false); ActionButton("Delete", 530, 60, delegate { DeleteClient(); }, false); ActionButton("Clear", 630, 60, delegate { ClearEditors(); }, false);
            var editor = EditorPanel(105, 115);
            clientFullName = AddText(editor, "Full Name", 10, 10, 180); clientCompany = AddText(editor, "Company Name", 205, 10, 180); clientPhone = AddText(editor, "Phone", 400, 10, 150); clientEmail = AddText(editor, "Email", 565, 10, 180); clientPoints = AddNumber(editor, "Loyalty Points", 760, 10, 100, 100000);
            grid = CreateGrid(235, 410); SetGrid(repository.GetAllClients());
        }

        private void ShowEnquiries()
        {
            ClearPage("Log Enquiries"); Heading("Enquiry Follow-up", 28); searchBox = Search(62, delegate { SetGrid(repository.SearchEnquiries(searchBox.Text)); }); ActionButton("Add", 330, 60, delegate { AddEnquiry(); }, true); ActionButton("Update", 430, 60, delegate { UpdateEnquiry(); }, false); ActionButton("Delete", 530, 60, delegate { DeleteEnquiry(); }, false); ActionButton("Clear", 630, 60, delegate { ClearEditors(); }, false);
            var editor = EditorPanel(105, 115); enquiryClient = AddClientCombo(editor, "Client", 10, 10, 180); enquiryCategory = AddCombo(editor, "Category", 205, 10, 150, "T-Shirt", "Tarpaulin", "Banner"); enquirySpecifications = AddText(editor, "Specifications", 370, 10, 210); enquiryCost = AddNumber(editor, "Estimated Cost", 595, 10, 120, 10000000); enquiryStatus = AddCombo(editor, "Status", 730, 10, 120, "Open", "FollowedUp", "Converted"); enquiryFollowUp = AddDate(editor, "Follow-up Date", 10, 62, 180);
            grid = CreateGrid(235, 410); SetGrid(repository.GetAllEnquiries());
        }

        private void ShowOrders()
        {
            ClearPage("Create Print Order"); Heading("Print Order & Specifications", 28); searchBox = Search(62, delegate { SetGrid(repository.SearchOrders(searchBox.Text)); }); ActionButton("Add", 330, 60, delegate { AddOrder(); }, true); ActionButton("Update", 430, 60, delegate { UpdateOrder(); }, false); ActionButton("Delete", 530, 60, delegate { DeleteOrder(); }, false); ActionButton("Clear", 630, 60, delegate { ClearEditors(); }, false);
            var editor = EditorPanel(105, 155); orderClient = AddClientCombo(editor, "Client", 10, 10, 170); orderCategory = AddCombo(editor, "Category", 195, 10, 130, "T-Shirt", "Tarpaulin", "Banner"); orderCategory.SelectedIndexChanged += delegate { UpdateOrderPrice(); }; orderMaterial = AddText(editor, "Material Type", 340, 10, 150); orderWidth = AddNumber(editor, "Width (in)", 505, 10, 90, 10000); orderHeight = AddNumber(editor, "Height (in)", 605, 10, 90, 10000); orderQuantity = AddNumber(editor, "Quantity", 705, 10, 80, 10000); orderStatus = AddCombo(editor, "Status", 795, 10, 150, "Queued", "PrePress", "OnHoldFileIssue", "Printing", "ReadyForPickup", "Completed"); orderArtwork = AddText(editor, "Artwork Notes", 10, 65, 300); orderBasePrice = new Label { Text = "Base Price: ₱0.00", AutoSize = true, Location = new Point(330, 82), ForeColor = Color.FromArgb(35, 145, 88), Font = new Font("Segoe UI", 10F, FontStyle.Bold) }; editor.Controls.Add(orderBasePrice); orderWidth.ValueChanged += delegate { UpdateOrderPrice(); }; orderHeight.ValueChanged += delegate { UpdateOrderPrice(); }; orderQuantity.ValueChanged += delegate { UpdateOrderPrice(); };
            grid = CreateGrid(275, 370); SetGrid(repository.GetAllOrders()); UpdateOrderPrice();
        }

        private void ShowPayments()
        {
            ClearPage("Payments & Invoices"); Heading("Calculate Invoice & Payments", 28); searchBox = Search(62, delegate { SetGrid(repository.SearchPayments(searchBox.Text)); }); ActionButton("Record Payment", 330, 60, delegate { AddPayment(); }, true); ActionButton("Update", 445, 60, delegate { UpdatePayment(); }, false); ActionButton("Delete", 545, 60, delegate { DeletePayment(); }, false); ActionButton("Clear", 645, 60, delegate { ClearEditors(); }, false);
            var editor = EditorPanel(105, 180); paymentOrder = AddOrderCombo(editor, "Order / Ticket", 10, 10, 220); paymentOrder.SelectedIndexChanged += delegate { FillPaymentOrder(); }; paymentClient = AddValueLabel(editor, "Client", 245, 10, 190); paymentInvoice = AddValueLabel(editor, "Invoice Total", 450, 10, 120); paymentDiscount = AddValueLabel(editor, "Promo Discount", 585, 10, 120); paymentLoyalty = AddValueLabel(editor, "Loyalty Deduction", 720, 10, 125); paymentNet = AddValueLabel(editor, "Net Invoice", 10, 62, 180); paymentAmount = AddText(editor, "Amount Tendered", 215, 62, 140); paymentAmount.TextChanged += delegate { UpdatePaymentSummary(); }; paymentMethod = AddCombo(editor, "Payment Method", 370, 62, 150, "Cash", "GCash", "BankTransfer", "B2BCredit"); paymentReference = AddText(editor, "Reference No.", 535, 62, 180); paymentChange = AddValueLabel(editor, "Change Due (₱)", 10, 114, 180); paymentBalance = AddValueLabel(editor, "Remaining Balance (₱)", 215, 114, 180); grid = CreateGrid(300, 345); SetGrid(repository.GetAllPayments());
        }

        private void ShowFeedback()
        {
            ClearPage("Feedback & Complaints"); Heading("Feedback & Complaint Log", 28); searchBox = Search(62, delegate { SetGrid(repository.SearchFeedback(searchBox.Text)); }); ActionButton("Add", 330, 60, delegate { AddFeedback(); }, true); ActionButton("Update", 430, 60, delegate { UpdateFeedback(); }, false); ActionButton("Delete", 530, 60, delegate { DeleteFeedback(); }, false); ActionButton("Clear", 630, 60, delegate { ClearEditors(); }, false);
            var editor = EditorPanel(105, 150); feedbackClient = AddClientCombo(editor, "Client", 10, 10, 180); feedbackTicket = AddText(editor, "Ticket Number", 205, 10, 150); feedbackType = AddCombo(editor, "Type", 370, 10, 120, "Feedback", "Complaint"); feedbackStatus = AddCombo(editor, "Resolution", 505, 10, 130, "Open", "Resolved"); feedbackMessage = AddText(editor, "Message", 650, 10, 230); grid = CreateGrid(270, 375); SetGrid(repository.GetAllFeedback());
        }

        private Panel EditorPanel(int top, int height)
        {
            var panel = new Panel { Location = new Point(18, top), Width = Math.Max(900, contentPanel.ClientSize.Width - 55), Height = height, BackColor = Color.White, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            contentPanel.Controls.Add(panel); return panel;
        }

        private TextBox AddText(Control parent, string label, int left, int top, int width)
        {
            var caption = new Label { Text = label, AutoSize = true, Location = new Point(left, top), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(caption);
            var box = new TextBox { Location = new Point(left, top + 22), Width = width, Height = 32, Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(box); return box;
        }

        private NumericUpDown AddNumber(Control parent, string label, int left, int top, int width, decimal maximum)
        {
            var caption = new Label { Text = label, AutoSize = true, Location = new Point(left, top), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(caption);
            var box = new NumericUpDown { Location = new Point(left, top + 22), Width = width, Height = 32, Maximum = maximum, DecimalPlaces = 2, ThousandsSeparator = true, Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(box); return box;
        }

        private ComboBox AddCombo(Control parent, string label, int left, int top, int width, params string[] values)
        {
            var caption = new Label { Text = label, AutoSize = true, Location = new Point(left, top), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(caption);
            var box = new ComboBox { Location = new Point(left, top + 22), Width = width, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10F) }; box.Items.AddRange(values); if (box.Items.Count > 0) box.SelectedIndex = 0; parent.Controls.Add(box); return box;
        }

        private DateTimePicker AddDate(Control parent, string label, int left, int top, int width)
        {
            var caption = new Label { Text = label, AutoSize = true, Location = new Point(left, top), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(caption);
            var date = new DateTimePicker { Location = new Point(left, top + 22), Width = width, Height = 32, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(date); return date;
        }

        private ComboBox AddClientCombo(Control parent, string label, int left, int top, int width)
        {
            var combo = AddCombo(parent, label, left, top, width);
            var clients = repository.GetAllClients(); combo.DisplayMember = "FullName"; combo.ValueMember = "ClientId"; combo.DataSource = clients; return combo;
        }

        private ComboBox AddOrderCombo(Control parent, string label, int left, int top, int width)
        {
            var combo = AddCombo(parent, label, left, top, width);
            var orders = repository.GetAllOrders(); combo.DisplayMember = "TicketNumber"; combo.ValueMember = "PrintOrderId"; combo.DataSource = orders; return combo;
        }

        private Label AddValueLabel(Control parent, string label, int left, int top, int width)
        {
            var caption = new Label { Text = label, AutoSize = true, Location = new Point(left, top), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 10F) }; parent.Controls.Add(caption);
            var value = new Label { Text = "-", AutoSize = false, Width = width, Height = 32, Location = new Point(left, top + 22), Font = new Font("Segoe UI", 10F) }; value.BorderStyle = BorderStyle.FixedSingle; value.Padding = new Padding(8, 5, 5, 0); parent.Controls.Add(value); return value;
        }

        private void AddClient()
        {
            repository.AddClient(clientFullName.Text, clientCompany.Text, clientPhone.Text, clientEmail.Text, Convert.ToInt32(clientPoints.Value)); RefreshClients();
        }

        private void UpdateClient()
        {
            if (selectedId == 0) return; repository.UpdateClient(selectedId, clientFullName.Text, clientCompany.Text, clientPhone.Text, clientEmail.Text, Convert.ToInt32(clientPoints.Value)); RefreshClients();
        }

        private void DeleteClient()
        {
            if (selectedId == 0) return; if (MessageBox.Show("Delete this client?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { repository.DeleteClient(selectedId); RefreshClients(); }
        }

        private void RefreshClients() { SetGrid(string.IsNullOrWhiteSpace(searchBox.Text) ? repository.GetAllClients() : repository.SearchClients(searchBox.Text)); ClearEditors(); }

        private void AddEnquiry() { repository.AddEnquiry(ComboInt(enquiryClient), ComboText(enquiryCategory), enquirySpecifications.Text, enquiryCost.Value, ComboText(enquiryStatus), enquiryFollowUp.Value); RefreshEnquiries(); }
        private void UpdateEnquiry() { if (selectedId == 0) return; repository.UpdateEnquiry(selectedId, ComboInt(enquiryClient), ComboText(enquiryCategory), enquirySpecifications.Text, enquiryCost.Value, ComboText(enquiryStatus), enquiryFollowUp.Value); RefreshEnquiries(); }
        private void DeleteEnquiry() { if (selectedId == 0) return; repository.DeleteEnquiry(selectedId); RefreshEnquiries(); }
        private void RefreshEnquiries() { SetGrid(string.IsNullOrWhiteSpace(searchBox.Text) ? repository.GetAllEnquiries() : repository.SearchEnquiries(searchBox.Text)); ClearEditors(); }

        private void AddOrder() { var price = CalculateOrderPrice(); repository.AddPrintOrder(ComboInt(orderClient), ComboText(orderCategory), orderMaterial.Text, (double)orderWidth.Value, (double)orderHeight.Value, (int)orderQuantity.Value, orderArtwork.Text, ComboText(orderStatus), price, 0, price); RefreshOrders(); }
        private void UpdateOrder() { if (selectedId == 0) return; var price = CalculateOrderPrice(); repository.UpdatePrintOrder(selectedId, ComboInt(orderClient), ComboText(orderCategory), orderMaterial.Text, (double)orderWidth.Value, (double)orderHeight.Value, (int)orderQuantity.Value, orderArtwork.Text, ComboText(orderStatus), price, 0, price); RefreshOrders(); }
        private void DeleteOrder() { if (selectedId == 0) return; repository.DeletePrintOrder(selectedId); RefreshOrders(); }
        private void RefreshOrders() { SetGrid(string.IsNullOrWhiteSpace(searchBox.Text) ? repository.GetAllOrders() : repository.SearchOrders(searchBox.Text)); ClearEditors(); }

        private void AddPayment() { SavePayment(false); }
        private void UpdatePayment() { if (selectedId == 0) return; SavePayment(true); }
        private void SavePayment(bool update)
        {
            var order = SelectedOrder(); if (order.Rows.Count == 0) return; var amount = Money(paymentAmount.Text); var net = Money(paymentNet.Text); var change = Math.Max(0, amount - net); var balance = Math.Max(0, net - amount); var row = order.Rows[0]; if (update) repository.UpdatePayment(selectedId, Convert.ToInt32(row["PrintOrderId"]), row["TicketNumber"].ToString(), row["ClientName"].ToString(), net, Money(paymentDiscount.Text), Convert.ToInt32(Money(paymentLoyalty.Text)), amount, change, balance, ComboText(paymentMethod), paymentReference.Text, staffName); else repository.AddPayment(Convert.ToInt32(row["PrintOrderId"]), row["TicketNumber"].ToString(), row["ClientName"].ToString(), net, Money(paymentDiscount.Text), Convert.ToInt32(Money(paymentLoyalty.Text)), amount, change, balance, ComboText(paymentMethod), paymentReference.Text, staffName); RefreshPayments();
        }
        private void DeletePayment() { if (selectedId == 0 || paymentOrder.SelectedValue == null) return; var row = SelectedOrder(); if (row.Rows.Count > 0) repository.DeletePayment(selectedId, Convert.ToInt32(row.Rows[0]["PrintOrderId"])); RefreshPayments(); }
        private void RefreshPayments() { SetGrid(string.IsNullOrWhiteSpace(searchBox.Text) ? repository.GetAllPayments() : repository.SearchPayments(searchBox.Text)); ClearEditors(); }

        private void AddFeedback() { repository.AddFeedback(ComboInt(feedbackClient), feedbackTicket.Text, ComboText(feedbackType), feedbackMessage.Text, ComboText(feedbackStatus)); RefreshFeedback(); }
        private void UpdateFeedback() { if (selectedId == 0) return; repository.UpdateFeedback(selectedId, ComboInt(feedbackClient), feedbackTicket.Text, ComboText(feedbackType), feedbackMessage.Text, ComboText(feedbackStatus)); RefreshFeedback(); }
        private void DeleteFeedback() { if (selectedId == 0) return; repository.DeleteFeedback(selectedId); RefreshFeedback(); }
        private void RefreshFeedback() { SetGrid(string.IsNullOrWhiteSpace(searchBox.Text) ? repository.GetAllFeedback() : repository.SearchFeedback(searchBox.Text)); ClearEditors(); }

        private void FillPaymentOrder()
        {
            if (paymentOrder == null || paymentOrder.SelectedValue == null) return; UpdatePaymentSummary();
        }

        private DataTable SelectedOrder()
        {
            return paymentOrder == null || paymentOrder.SelectedItem == null ? new DataTable() : repository.GetOrderByTicket(paymentOrder.Text);
        }

        private void UpdatePaymentSummary()
        {
            if (paymentOrder == null) return; var order = SelectedOrder(); if (order.Rows.Count == 0) return; var row = order.Rows[0]; paymentClient.Text = row["ClientName"].ToString(); paymentInvoice.Text = Money(row["Subtotal"]).ToString("N2"); paymentDiscount.Text = Money(row["DiscountAmount"]).ToString("N2"); paymentLoyalty.Text = "0"; paymentNet.Text = Money(row["TotalAmount"]).ToString("N2"); var amount = Money(paymentAmount == null ? "0" : paymentAmount.Text); var net = Money(paymentNet.Text); paymentChange.Text = Math.Max(0, amount - net).ToString("N2"); paymentBalance.Text = Math.Max(0, net - amount).ToString("N2");
        }

        private decimal CalculateOrderPrice()
        {
            if (orderCategory == null) return 0; var category = ComboText(orderCategory); var quantity = orderQuantity == null ? 1 : orderQuantity.Value; decimal result = category == "T-Shirt" ? 180m * quantity : (category == "Tarpaulin" ? 75m * orderWidth.Value * orderHeight.Value / 144m * quantity : 65m * orderWidth.Value * orderHeight.Value / 144m * quantity); return Math.Round(result, 2);
        }

        private void UpdateOrderPrice() { if (orderBasePrice != null) orderBasePrice.Text = "Base Price: ₱" + CalculateOrderPrice().ToString("N2"); }
        private void ClearEditors() { selectedId = 0; if (clientFullName != null) clientFullName.Clear(); if (clientCompany != null) clientCompany.Clear(); if (clientPhone != null) clientPhone.Clear(); if (clientEmail != null) clientEmail.Clear(); if (clientPoints != null) clientPoints.Value = 0; if (enquirySpecifications != null) enquirySpecifications.Clear(); if (orderMaterial != null) orderMaterial.Clear(); if (orderArtwork != null) orderArtwork.Clear(); if (paymentAmount != null) paymentAmount.Clear(); if (paymentReference != null) paymentReference.Clear(); if (feedbackTicket != null) feedbackTicket.Clear(); if (feedbackMessage != null) feedbackMessage.Clear(); UpdatePaymentSummary(); }
        private static string TextValue(DataRow row, string column) { return row.Table.Columns.Contains(column) && !row.IsNull(column) ? row[column].ToString() : string.Empty; }
        private static int IntValue(DataRow row, string column) { return Convert.ToInt32(row[column]); }
        private static decimal DecimalValue(DataRow row, string column) { return Convert.ToDecimal(row[column]); }
        private static decimal Money(string value) { decimal result; return decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out result) ? result : 0; }
        private static decimal Money(object value) { return value == null || value == DBNull.Value ? 0 : Convert.ToDecimal(value); }
        private static string ComboText(ComboBox combo) { return combo == null || combo.SelectedItem == null ? string.Empty : combo.Text; }
        private static int ComboInt(ComboBox combo) { return combo == null || combo.SelectedValue == null ? 0 : Convert.ToInt32(combo.SelectedValue); }
        private static void SelectValue(ComboBox combo, object value) { if (combo == null) return; try { combo.SelectedValue = value; } catch { } }
    }
}
