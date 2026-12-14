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
    public sealed class ProductionEquipmentForm : ProductionFormBase
    {
        private List<ProductionTicketDto> tickets = new List<ProductionTicketDto>();
        private List<ProductionEquipmentDto> equipment = new List<ProductionEquipmentDto>();
        private DataGridView holdsGrid;
        private FlowLayoutPanel equipmentList;
        private Label summary;
        private bool equipmentInitialized;

        public ProductionEquipmentForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Equipment & File Holds")
        {
            BuildPage(); LoadData(); StartAutoRefresh(RefreshLiveDataAsync, "Equipment and file holds could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(PageHeading("WORKSPACE / EQUIPMENT & FILE HOLDS", "Equipment & File Holds", null), 0, 0);
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            var holdsCard = Card("Flagged Orders / File Issues", out var holdsBody);
            holdsGrid = CreateGrid(48);
            holdsGrid.Columns.Add(TextColumn("Ticket", "Ticket", "TICKET #", 105, 85)); holdsGrid.Columns.Add(TextColumn("Client", "Client", "CLIENT NAME", 125, 92)); holdsGrid.Columns.Add(TextColumn("Reason", "Reason", "FILE ISSUE REASON", 220, 150)); holdsGrid.Columns.Add(TextColumn("Due", "Due", "DUE DATE", 100, 84));
            var resolve = new DataGridViewButtonColumn { Name = "Resolve", HeaderText = "ACTION", Text = "Resolve Hold", UseColumnTextForButtonValue = true, FillWeight = 132, MinimumWidth = 132, FlatStyle = FlatStyle.Flat };
            resolve.DefaultCellStyle.BackColor = Orange; resolve.DefaultCellStyle.ForeColor = Color.White; resolve.DefaultCellStyle.SelectionBackColor = Orange; resolve.DefaultCellStyle.SelectionForeColor = Color.White; resolve.DefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold); resolve.DefaultCellStyle.Padding = new Padding(3); resolve.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            resolve.FlatStyle = FlatStyle.Flat; holdsGrid.Columns.Add(resolve); holdsGrid.CellClick += ResolveClicked; holdsGrid.CellPainting += PaintResolveButton; holdsBody.Controls.Add(holdsGrid); split.Controls.Add(holdsCard, 0, 0);
            var machineCard = EquipmentCard("Print Room Equipment Load", out equipmentList, out summary); split.Controls.Add(machineCard, 1, 0);
            layout.Controls.Add(split, 0, 1); PageHost.Controls.Add(layout);
        }

        private void PaintResolveButton(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || holdsGrid.Columns[e.ColumnIndex].Name != "Resolve") return;
            var selected = (e.State & DataGridViewElementStates.Selected) == DataGridViewElementStates.Selected;
            using (var background = new SolidBrush(selected ? Color.FromArgb(239, 246, 255) : Color.White)) e.Graphics.FillRectangle(background, e.CellBounds);
            using (var divider = new Pen(GridDivider)) e.Graphics.DrawLine(divider, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            const int buttonWidth = 120;
            const int buttonHeight = 30;
            var bounds = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - buttonWidth) / 2, e.CellBounds.Y + (e.CellBounds.Height - buttonHeight) / 2, buttonWidth, buttonHeight);
            var hovered = e.CellBounds.Contains(holdsGrid.PointToClient(Cursor.Position));
            using (var path = PrintCraftCrm.UI.SaaSThemeHelper.RoundedPath(bounds, 6))
            using (var brush = new SolidBrush(hovered ? Color.FromArgb(234, 88, 12) : Orange)) e.Graphics.FillPath(brush, path);
            using (var font = new Font("Segoe UI", 9F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, "Resolve Hold", font, bounds, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
        }

        private PrintCraftCrm.UI.RoundedPanel EquipmentCard(string title, out FlowLayoutPanel list, out Label subtitle)
        {
            var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 8), BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, Location = new Point(18, 12), Size = new Size(420, 24), AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            subtitle = new Label { Text = "Equipment health · live workload", Location = new Point(18, 36), Size = new Size(420, 16), AutoEllipsis = true, ForeColor = Muted, Font = new Font("Segoe UI", 9F) }; header.Controls.Add(subtitle);
            header.Resize += delegate { foreach (Control control in header.Controls) control.Width = Math.Max(0, header.ClientSize.Width - 36); };
            list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(16, 8, 16, 16) };
            var equipmentControls = list;
            equipmentControls.Resize += delegate { foreach (Control control in equipmentControls.Controls) control.Width = Math.Max(0, equipmentControls.ClientSize.Width - 24); };
            layout.Controls.Add(header, 0, 0); layout.Controls.Add(list, 0, 1); card.Controls.Add(layout); return card;
        }

        private void LoadData()
        {
            try
            {
                var suffix = "?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var loadedTickets = ApiGet<List<ProductionTicketDto>>("api/production/tickets" + suffix) ?? new List<ProductionTicketDto>();
                var loadedEquipment = ApiGet<List<ProductionEquipmentDto>>("api/production/equipment" + suffix) ?? new List<ProductionEquipmentDto>();
                ApplyData(loadedTickets, loadedEquipment);
            }
            catch (Exception exception) { ShowError(this, "Equipment and file holds could not be loaded.", exception); }
        }

        private async Task RefreshLiveDataAsync()
        {
            var suffix = "?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var snapshot = await Task.Run(() => Tuple.Create(
                ApiGet<List<ProductionTicketDto>>("api/production/tickets" + suffix) ?? new List<ProductionTicketDto>(),
                ApiGet<List<ProductionEquipmentDto>>("api/production/equipment" + suffix) ?? new List<ProductionEquipmentDto>()));
            if (IsDisposed || !Visible) return;
            ApplyData(snapshot.Item1, snapshot.Item2);
        }

        private void ApplyData(List<ProductionTicketDto> loadedTickets, List<ProductionEquipmentDto> loadedEquipment)
        {
            tickets = loadedTickets ?? new List<ProductionTicketDto>();
            var updatedEquipment = loadedEquipment ?? new List<ProductionEquipmentDto>();
            UpdateEquipmentWorkload(updatedEquipment, tickets);
            var holds = new DataTable(); holds.Columns.Add("PrintOrderId", typeof(int)); holds.Columns.Add("Ticket", typeof(string)); holds.Columns.Add("Client", typeof(string)); holds.Columns.Add("Reason", typeof(string)); holds.Columns.Add("Due", typeof(string));
            foreach (var ticket in tickets.Where(t => t.ProductionStatus == "Flagged - File Issue")) holds.Rows.Add(ticket.PrintOrderId, ticket.TicketNumber, ticket.ClientName, string.IsNullOrWhiteSpace(ticket.HoldReason) ? ticket.ProductionNotes : ticket.HoldReason, ticket.DueDate.HasValue ? ticket.DueDate.Value.ToString("dd MMM yyyy") : "Not set");
            BindGridPreservingState(holdsGrid, holds, "PrintOrderId");
            summary.Text = updatedEquipment.Count + " machines · " + updatedEquipment.Count(e => string.Equals(e.Status, "Operational", StringComparison.OrdinalIgnoreCase)) + " operational · live workload";
            if (!equipmentInitialized || !EquipmentListsEqual(equipment, updatedEquipment))
            {
                var scrollPosition = Math.Abs(equipmentList.AutoScrollPosition.Y);
                equipment = updatedEquipment;
                PopulateEquipment();
                equipmentList.AutoScrollPosition = new Point(0, scrollPosition);
                equipmentInitialized = true;
            }
            equipment = updatedEquipment;
        }

        private void PopulateEquipment()
        {
            equipmentList.Controls.Clear();
            foreach (var machine in equipment)
            {
                var displayedStatus = EquipmentDisplayStatus(machine);
                var statusFill = displayedStatus == "Operational" ? ColorTranslator.FromHtml("#DCFCE7") : displayedStatus == "Busy" ? ColorTranslator.FromHtml("#E2E8F0") : displayedStatus == "At Capacity" || displayedStatus == "Maintenance" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#FEE2E2");
                var statusFore = displayedStatus == "Operational" ? ColorTranslator.FromHtml("#16A34A") : displayedStatus == "Busy" ? ColorTranslator.FromHtml("#1E293B") : displayedStatus == "At Capacity" || displayedStatus == "Maintenance" ? ColorTranslator.FromHtml("#D97706") : ColorTranslator.FromHtml("#DC2626");
                var item = new PrintCraftCrm.UI.RoundedPanel { Width = Math.Max(0, equipmentList.ClientSize.Width - 24), Height = 82, Radius = 4, BorderColor = Border, BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 10), AccessibleDescription = machine.DowntimeReason };
                var name = new Label { Text = machine.MachineName, AutoEllipsis = true, Location = new Point(11, 6), Size = new Size(170, 22), ForeColor = Navy, Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
                var type = new Label { Text = machine.MachineType + (string.IsNullOrWhiteSpace(machine.DowntimeReason) ? string.Empty : " · " + machine.DowntimeReason), AutoEllipsis = true, Location = new Point(11, 32), Size = new Size(185, 19), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) };
                var jobs = new Label { Text = machine.ActiveJobs.ToString("N0") + (machine.ActiveJobs == 1 ? " active job" : " active jobs"), TextAlign = ContentAlignment.MiddleRight, Location = new Point(100, 32), Size = new Size(128, 19), ForeColor = machine.ActiveJobs > 0 ? Navy : Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
                var pill = new PrintCraftCrm.UI.StatusPill(displayedStatus, statusFill, statusFore) { Size = new Size(92, 22), Location = new Point(0, 7), Font = new Font("Segoe UI", 7F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                var track = new Panel { BackColor = Color.FromArgb(226, 232, 240), Location = new Point(11, 62), Size = new Size(Math.Max(0, item.Width - 24), 6), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
                var bar = new Panel { BackColor = machine.ActiveJobs >= 8 ? Orange : Blue, Dock = DockStyle.Left, Width = Math.Max(0, track.Width * Math.Min(machine.ActiveJobs, 8) / 8) }; track.Controls.Add(bar);
                item.Controls.Add(name); item.Controls.Add(type); item.Controls.Add(jobs); item.Controls.Add(pill); item.Controls.Add(track);
                item.Resize += delegate { pill.Left = item.ClientSize.Width - pill.Width - 8; name.Width = Math.Max(70, pill.Left - name.Left - 8); jobs.Left = item.ClientSize.Width - jobs.Width - 12; type.Width = Math.Max(70, jobs.Left - type.Left - 8); track.Width = Math.Max(0, item.ClientSize.Width - 24); bar.Width = Math.Max(0, track.Width * Math.Min(machine.ActiveJobs, 8) / 8); };
                AttachMachineCardInteraction(item, machine);
                equipmentList.Controls.Add(item);
            }
            if (equipmentList.Controls.Count == 0) equipmentList.Controls.Add(new Label { Text = "No equipment configured", AutoSize = true, ForeColor = Muted, Margin = new Padding(4, 8, 0, 0) });
        }

        private void AttachMachineCardInteraction(Control item, ProductionEquipmentDto machine)
        {
            item.Cursor = Cursors.Hand;
            item.Click += delegate { ShowMachineAnalysis(machine); };
            item.MouseEnter += delegate { UpdateMachineHover(item); };
            item.MouseLeave += delegate { UpdateMachineHover(item); };
            foreach (Control child in item.Controls) AttachMachineChildInteraction(child, item, machine);
        }

        private void AttachMachineChildInteraction(Control child, Control item, ProductionEquipmentDto machine)
        {
            child.Cursor = Cursors.Hand;
            child.Click += delegate { ShowMachineAnalysis(machine); };
            child.MouseEnter += delegate { UpdateMachineHover(item); };
            child.MouseLeave += delegate { UpdateMachineHover(item); };
            foreach (Control nested in child.Controls) AttachMachineChildInteraction(nested, item, machine);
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
            if (updated) LoadData();
        }

        private async Task<Tuple<List<ProductionTicketDto>, List<ProductionEquipmentDto>>> RefreshMachineSnapshotAsync()
        {
            var suffix = "?staffUserId=" + StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var snapshot = await Task.Run(() => Tuple.Create(
                ApiGet<List<ProductionTicketDto>>("api/production/tickets" + suffix) ?? new List<ProductionTicketDto>(),
                ApiGet<List<ProductionEquipmentDto>>("api/production/equipment" + suffix) ?? new List<ProductionEquipmentDto>()));
            UpdateEquipmentWorkload(snapshot.Item2, snapshot.Item1);
            return snapshot;
        }

        private void ResolveClicked(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || holdsGrid.Columns[e.ColumnIndex].Name != "Resolve") return;
            var row = holdsGrid.Rows[e.RowIndex].DataBoundItem as DataRowView; if (row == null) return;
            var ticket = tickets.FirstOrDefault(t => t.PrintOrderId == Convert.ToInt32(row["PrintOrderId"])); if (ticket == null) return;
            using (var dialog = new Form { Text = "Resolve file hold", ClientSize = new Size(560, 424), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(22), Margin = new Padding(10) };
                card.Controls.Add(new Label { Text = "Resolve file hold", AutoSize = true, Location = new Point(12, 12), ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
                card.Controls.Add(new Label { Text = ticket.TicketNumber + " · " + ticket.ClientName + Environment.NewLine + "REPORTED ARTWORK ISSUE: " + ticket.HoldReason, Location = new Point(12, 48), Size = new Size(506, 64), ForeColor = Color.FromArgb(220, 38, 38), Font = new Font("Segoe UI", 8F), AutoEllipsis = true });
                card.Controls.Add(new Label { Text = "CORRECTED DESIGN FILE", AutoSize = true, Location = new Point(12, 122), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var artwork = new TextBox { Location = new Point(12, 143), Size = new Size(390, 36), MaxLength = 1000, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = ticket.ArtworkFilePath }; SetPlaceholder(artwork, "Enter corrected artwork file path...");
                var browse = ActionButton("Browse...", false); browse.Location = new Point(410, 143); browse.Size = new Size(108, 36); browse.Click += delegate { ProductionTicketsForm.BrowseArtwork(artwork, dialog); }; card.Controls.Add(artwork); card.Controls.Add(browse);
                card.Controls.Add(new Label { Text = "RESOLUTION NOTE", AutoSize = true, Location = new Point(12, 194), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var resolution = new TextBox { Location = new Point(12, 215), Size = new Size(506, 66), Multiline = true, MaxLength = 1000, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(resolution, "Document what was corrected before resuming production..."); card.Controls.Add(resolution);
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(280, 354); cancel.Size = new Size(90, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(cancel);
                var resume = ActionButton("Re-attach & Resume", true); resume.Location = new Point(378, 354); resume.Size = new Size(140, 36);
                resume.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(artwork.Text) || !File.Exists(artwork.Text.Trim())) { MessageBox.Show(dialog, "Select an existing corrected artwork file before resolving this hold.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (string.IsNullOrWhiteSpace(resolution.Text)) { MessageBox.Show(dialog, "Enter a brief resolution note before resuming this ticket.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); resolution.Focus(); return; }
                    if (MessageBox.Show(dialog, "Attach the corrected artwork and return ticket " + ticket.TicketNumber + " to the queue?", "Confirm hold resolution", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try { ApiPut<object>("api/production/tickets/" + ticket.PrintOrderId, new UpdateProductionTicketRequest { StaffUserId = StaffUserId, EquipmentName = ticket.EquipmentName, ProductionStatus = "Queued", ArtworkFilePath = artwork.Text, ProductionNotes = resolution.Text.Trim() }); dialog.DialogResult = DialogResult.OK; dialog.Close(); }
                    catch (Exception exception) { ShowError(dialog, "The file hold could not be resolved.", exception); }
                };
                card.Controls.Add(resume); dialog.Controls.Add(card); dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
            }
        }
    }
}