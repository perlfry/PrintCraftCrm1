using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.Production
{
    public sealed class ProductionDashboardForm : ProductionFormBase
    {
        private List<ProductionTicketDto> tickets = new List<ProductionTicketDto>();
        private List<ProductionEquipmentDto> equipment = new List<ProductionEquipmentDto>();
        private DataGridView queueGrid;
        private FlowLayoutPanel equipmentList;
        private Label equipmentSummary;
        private TextBox queueSearch;
        private ComboBox queueStatusFilter, queueDueFilter, dashboardDateFilter;
        private readonly Dictionary<string, Label> metricValues = new Dictionary<string, Label>();
        private readonly Dictionary<string, Label> metricTitles = new Dictionary<string, Label>();
        private readonly Dictionary<string, PrintCraftCrm.UI.StatusPill> metricBadges = new Dictionary<string, PrintCraftCrm.UI.StatusPill>();
        private bool equipmentInitialized;
        private bool synchronizingDateFilters;

        public ProductionDashboardForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Dashboard")
        {
            BuildPage();
            LoadDashboard();
            StartAutoRefresh(RefreshDashboardAsync, "The production dashboard could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            dashboardDateFilter = new ComboBox { Width = 142, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            dashboardDateFilter.Items.AddRange(new object[] { "All Dates", "Today", "Tomorrow", "This Week", "Overdue" }); dashboardDateFilter.SelectedIndex = 0;
            dashboardDateFilter.SelectedIndexChanged += delegate { SetDashboardDateFilter(Convert.ToString(dashboardDateFilter.SelectedItem)); };
            layout.Controls.Add(PageHeading("WORKSPACE / DASHBOARD", "Dashboard", dashboardDateFilter), 0, 0);
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.Controls.Add(CreateMetric("Assigned Tickets", "Active", "In active print queue", ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#16A34A"), delegate { OpenProductionTickets("All Active", false); }), 0, 0);
            metrics.Controls.Add(CreateMetric("Printing Now", "Idle", "Currently on presses", ColorTranslator.FromHtml("#F1F5F9"), ColorTranslator.FromHtml("#1E293B"), delegate { OpenProductionTickets("Printing", false); }), 1, 0);
            metrics.Controls.Add(CreateMetric("File Holds / Flagged", "Clear", "Requires artwork fix", ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#16A34A"), delegate { new ProductionEquipmentForm(User, LoginForm).Show(); Hide(); }), 2, 0);
            metrics.Controls.Add(CreateMetric("Due Today", "Clear", "Due for pickup today", ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#16A34A"), delegate { OpenProductionTickets("All Active", QueueDateFilter(Convert.ToString(dashboardDateFilter.SelectedItem))); }), 3, 0);
            layout.Controls.Add(metrics, 0, 1);
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 10, 0, 0) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            var queueCard = Card("Urgent & Due Today Queue", out var queueBody);
            var queueLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            queueLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); queueLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 0, 0, 4) };
            queueSearch = new TextBox { Width = 190, Height = 32, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 6, 0) };
            SetPlaceholder(queueSearch, "Search ticket or client...");
            queueStatusFilter = new ComboBox { Width = 126, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 0, 6, 0) };
            queueStatusFilter.Items.AddRange(new object[] { "All Statuses", "On Hold", "Printing", "Queued" }); queueStatusFilter.SelectedIndex = 0;
            queueDueFilter = new ComboBox { Width = 112, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F), Margin = Padding.Empty };
            queueDueFilter.Items.AddRange(new object[] { "All Dates", "Today", "Tomorrow", "This Week", "Overdue" }); queueDueFilter.SelectedIndex = 0;
            queueSearch.TextChanged += delegate { RefreshDashboardQueue(); };
            queueStatusFilter.SelectedIndexChanged += delegate { RefreshDashboardQueue(); };
            queueDueFilter.SelectedIndexChanged += delegate { SetDashboardDateFilter(Convert.ToString(queueDueFilter.SelectedItem)); };
            filters.Controls.Add(queueSearch); filters.Controls.Add(queueStatusFilter); filters.Controls.Add(queueDueFilter);
            queueGrid = CreateGrid(48);
            queueGrid.Columns.Add(TextColumn("Ticket", "Ticket", "TICKET #", 90, 75)); queueGrid.Columns.Add(TextColumn("Client", "Client", "CLIENT NAME", 100, 75)); queueGrid.Columns.Add(TextColumn("PrintJob", "PrintJob", "ITEM & QTY", 100, 75)); queueGrid.Columns.Add(TextColumn("Due", "Due", "DUE TIME", 78, 66)); queueGrid.Columns.Add(TextColumn("Status", "Status", "STATUS", 92, 75));
            var open = new DataGridViewTextBoxColumn { Name = "Open", HeaderText = "ACTION", Tag = "Open →", FillWeight = 64, MinimumWidth = 72, SortMode = DataGridViewColumnSortMode.NotSortable, ReadOnly = true };
            open.DefaultCellStyle.ForeColor = Color.White; open.DefaultCellStyle.SelectionForeColor = Color.White; open.DefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold); queueGrid.Columns.Add(open);
            queueGrid.CellClick += OpenTicket; queueGrid.CellPainting += PaintGrid;
            queueLayout.Controls.Add(filters, 0, 0); queueLayout.Controls.Add(queueGrid, 0, 1); queueBody.Controls.Add(queueLayout); split.Controls.Add(queueCard, 0, 0);
            var equipmentCard = EquipmentCard("Active Print Equipment", out equipmentList); split.Controls.Add(equipmentCard, 1, 0);
            layout.Controls.Add(split, 0, 2); PageHost.Controls.Add(layout);
        }

        private Control CreateMetric(string title, string pillText, string subtitle, Color fill, Color fore, Action navigate)
        {
            var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(16, 12, 14, 10) };
            var titleLabel = new Label { Text = title, AutoSize = false, Size = new Size(174, 20), Location = new Point(14, 10), ForeColor = Muted, Font = new Font("Segoe UI", 9F), AutoEllipsis = true }; card.Controls.Add(titleLabel);
            var value = new Label { Text = "0", AutoSize = true, Location = new Point(14, 34), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold) }; card.Controls.Add(value);
            card.Controls.Add(new Label { Text = subtitle, AutoEllipsis = true, Location = new Point(14, 71), Size = new Size(202, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            var pill = new PrintCraftCrm.UI.StatusPill(pillText, fill, fore) { Size = new Size(78, 22), Location = new Point(0, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            card.Controls.Add(pill); card.Resize += delegate { pill.Left = card.ClientSize.Width - pill.Width - 12; }; metricValues[title] = value; metricTitles[title] = titleLabel; metricBadges[title] = pill;
            AttachCardInteraction(card, navigate);
            return card;
        }

        private static void AttachCardInteraction(PrintCraftCrm.UI.RoundedPanel card, Action activate)
        {
            card.Cursor = Cursors.Hand;
            card.Click += delegate { activate(); };
            card.MouseEnter += delegate { UpdateCardHover(card); };
            card.MouseLeave += delegate { UpdateCardHover(card); };
            AttachCardChildInteraction(card, card, activate);
        }

        private static void UpdateCardHover(PrintCraftCrm.UI.RoundedPanel card)
        {
            var hovering = card.ClientRectangle.Contains(card.PointToClient(Cursor.Position));
            card.BackColor = hovering ? Color.FromArgb(255, 247, 237) : Color.White;
            card.BorderColor = hovering ? Color.FromArgb(249, 115, 22) : Border;
        }

        private static void AttachCardChildInteraction(Control root, PrintCraftCrm.UI.RoundedPanel card, Action activate)
        {
            foreach (Control child in root.Controls)
            {
                child.Cursor = Cursors.Hand;
                child.Click += delegate { activate(); };
                child.MouseEnter += delegate { UpdateCardHover(card); };
                child.MouseLeave += delegate { UpdateCardHover(card); };
                AttachCardChildInteraction(child, card, activate);
            }
        }

        private PrintCraftCrm.UI.RoundedPanel EquipmentCard(string title, out FlowLayoutPanel list)
        {
            var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 8), BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, Location = new Point(18, 12), Size = new Size(420, 24), AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            equipmentSummary = new Label { Name = "equipmentSummary", Text = "Equipment health · live workload", Location = new Point(18, 36), Size = new Size(420, 16), AutoEllipsis = true, ForeColor = Muted, Font = new Font("Segoe UI", 9F) }; header.Controls.Add(equipmentSummary);
            header.Resize += delegate { foreach (Control control in header.Controls) control.Width = Math.Max(0, header.ClientSize.Width - 36); };
            list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(16, 8, 16, 16) };
            var equipmentControls = list;
            equipmentControls.Resize += delegate { foreach (Control control in equipmentControls.Controls) control.Width = Math.Max(0, equipmentControls.ClientSize.Width - 24); };
            layout.Controls.Add(header, 0, 0); layout.Controls.Add(list, 0, 1); card.Controls.Add(layout); return card;
        }

        private void LoadDashboard()
        {
            try
            {
                var response = ApiGet<ProductionDashboardResponse>("api/production/dashboard?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                ApplyDashboardResponse(response);
            }
            catch (Exception exception) { ShowError(this, "The production dashboard could not be loaded.", exception); }
        }

        private async Task RefreshDashboardAsync()
        {
            var response = await Task.Run(() => ApiGet<ProductionDashboardResponse>("api/production/dashboard?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            if (IsDisposed || !Visible) return;
            ApplyDashboardResponse(response);
        }

        private void ApplyDashboardResponse(ProductionDashboardResponse response)
        {
            if (response == null) throw new InvalidOperationException("The production dashboard returned no data.");
            tickets = response.Tickets ?? new List<ProductionTicketDto>();
            UpdateDashboardMetrics();
            RefreshDashboardQueue();

            var updatedEquipment = response.Equipment ?? new List<ProductionEquipmentDto>();
            UpdateEquipmentWorkload(updatedEquipment, tickets);
            if (!equipmentInitialized || !EquipmentListsEqual(equipment, updatedEquipment))
            {
                var scrollPosition = Math.Abs(equipmentList.AutoScrollPosition.Y);
                PopulateEquipment(equipmentList, updatedEquipment, machine => ShowMachineAnalysis(machine));
                equipmentList.AutoScrollPosition = new Point(0, scrollPosition);
                equipmentInitialized = true;
            }
            equipment = updatedEquipment;
            equipmentSummary.Text = equipment.Count + " machines · " + equipment.Count(e => string.Equals(e.Status, "Operational", StringComparison.OrdinalIgnoreCase)) + " operational";
        }

        private void UpdateDashboardMetrics()
        {
            var filtered = FilterTicketsByDate(tickets).ToList();
            var printing = filtered.Count(t => string.Equals(t.ProductionStatus, "Printing", StringComparison.OrdinalIgnoreCase));
            var holds = filtered.Count(t => string.Equals(t.ProductionStatus, "Flagged - File Issue", StringComparison.OrdinalIgnoreCase));
            var selectedDate = Convert.ToString(dashboardDateFilter.SelectedItem);
            var dueTickets = selectedDate == "All Dates" ? tickets.Where(t => t.DueDate.HasValue && t.DueDate.Value.Date == DateTime.Today).ToList() : filtered;
            var dueCount = dueTickets.Count;
            metricTitles["Due Today"].Text = selectedDate == "Tomorrow" ? "Due Tomorrow" : selectedDate == "This Week" ? "Due This Week" : selectedDate == "Overdue" ? "Overdue" : "Due Today";
            UpdateMetric("Assigned Tickets", filtered.Count, filtered.Count > 0 ? "Active" : "Clear", filtered.Count > 0 ? ColorTranslator.FromHtml("#DCFCE7") : ColorTranslator.FromHtml("#F1F5F9"), filtered.Count > 0 ? ColorTranslator.FromHtml("#16A34A") : ColorTranslator.FromHtml("#1E293B"));
            UpdateMetric("Printing Now", printing, printing > 0 ? "Running" : "Idle", printing > 0 ? ColorTranslator.FromHtml("#DCFCE7") : ColorTranslator.FromHtml("#F1F5F9"), printing > 0 ? ColorTranslator.FromHtml("#16A34A") : ColorTranslator.FromHtml("#1E293B"));
            UpdateMetric("File Holds / Flagged", holds, holds > 0 ? "Urgent" : "Clear", holds > 0 ? ColorTranslator.FromHtml("#FEE2E2") : ColorTranslator.FromHtml("#DCFCE7"), holds > 0 ? ColorTranslator.FromHtml("#DC2626") : ColorTranslator.FromHtml("#16A34A"));
            var dueBadge = selectedDate == "All Dates" ? "Due Today" : selectedDate;
            UpdateMetric("Due Today", dueCount, dueCount > 0 ? dueBadge : "Clear", dueCount > 0 ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#DCFCE7"), dueCount > 0 ? ColorTranslator.FromHtml("#D97706") : ColorTranslator.FromHtml("#16A34A"));
        }

        private void SetDashboardDateFilter(string value)
        {
            if (synchronizingDateFilters || string.IsNullOrWhiteSpace(value)) return;
            synchronizingDateFilters = true;
            try
            {
                if (dashboardDateFilter.SelectedItem == null || !string.Equals(Convert.ToString(dashboardDateFilter.SelectedItem), value, StringComparison.Ordinal)) dashboardDateFilter.SelectedItem = value;
                if (queueDueFilter.SelectedItem == null || !string.Equals(Convert.ToString(queueDueFilter.SelectedItem), value, StringComparison.Ordinal)) queueDueFilter.SelectedItem = value;
            }
            finally { synchronizingDateFilters = false; }
            UpdateDashboardMetrics();
            RefreshDashboardQueue();
        }

        private IEnumerable<ProductionTicketDto> FilterTicketsByDate(IEnumerable<ProductionTicketDto> source)
        {
            var selected = dashboardDateFilter == null ? "All Dates" : Convert.ToString(dashboardDateFilter.SelectedItem);
            var today = DateTime.Today;
            var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            return (source ?? Enumerable.Empty<ProductionTicketDto>()).Where(ticket =>
            {
                if (selected == "All Dates") return true;
                if (!ticket.DueDate.HasValue) return false;
                var due = ticket.DueDate.Value.Date;
                if (selected == "Today") return due == today;
                if (selected == "Tomorrow") return due == today.AddDays(1);
                if (selected == "This Week") return due >= weekStart && due < weekStart.AddDays(7);
                return selected == "Overdue" && due < today;
            });
        }

        private void RefreshDashboardQueue()
        {
            if (queueGrid == null || queueGrid.IsDisposed) return;
            var query = queueSearch == null ? string.Empty : queueSearch.Text.Trim();
            var statusFilter = queueStatusFilter == null ? "All Statuses" : Convert.ToString(queueStatusFilter.SelectedItem);
            var queue = new DataTable(); queue.Columns.Add("PrintOrderId", typeof(int)); queue.Columns.Add("Ticket", typeof(string)); queue.Columns.Add("Client", typeof(string)); queue.Columns.Add("PrintJob", typeof(string)); queue.Columns.Add("Due", typeof(string)); queue.Columns.Add("Status", typeof(string)); queue.Columns.Add("Open", typeof(string));
            var filtered = FilterTicketsByDate(tickets).Where(ticket =>
            {
                var status = ticket.ProductionStatus ?? string.Empty;
                if (statusFilter == "On Hold" && status != "Flagged - File Issue" || statusFilter == "Printing" && status != "Printing" || statusFilter == "Queued" && status != "Queued") return false;
                var searchable = ticket.TicketNumber + " " + ticket.ClientName + " " + ticket.ProductCategory + " " + ticket.Specifications;
                return string.IsNullOrWhiteSpace(query) || searchable.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            });
            foreach (var ticket in filtered)
                queue.Rows.Add(ticket.PrintOrderId, ticket.TicketNumber, ticket.ClientName, ticket.ProductCategory + " · " + ticket.Quantity, ticket.DueDate.HasValue ? ticket.DueDate.Value.ToString("dd MMM  h:mm tt") : "Not set", DisplayStatus(ticket.ProductionStatus), "");
            BindGridPreservingState(queueGrid, queue, "PrintOrderId");
        }

        private void UpdateMetric(string title, int value, string badgeText, Color fill, Color fore)
        {
            metricValues[title].Text = value.ToString("N0");
            var badge = metricBadges[title];
            badge.Text = badgeText;
            badge.SetColors(fill, fore);
            badge.Width = Math.Max(62, TextRenderer.MeasureText(badgeText, badge.Font).Width + 16);
            badge.Left = badge.Parent.ClientSize.Width - badge.Width - 12;
        }

        private void PopulateEquipment(FlowLayoutPanel list, IEnumerable<ProductionEquipmentDto> rows, Action<ProductionEquipmentDto> openMachine)
        {
            list.Controls.Clear();
            foreach (var machine in rows)
            {
                var displayedStatus = EquipmentDisplayStatus(machine);
                var statusFill = displayedStatus == "Operational" ? ColorTranslator.FromHtml("#DCFCE7") : displayedStatus == "Busy" ? ColorTranslator.FromHtml("#E2E8F0") : displayedStatus == "At Capacity" ? ColorTranslator.FromHtml("#FEF3C7") : displayedStatus == "Maintenance" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#FEE2E2");
                var statusFore = displayedStatus == "Operational" ? ColorTranslator.FromHtml("#16A34A") : displayedStatus == "Busy" ? ColorTranslator.FromHtml("#1E293B") : displayedStatus == "At Capacity" || displayedStatus == "Maintenance" ? ColorTranslator.FromHtml("#D97706") : ColorTranslator.FromHtml("#DC2626");
                var item = new PrintCraftCrm.UI.RoundedPanel { Width = Math.Max(0, list.ClientSize.Width - 24), Height = 82, Radius = 4, BorderColor = Border, BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 10), AccessibleDescription = machine.DowntimeReason, Cursor = Cursors.Hand, Tag = machine };
                var name = new Label { Text = machine.MachineName, AutoEllipsis = true, Location = new Point(11, 6), Size = new Size(160, 22), ForeColor = Navy, Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
                var type = new Label { Text = machine.MachineType + (string.IsNullOrWhiteSpace(machine.DowntimeReason) ? string.Empty : " · " + machine.DowntimeReason), AutoEllipsis = true, Location = new Point(11, 32), Size = new Size(180, 19), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) };
                var jobs = new Label { Text = machine.ActiveJobs.ToString("N0") + (machine.ActiveJobs == 1 ? " active job" : " active jobs"), TextAlign = ContentAlignment.MiddleRight, Location = new Point(100, 32), Size = new Size(128, 19), ForeColor = machine.ActiveJobs > 0 ? Navy : Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
                var status = new PrintCraftCrm.UI.StatusPill(displayedStatus, statusFill, statusFore) { Size = new Size(92, 22), Location = new Point(0, 7), Font = new Font("Segoe UI", 7F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                var track = new Panel { BackColor = Color.FromArgb(226, 232, 240), Location = new Point(11, 62), Size = new Size(Math.Max(0, item.Width - 24), 6), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
                track.Controls.Add(new Panel { BackColor = machine.ActiveJobs >= 8 ? Orange : Blue, Dock = DockStyle.Left, Width = Math.Max(0, track.Width * Math.Min(machine.ActiveJobs, 8) / 8) });
                item.Controls.Add(name); item.Controls.Add(type); item.Controls.Add(jobs); item.Controls.Add(status); item.Controls.Add(track);
                item.Resize += delegate { status.Left = item.ClientSize.Width - status.Width - 8; name.Width = Math.Max(70, status.Left - name.Left - 8); jobs.Left = item.ClientSize.Width - jobs.Width - 12; type.Width = Math.Max(70, jobs.Left - type.Left - 8); track.Width = Math.Max(0, item.ClientSize.Width - 24); track.Controls[0].Width = Math.Max(0, track.Width * Math.Min(machine.ActiveJobs, 8) / 8); };
                AttachMachineCardInteraction(item, machine, openMachine);
                list.Controls.Add(item);
            }
            if (!list.Controls.Cast<Control>().Any()) list.Controls.Add(new Label { Text = "No equipment configured", AutoSize = true, ForeColor = Muted, Margin = new Padding(4, 8, 0, 0) });
        }

        private void AttachMachineCardInteraction(Control item, ProductionEquipmentDto machine, Action<ProductionEquipmentDto> openMachine)
        {
            item.Click += delegate { openMachine(machine); };
            item.MouseEnter += delegate { UpdateMachineHover(item); };
            item.MouseLeave += delegate { UpdateMachineHover(item); };
            foreach (Control child in item.Controls) AttachMachineChildInteraction(child, item, machine, openMachine);
        }

        private void AttachMachineChildInteraction(Control child, Control item, ProductionEquipmentDto machine, Action<ProductionEquipmentDto> openMachine)
        {
            child.Cursor = Cursors.Hand;
            child.Click += delegate { openMachine(machine); };
            child.MouseEnter += delegate { UpdateMachineHover(item); };
            child.MouseLeave += delegate { UpdateMachineHover(item); };
            foreach (Control nested in child.Controls) AttachMachineChildInteraction(nested, item, machine, openMachine);
        }

        private static void UpdateMachineHover(Control item)
        {
            var hovering = item.ClientRectangle.Contains(item.PointToClient(Cursor.Position));
            item.BackColor = hovering ? Color.FromArgb(255, 247, 237) : Color.FromArgb(248, 250, 252);
            var card = item as PrintCraftCrm.UI.RoundedPanel;
            if (card != null) card.BorderColor = hovering ? Color.FromArgb(249, 115, 22) : Border;
        }

        private void ShowMachineAnalysis(ProductionEquipmentDto machine)
        {
            var updated = ShowMachineAnalytics(machine, tickets, (status, reason) => ApiPut<object>("api/production/equipment/" + machine.EquipmentId, new UpdateProductionEquipmentRequest { StaffUserId = StaffUserId, Status = status, DowntimeReason = reason }), RefreshMachineSnapshotAsync);
            if (updated) LoadDashboard();
        }

        private async Task<Tuple<List<ProductionTicketDto>, List<ProductionEquipmentDto>>> RefreshMachineSnapshotAsync()
        {
            var response = await Task.Run(() => ApiGet<ProductionDashboardResponse>("api/production/dashboard?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            if (response == null) throw new InvalidOperationException("The production dashboard returned no machine data.");
            var latestTickets = response.Tickets ?? new List<ProductionTicketDto>();
            var latestEquipment = response.Equipment ?? new List<ProductionEquipmentDto>();
            UpdateEquipmentWorkload(latestEquipment, latestTickets);
            return Tuple.Create(latestTickets, latestEquipment);
        }

        private static string DisplayStatus(string value) { return value == "Flagged - File Issue" ? "On Hold" : value; }

        private void OpenTicket(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || queueGrid.Columns[e.ColumnIndex].Name != "Open") return;
            var row = queueGrid.Rows[e.RowIndex].DataBoundItem as DataRowView; if (row == null) return;
            new ProductionTicketsForm(User, LoginForm, Convert.ToInt32(row["PrintOrderId"])).Show(); Hide();
        }

        private void OpenProductionTickets(string filter, bool dueToday)
        {
            new ProductionTicketsForm(User, LoginForm, filter, dueToday).Show(); Hide();
        }

        private void OpenProductionTickets(string filter, string dueFilter)
        {
            new ProductionTicketsForm(User, LoginForm, filter, dueFilter).Show(); Hide();
        }

        private static string QueueDateFilter(string dashboardFilter)
        {
            if (dashboardFilter == "Today") return "Due Today";
            return string.IsNullOrWhiteSpace(dashboardFilter) || dashboardFilter == "All Dates" ? "All Due Dates" : dashboardFilter;
        }

        private void PaintGrid(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (queueGrid.Columns[e.ColumnIndex].Name == "Open")
            {
                var surface = (e.State & DataGridViewElementStates.Selected) != 0 ? GridSelection : e.RowIndex % 2 == 1 ? Color.FromArgb(248, 250, 252) : Color.White;
                using (var brush = new SolidBrush(surface)) e.Graphics.FillRectangle(brush, e.CellBounds);
                var bounds = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - 64) / 2, e.CellBounds.Y + (e.CellBounds.Height - 28) / 2, 64, 28);
                using (var path = PrintCraftCrm.UI.SaaSThemeHelper.RoundedPath(bounds, 6))
                using (var brush = new SolidBrush(Orange)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, "Open →", font, bounds, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                e.Handled = true; return;
            }
            if (queueGrid.Columns[e.ColumnIndex].Name != "Status") return;
            e.PaintBackground(e.CellBounds, true); var status = Convert.ToString(e.FormattedValue); var fill = ColorTranslator.FromHtml("#DCFCE7"); var fore = ColorTranslator.FromHtml("#16A34A");
            if (status == "Printing") { fill = ColorTranslator.FromHtml("#F1F5F9"); fore = ColorTranslator.FromHtml("#1E293B"); } else if (status == "On Hold") { fill = ColorTranslator.FromHtml("#FEE2E2"); fore = ColorTranslator.FromHtml("#DC2626"); } else if (status == "Queued") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#D97706"); }
            using (var font = new Font("Segoe UI", 7.2F, FontStyle.Bold)) PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + Math.Max(4, (e.CellBounds.Height - 22) / 2), Math.Max(1, e.CellBounds.Width - 10), 22), status, font, fill, fore); e.Handled = true;
        }
    }

    public sealed class ProductionDashboardResponse { public List<ProductionTicketDto> Tickets { get; set; } public List<ProductionEquipmentDto> Equipment { get; set; } }
    public sealed class ProductionTicketDto
    {
        public int PrintOrderId { get; set; } public int ClientId { get; set; } public string TicketNumber { get; set; } public string ClientName { get; set; } public string ClientEmail { get; set; } public string ProductCategory { get; set; } public string Specifications { get; set; } public decimal WidthInches { get; set; } public decimal HeightInches { get; set; } public int Quantity { get; set; } public string ArtworkNotes { get; set; } public string ArtworkFilePath { get; set; } public string HoldReason { get; set; } public string EquipmentName { get; set; } public string ProductionStatus { get; set; } public string ProductionNotes { get; set; } public DateTime? DueDate { get; set; }
    }
    public sealed class ProductionEquipmentDto { public int EquipmentId { get; set; } public string MachineName { get; set; } public string MachineType { get; set; } public string Status { get; set; } public string DowntimeReason { get; set; } public int ActiveJobs { get; set; } public int CompletedToday { get; set; } public int CompletedThisWeek { get; set; } public string RecordedMaterials { get; set; } public bool CanUpdateStatus { get; set; } }
    public sealed class UpdateProductionEquipmentRequest { public int StaffUserId { get; set; } public string Status { get; set; } public string DowntimeReason { get; set; } }
    public sealed class ProductionNotificationDto { public int NotificationId { get; set; } public string TicketNumber { get; set; } public string ClientName { get; set; } public string RecipientEmail { get; set; } public string Subject { get; set; } public string Message { get; set; } public string DeliveryStatus { get; set; } public string SentBy { get; set; } public DateTime? SentAt { get; set; } }
}