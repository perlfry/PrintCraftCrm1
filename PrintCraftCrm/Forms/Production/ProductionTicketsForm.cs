using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.Production
{
    public sealed class ProductionTicketsForm : ProductionFormBase
    {
        private List<ProductionTicketDto> tickets = new List<ProductionTicketDto>();
        private List<ProductionEquipmentDto> equipment = new List<ProductionEquipmentDto>();
        private DataGridView queueGrid;
        private TextBox search, artwork, notes;
        private ComboBox equipmentChoice, statusChoice, equipmentFilter, queueStatusFilter, queueDueFilter;
        private Label ticketLabel, specsLabel;
        private string statusFilter = "All Active";
        private string dueFilter = "All Due Dates";
        private int selectedTicketId;
        private bool loadingSelection;
        private bool loadingEditor;
        private bool loadingFilters;
        private bool editorDirty;

        public ProductionTicketsForm(DataRow user, LoginForm loginForm) : this(user, loginForm, 0) { }

        internal ProductionTicketsForm(DataRow user, LoginForm loginForm, int ticketId) : base(user, loginForm, "Job Queue & Tickets")
        {
            selectedTicketId = ticketId;
            BuildPage();
            LoadData();
            StartAutoRefresh(RefreshLiveDataAsync, "The production queue could not be refreshed.");
        }

        internal ProductionTicketsForm(DataRow user, LoginForm loginForm, string filter, bool dueToday) : base(user, loginForm, "Job Queue & Tickets")
        {
            statusFilter = string.IsNullOrWhiteSpace(filter) ? "All Active" : filter;
            dueFilter = dueToday ? "Due Today" : "All Due Dates";
            BuildPage();
            LoadData();
            StartAutoRefresh(RefreshLiveDataAsync, "The production queue could not be refreshed.");
        }

        internal ProductionTicketsForm(DataRow user, LoginForm loginForm, string filter, string dateFilter) : base(user, loginForm, "Job Queue & Tickets")
        {
            statusFilter = string.IsNullOrWhiteSpace(filter) ? "All Active" : filter;
            dueFilter = string.IsNullOrWhiteSpace(dateFilter) ? "All Due Dates" : dateFilter;
            BuildPage();
            LoadData();
            StartAutoRefresh(RefreshLiveDataAsync, "The production queue could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(PageHeading("WORKSPACE / JOB QUEUE & TICKETS", "Job Queue & Tickets", null), 0, 0);
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 2, 0, 0) };
            search = new TextBox { Width = 250, Height = 36, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 10, 0) }; SetPlaceholder(search, "Search ticket ID, client, or specs..."); search.TextChanged += delegate { RefreshGrid(); };
            equipmentFilter = CreateFilter("All Equipment", 170); equipmentFilter.Margin = new Padding(0, 0, 10, 0); equipmentFilter.SelectedIndexChanged += delegate { if (!loadingFilters) RefreshGrid(); };
            queueStatusFilter = CreateFilter("All Statuses", 130); queueStatusFilter.Items.AddRange(new object[] { "On Hold", "Printing", "Queued", "Ready" });
            queueStatusFilter.SelectedItem = statusFilter == "All Active" ? "All Statuses" : statusFilter == "File Hold" ? "On Hold" : statusFilter;
            queueStatusFilter.Margin = new Padding(0, 0, 10, 0); queueStatusFilter.SelectedIndexChanged += delegate { UpdateStatusFilter(); RefreshGrid(); };
            queueDueFilter = CreateFilter("All Due Dates", 140); queueDueFilter.Items.AddRange(new object[] { "Due Today", "Tomorrow", "This Week", "Overdue" }); queueDueFilter.SelectedItem = dueFilter;
            queueDueFilter.SelectedIndexChanged += delegate { dueFilter = Convert.ToString(queueDueFilter.SelectedItem); RefreshGrid(); };
            toolbar.Controls.Add(search); toolbar.Controls.Add(equipmentFilter); toolbar.Controls.Add(queueStatusFilter); toolbar.Controls.Add(queueDueFilter); layout.Controls.Add(toolbar, 0, 1);
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var queueCard = Card("Production Queue", out var queueBody); queueGrid = CreateGrid(48);
            queueGrid.Columns.Add(TextColumn("TicketClient", "TicketClient", "TICKET / CLIENT", 138, 108)); queueGrid.Columns.Add(TextColumn("Specs", "Specs", "PRINT SPECS", 158, 118)); queueGrid.Columns.Add(TextColumn("Equipment", "Equipment", "EQUIPMENT", 110, 82)); queueGrid.Columns.Add(TextColumn("Due", "Due", "DUE DATE", 92, 74)); queueGrid.Columns.Add(TextColumn("Status", "Status", "STATUS", 96, 78));
            queueGrid.SelectionChanged += delegate { SelectCurrentTicket(); }; queueGrid.CellPainting += PaintStatus; queueBody.Controls.Add(queueGrid); split.Controls.Add(queueCard, 0, 0);
            var workspace = Card("Ticket Production Workspace", out var workspaceBody); BuildTicketEditor(workspaceBody); split.Controls.Add(workspace, 1, 0);
            layout.Controls.Add(split, 0, 2); PageHost.Controls.Add(layout);
        }

        private static ComboBox CreateFilter(string initial, int width)
        {
            var filter = new ComboBox { Width = width, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            filter.Items.Add(initial);
            filter.SelectedIndex = 0;
            return filter;
        }

        private void UpdateStatusFilter()
        {
            var selected = Convert.ToString(queueStatusFilter.SelectedItem);
            statusFilter = selected == "All Statuses" ? "All Active" : selected == "On Hold" ? "File Hold" : selected;
        }

        private void BuildTicketEditor(Panel body)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 12, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            var ticketHeader = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(12, 0, 10, 0), BorderStyle = BorderStyle.FixedSingle };
            ticketLabel = new Label { Text = "Select a ticket from the queue", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 0, 88, 0) };
            ticketHeader.Controls.Add(ticketLabel); layout.Controls.Add(ticketHeader, 0, 0);
            layout.Controls.Add(FieldLabel("PRINT SPECS"), 0, 1); specsLabel = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }; layout.Controls.Add(specsLabel, 0, 2);
            layout.Controls.Add(FieldLabel("DESIGN FILE"), 0, 3);
            var fileRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty }; fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F)); fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));
            artwork = new TextBox { Dock = DockStyle.Fill, MaxLength = 1000, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 6, 0) }; SetPlaceholder(artwork, "No artwork file attached..."); artwork.TextChanged += EditorChanged;
            var view = ActionButton("View", false); view.Margin = new Padding(0, 0, 6, 0); view.Click += delegate { ViewArtwork(); };
            var attach = ActionButton("Attach", false); attach.Click += delegate { BrowseArtwork(artwork, this); };
            fileRow.Controls.Add(artwork, 0, 0); fileRow.Controls.Add(view, 1, 0); fileRow.Controls.Add(attach, 2, 0); layout.Controls.Add(fileRow, 0, 4);
            layout.Controls.Add(FieldLabel("ASSIGN PRINT EQUIPMENT"), 0, 5); equipmentChoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty }; equipmentChoice.SelectedIndexChanged += EditorChanged; layout.Controls.Add(equipmentChoice, 0, 6);
            layout.Controls.Add(FieldLabel("PRODUCTION STATUS"), 0, 7); statusChoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty }; statusChoice.Items.AddRange(new object[] { "Queued", "Printing", "On Hold", "Ready for Pickup" }); statusChoice.SelectedIndexChanged += EditorChanged; layout.Controls.Add(statusChoice, 0, 8);
            layout.Controls.Add(FieldLabel("NOTES / FILE ISSUE REASON"), 0, 9);
            notes = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle, Margin = Padding.Empty }; SetPlaceholder(notes, "Enter production notes or describe file issue..."); notes.TextChanged += EditorChanged; layout.Controls.Add(notes, 0, 10);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty }; actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            var flag = ActionButton("Flag File", false); flag.Height = 38; flag.Dock = DockStyle.Fill; flag.ForeColor = Color.FromArgb(220, 38, 38); flag.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38); flag.Margin = new Padding(0, 2, 6, 0); flag.Click += delegate { SaveTicket("Flagged - File Issue", false); };
            var save = ActionButton("Save Changes", true); save.Height = 38; save.Width = 140; save.Anchor = AnchorStyles.Top | AnchorStyles.Right; save.Margin = new Padding(6, 2, 0, 0); save.Click += delegate { SaveTicket(null, false); };
            actions.Controls.Add(flag, 0, 0); actions.Controls.Add(save, 1, 0); layout.Controls.Add(actions, 0, 11); body.Controls.Add(layout);
        }

        private void LoadData()
        {
            try
            {
                var suffix = "?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var loadedTickets = ApiGet<List<ProductionTicketDto>>("api/production/tickets" + suffix) ?? new List<ProductionTicketDto>();
                var loadedEquipment = ApiGet<List<ProductionEquipmentDto>>("api/production/equipment" + suffix) ?? new List<ProductionEquipmentDto>();
                ApplyTicketData(loadedTickets, loadedEquipment);
            }
            catch (Exception exception) { ShowError(this, "The production queue could not be loaded.", exception); }
        }

        private async Task RefreshLiveDataAsync()
        {
            var suffix = "?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var snapshot = await Task.Run(() => Tuple.Create(
                ApiGet<List<ProductionTicketDto>>("api/production/tickets" + suffix) ?? new List<ProductionTicketDto>(),
                ApiGet<List<ProductionEquipmentDto>>("api/production/equipment" + suffix) ?? new List<ProductionEquipmentDto>()));
            if (IsDisposed || !Visible) return;
            ApplyTicketData(snapshot.Item1, snapshot.Item2);
        }

        private void ApplyTicketData(List<ProductionTicketDto> loadedTickets, List<ProductionEquipmentDto> loadedEquipment)
        {
            var selectedMachine = equipmentFilter == null ? "All Equipment" : Convert.ToString(equipmentFilter.SelectedItem);
            var preserveEditor = editorDirty;
            var selectedEditorEquipment = equipmentChoice == null ? null : Convert.ToString(equipmentChoice.SelectedItem);
            tickets = loadedTickets ?? new List<ProductionTicketDto>();
            equipment = loadedEquipment ?? new List<ProductionEquipmentDto>();
            loadingEditor = true;
            loadingFilters = true;
            try
            {
                equipmentChoice.Items.Clear(); equipmentChoice.Items.Add("Unassigned");
                foreach (var item in equipment.Where(e => string.Equals(e.Status, "Operational", StringComparison.OrdinalIgnoreCase))) if (!equipmentChoice.Items.Contains(item.MachineName)) equipmentChoice.Items.Add(item.MachineName);
                if (preserveEditor && !string.IsNullOrWhiteSpace(selectedEditorEquipment) && !equipmentChoice.Items.Contains(selectedEditorEquipment)) equipmentChoice.Items.Add(selectedEditorEquipment);
                equipmentFilter.Items.Clear(); equipmentFilter.Items.Add("All Equipment");
                foreach (var item in equipment) equipmentFilter.Items.Add(item.MachineName);
                var selectedIndex = equipmentFilter.Items.IndexOf(selectedMachine);
                equipmentFilter.SelectedIndex = selectedIndex < 0 ? 0 : selectedIndex;
                if (preserveEditor) equipmentChoice.SelectedItem = selectedEditorEquipment;
            }
            finally { loadingEditor = false; loadingFilters = false; }
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            if (queueGrid == null || queueGrid.IsDisposed) return;
            var table = new DataTable(); table.Columns.Add("PrintOrderId", typeof(int)); table.Columns.Add("TicketClient", typeof(string)); table.Columns.Add("Specs", typeof(string)); table.Columns.Add("Equipment", typeof(string)); table.Columns.Add("Due", typeof(string)); table.Columns.Add("Status", typeof(string));
            var query = search == null ? string.Empty : search.Text.Trim(); var machine = equipmentFilter == null ? "All Equipment" : Convert.ToString(equipmentFilter.SelectedItem);
            foreach (var ticket in tickets)
            {
                var status = ticket.ProductionStatus ?? string.Empty; var assigned = ticket.EquipmentName ?? string.Empty;
                if (statusFilter == "Queued" && status != "Queued" || statusFilter == "Printing" && status != "Printing" || statusFilter == "File Hold" && status != "Flagged - File Issue" || statusFilter == "Ready" && status != "Ready for Pickup") continue;
                if (!MatchesDueFilter(ticket, dueFilter)) continue;
                if (!string.IsNullOrWhiteSpace(machine) && machine != "All Equipment" && assigned != machine) continue;
                var searchable = ticket.TicketNumber + " " + ticket.ClientName + " " + ticket.Specifications + " " + ticket.ProductCategory;
                if (!string.IsNullOrWhiteSpace(query) && searchable.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                table.Rows.Add(ticket.PrintOrderId, ticket.TicketNumber + Environment.NewLine + ticket.ClientName, ticket.ProductCategory + Environment.NewLine + ticket.Quantity + " pcs · " + ticket.Specifications, string.IsNullOrWhiteSpace(assigned) ? "Unassigned" : assigned, ticket.DueDate.HasValue ? ticket.DueDate.Value.ToString("dd MMM yyyy") : "Not set", DisplayStatus(status));
            }
            var previousSelection = selectedTicketId;
            var preserveEditor = editorDirty;
            loadingSelection = true;
            try
            {
                BindGridPreservingState(queueGrid, table, "PrintOrderId");
                var index = -1;
                foreach (DataGridViewRow row in queueGrid.Rows) if (Convert.ToInt32(((DataRowView)row.DataBoundItem)["PrintOrderId"]) == selectedTicketId) { index = row.Index; break; }
                if (index < 0 && queueGrid.Rows.Count > 0) index = 0;
                if (index >= 0)
                {
                    queueGrid.Rows[index].Selected = true;
                    var rowItem = queueGrid.Rows[index].DataBoundItem as DataRowView;
                    var currentItem = queueGrid.CurrentCell == null ? null : queueGrid.Rows[queueGrid.CurrentCell.RowIndex].DataBoundItem as DataRowView;
                    if (currentItem == null || rowItem == null || !Equals(currentItem["PrintOrderId"], rowItem["PrintOrderId"])) queueGrid.CurrentCell = queueGrid.Rows[index].Cells[0];
                    selectedTicketId = Convert.ToInt32(((DataRowView)queueGrid.Rows[index].DataBoundItem)["PrintOrderId"]);
                }
                else selectedTicketId = 0;
            }
            finally { loadingSelection = false; }
            LoadSelection(preserveEditor && selectedTicketId == previousSelection);
        }

        private static bool MatchesDueFilter(ProductionTicketDto ticket, string filter)
        {
            if (filter == "All Due Dates") return true;
            if (!ticket.DueDate.HasValue) return false;
            var due = ticket.DueDate.Value.Date;
            var today = DateTime.Today;
            if (filter == "Due Today") return due == today;
            if (filter == "Tomorrow") return due == today.AddDays(1);
            if (filter == "This Week")
            {
                var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
                return due >= weekStart && due < weekStart.AddDays(7);
            }
            return filter == "Overdue" && due < today;
        }

        private void SelectCurrentTicket()
        {
            if (loadingSelection || queueGrid.SelectedRows.Count == 0) return;
            var view = queueGrid.SelectedRows[0].DataBoundItem as DataRowView; if (view == null) return;
            selectedTicketId = Convert.ToInt32(view["PrintOrderId"]); LoadSelection();
        }

        private void LoadSelection(bool preserveEdits = false)
        {
            var ticket = tickets.FirstOrDefault(t => t.PrintOrderId == selectedTicketId); var exists = ticket != null;
            ticketLabel.Text = exists ? ticket.TicketNumber + " · " + ticket.ClientName : "Select a ticket from the queue";
            specsLabel.Text = exists ? ticket.ProductCategory + " · " + ticket.Specifications + Environment.NewLine + ticket.WidthInches + " × " + ticket.HeightInches + " in  ·  Qty " + ticket.Quantity : "Print specifications will appear here.";
            if (preserveEdits && exists) return;
            loadingEditor = true;
            try
            {
                artwork.Text = exists ? ticket.ArtworkFilePath : string.Empty; notes.Text = exists ? ticket.ProductionNotes : string.Empty;
                if (exists && !equipmentChoice.Items.Contains(ticket.EquipmentName) && !string.IsNullOrWhiteSpace(ticket.EquipmentName)) equipmentChoice.Items.Add(ticket.EquipmentName);
                equipmentChoice.SelectedItem = exists && !string.IsNullOrWhiteSpace(ticket.EquipmentName) ? ticket.EquipmentName : "Unassigned";
                statusChoice.SelectedItem = exists ? (ticket.ProductionStatus == "Flagged - File Issue" ? "On Hold" : ticket.ProductionStatus) : "Queued";
                artwork.Enabled = notes.Enabled = equipmentChoice.Enabled = statusChoice.Enabled = exists;
                editorDirty = false;
            }
            finally { loadingEditor = false; }
        }

        private void EditorChanged(object sender, EventArgs e) { if (!loadingEditor && selectedTicketId > 0) editorDirty = true; }

        private void SaveTicket(string forcedStatus, bool emailCustomer)
        {
            var ticket = tickets.FirstOrDefault(t => t.PrintOrderId == selectedTicketId); if (ticket == null) return;
            var selectedStatus = forcedStatus ?? Convert.ToString(statusChoice.SelectedItem);
            if (selectedStatus == "On Hold") selectedStatus = "Flagged - File Issue";
            if (string.IsNullOrWhiteSpace(selectedStatus)) { MessageBox.Show(this, "Select a production status.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (selectedStatus == "Flagged - File Issue" && string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(this, "Enter the artwork issue reason before placing this ticket on hold.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); notes.Focus(); return; }
            var prompt = emailCustomer ? "Save the production changes and open the email composer for " + ticket.TicketNumber + "?" : "Save production changes for " + ticket.TicketNumber + "?";
            if (MessageBox.Show(this, prompt, "Confirm ticket update", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var wasReady = string.Equals(ticket.ProductionStatus, "Ready for Pickup", StringComparison.OrdinalIgnoreCase);
            try
            {
                ApiPut<object>("api/production/tickets/" + ticket.PrintOrderId, new UpdateProductionTicketRequest { StaffUserId = StaffUserId, EquipmentName = Convert.ToString(equipmentChoice.SelectedItem) == "Unassigned" ? string.Empty : Convert.ToString(equipmentChoice.SelectedItem), ProductionStatus = selectedStatus, ArtworkFilePath = artwork.Text, ProductionNotes = notes.Text });
                PrintCraftCrm.Forms.BranchManager.BranchManagerPageForm.NotifyPerformanceDataChanged();
                editorDirty = false;
                LoadData();
                if (selectedStatus == "Ready for Pickup" && !wasReady) SendPickupNotice(ticket);
                else if (emailCustomer && selectedStatus != "Ready for Pickup") new ProductionNotificationsForm(User, LoginForm, ticket.PrintOrderId).ShowDialog(this);
            }
            catch (Exception exception) { ShowError(this, "The production ticket could not be saved.", exception); }
        }

        private void SendPickupNotice(ProductionTicketDto ticket)
        {
            if (string.IsNullOrWhiteSpace(ticket.ClientEmail)) { MessageBox.Show(this, "The ticket is ready, but the client has no email address for the pickup notice.", "Pickup email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                var response = ApiPost<NotificationSendResponse>("api/production/notifications", new SendProductionNotificationRequest { StaffUserId = StaffUserId, PrintOrderId = ticket.PrintOrderId, RecipientEmail = ticket.ClientEmail, Subject = "Your print order is ready for pickup", Message = "Hello " + ticket.ClientName + ", your print order " + ticket.TicketNumber + " is ready for pickup. Please contact our team to arrange collection.", RecordInLog = true });
                if (response == null || !response.Delivered) MessageBox.Show(this, "The ticket is ready. The pickup email was logged, but SMTP delivery is unavailable.", "Pickup email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowError(this, "The ticket is ready, but the pickup email could not be sent.", exception); }
        }

        private void ViewArtwork()
        {
            if (string.IsNullOrWhiteSpace(artwork.Text)) { MessageBox.Show(this, "Attach or enter an artwork file path first.", "Design file", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (!File.Exists(artwork.Text.Trim())) { MessageBox.Show(this, "The artwork file could not be found at the entered path.", "Design file", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(artwork.Text.Trim()) { UseShellExecute = true }); }
            catch (Exception exception) { ShowError(this, "The artwork file could not be opened.", exception); }
        }

        internal static void BrowseArtwork(TextBox target, IWin32Window owner)
        {
            if (target == null || target.IsDisposed) return;
            using (var picker = new OpenFileDialog { Title = "Select artwork file", Filter = "Artwork files|*.pdf;*.ai;*.eps;*.svg;*.png;*.jpg;*.jpeg;*.tif;*.tiff|All files|*.*", CheckFileExists = true }) if (picker.ShowDialog(owner) == DialogResult.OK) target.Text = picker.FileName;
        }

        private static Label FieldLabel(string text) { return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft, Margin = Padding.Empty }; }
        private static string DisplayStatus(string value) { return value == "Flagged - File Issue" ? "On Hold" : value; }

        private void PaintStatus(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || queueGrid.Columns[e.ColumnIndex].Name != "Status") return;
            e.PaintBackground(e.CellBounds, true); var status = Convert.ToString(e.FormattedValue); var fill = ColorTranslator.FromHtml("#DCFCE7"); var fore = ColorTranslator.FromHtml("#16A34A");
            if (status == "Printing") { fill = ColorTranslator.FromHtml("#F1F5F9"); fore = ColorTranslator.FromHtml("#1E293B"); } else if (status == "On Hold") { fill = ColorTranslator.FromHtml("#FEE2E2"); fore = ColorTranslator.FromHtml("#DC2626"); } else if (status == "Queued") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#D97706"); }
            using (var font = new Font("Segoe UI", 7.2F, FontStyle.Bold)) PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + Math.Max(4, (e.CellBounds.Height - 22) / 2), Math.Max(1, e.CellBounds.Width - 10), 22), status, font, fill, fore); e.Handled = true;
        }
    }

    public sealed class UpdateProductionTicketRequest { public int StaffUserId { get; set; } public string EquipmentName { get; set; } public string ProductionStatus { get; set; } public string ArtworkFilePath { get; set; } public string ProductionNotes { get; set; } }
    public sealed class NotificationSendResponse { public bool Delivered { get; set; } public string DeliveryStatus { get; set; } public string Message { get; set; } }
    public sealed class SendProductionNotificationRequest { public int StaffUserId { get; set; } public int PrintOrderId { get; set; } public string RecipientEmail { get; set; } public string Subject { get; set; } public string Message { get; set; } public bool RecordInLog { get; set; } }
}