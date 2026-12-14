using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerEquipmentForm : BranchManagerPageForm
    {
        private readonly List<Button> incidentTabs = new List<Button>();
        private List<BranchEquipmentDto> machines = new List<BranchEquipmentDto>();
        private List<BranchEquipmentIncidentDto> incidents = new List<BranchEquipmentIncidentDto>();
        private DataGridView incidentGrid;
        private TextBox search;
        private ComboBox machineFilter;
        private Label allTabLabel;
        private Label activeTabLabel;
        private Label resolvedTabLabel;
        private Label attentionText;
        private Panel attentionBanner;
        private Color attentionBorderColor = Color.FromArgb(245, 158, 11);
        private Label detailSubtitle;
        private PrintCraftCrm.UI.StatusPill detailStatus;
        private Label detailMachine;
        private Label detailMachineType;
        private Label issueCategoryValue;
        private Label reportedIssueValue;
        private FlowLayoutPanel timelineFeed;
        private Button updateIncidentButton;
        private Button resolveIncidentButton;
        private Label detailCaption;
        private BranchEquipmentIncidentDto selected;
        private string activeFilter = "All incidents";
        private bool loadingFilters;

        public BranchManagerEquipmentForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Machine Downtime")
        {
            BuildPage();
            LoadEquipment();
            StartAutoRefresh(LoadEquipment, "Branch equipment could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(BuildPageHeader(), 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 63F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37F));
            split.Controls.Add(BuildIncidentLog(), 0, 0);
            split.Controls.Add(BuildIncidentDetails(), 1, 0);
            layout.Controls.Add(split, 0, 1);
            PageHostPanel.Controls.Add(layout);
        }

        private Control BuildPageHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Machine Downtime", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Track equipment issues, recovery actions, and production impact.", AutoSize = true, Location = new Point(0, 48), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), UseMnemonic = false });
            var logButton = ActionButton("+ Log Downtime", true);
            logButton.Size = new Size(154, 38);
            logButton.Location = new Point(0, 16);
            logButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            logButton.Click += delegate { RunDialogSafely("The downtime form could not be opened.", ReportDowntime); };
            header.Controls.Add(logButton);
            header.Resize += delegate { logButton.Left = header.ClientSize.Width - logButton.Width; };
            return header;
        }

        private Control BuildIncidentLog()
        {
            var card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Padding = new Padding(14), Margin = new Padding(0, 0, 12, 0) };
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            heading.RowStyles.Add(new RowStyle(SizeType.Percent, 56F));
            heading.RowStyles.Add(new RowStyle(SizeType.Percent, 44F));
            heading.Controls.Add(new Label { Text = "Machine downtime log", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            heading.Controls.Add(new Label { Text = "Track active incidents and completed repairs.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            card.Controls.Add(heading, 0, 0);

            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            AddIncidentTab(tabs, "All incidents", out allTabLabel);
            AddIncidentTab(tabs, "Active", out activeTabLabel);
            AddIncidentTab(tabs, "Resolved", out resolvedTabLabel);
            card.Controls.Add(tabs, 0, 1);

            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43F));
            search = SearchBox("Search machine or incident...");
            search.Multiline = false;
            search.Height = 36;
            search.Margin = new Padding(0, 1, 6, 1);
            search.TextChanged += delegate { RefreshIncidentView(); };
            machineFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 1) };
            machineFilter.SelectedIndexChanged += delegate { if (!loadingFilters) RefreshIncidentView(); };
            filters.Controls.Add(search, 0, 0);
            filters.Controls.Add(machineFilter, 1, 0);
            card.Controls.Add(filters, 0, 2);

            attentionBanner = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(254, 243, 199), Margin = new Padding(0, 4, 0, 6), Padding = new Padding(10, 4, 10, 4) };
            attentionBanner.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(attentionBorderColor)) e.Graphics.DrawRectangle(pen, 0, 0, attentionBanner.Width - 1, attentionBanner.Height - 1);
            };
            attentionText = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            attentionBanner.Controls.Add(attentionText);
            card.Controls.Add(attentionBanner, 0, 3);

            incidentGrid = CreateGrid();
            incidentGrid.AutoGenerateColumns = false;
            incidentGrid.RowTemplate.Height = 56;
            incidentGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            incidentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MachineIncident", HeaderText = "MACHINE / INCIDENT", FillWeight = 150, MinimumWidth = 160 });
            incidentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Started", HeaderText = "STARTED", FillWeight = 76, MinimumWidth = 82 });
            incidentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Duration", HeaderText = "DURATION", FillWeight = 70, MinimumWidth = 78 });
            incidentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Impact", HeaderText = "IMPACT", FillWeight = 62, MinimumWidth = 68 });
            incidentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 78, MinimumWidth = 86 });
            incidentGrid.CellPainting += PaintIncidentCell;
            incidentGrid.SelectionChanged += delegate { SelectIncidentFromGrid(); };
            card.Controls.Add(incidentGrid, 0, 4);
            return Card(card, Padding.Empty);
        }

        private void AddIncidentTab(Control container, string name, out Label countLabel)
        {
            countLabel = new Label { Text = "0", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(3, 0, 0, 0), TextAlign = ContentAlignment.MiddleCenter };
            var button = new Button { Text = name, Tag = name, Width = name == "All incidents" ? 142 : 104, Height = 38, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Margin = new Padding(0, 0, 4, 0), Padding = Padding.Empty };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(248, 250, 252);
            button.Paint += delegate(object sender, PaintEventArgs e)
            {
                var active = string.Equals(Convert.ToString(button.Tag, CultureInfo.InvariantCulture), activeFilter, StringComparison.Ordinal);
                if (active) using (var pen = new Pen(Navy, 2F)) e.Graphics.DrawLine(pen, 6, button.Height - 2, button.Width - 6, button.Height - 2);
            };
            button.Click += delegate { activeFilter = name; UpdateIncidentTabs(); RefreshIncidentView(); };
            button.Controls.Add(countLabel);
            countLabel.Location = new Point(button.Width - 24, 11);
            countLabel.Cursor = Cursors.Hand;
            countLabel.Click += delegate { button.PerformClick(); };
            incidentTabs.Add(button);
            container.Controls.Add(button);
        }

        private void UpdateIncidentTabs()
        {
            var activeCount = incidents.Count(IsActiveIncident);
            allTabLabel.Text = incidents.Count.ToString(CultureInfo.InvariantCulture);
            activeTabLabel.Text = activeCount.ToString(CultureInfo.InvariantCulture);
            resolvedTabLabel.Text = (incidents.Count - activeCount).ToString(CultureInfo.InvariantCulture);
            foreach (var button in incidentTabs)
            {
                var active = string.Equals(Convert.ToString(button.Tag, CultureInfo.InvariantCulture), activeFilter, StringComparison.Ordinal);
                button.ForeColor = active ? Navy : Muted;
                button.Invalidate();
            }
        }

        private Control BuildIncidentDetails()
        {
            var detail = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Padding = new Padding(14), Margin = Padding.Empty };
            detail.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            detail.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
            detail.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            detail.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            detail.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F));

            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
            top.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            top.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
            top.Controls.Add(new Label { Text = "Incident details", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            detailSubtitle = new Label { Text = "Select an incident to review", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            top.Controls.Add(detailSubtitle, 0, 1);
            detailStatus = new PrintCraftCrm.UI.StatusPill("No incident", Color.FromArgb(241, 245, 249), Muted) { Size = new Size(98, 24), Anchor = AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Padding = new Padding(6, 2, 6, 2), Margin = new Padding(0, 10, 0, 0) };
            top.Controls.Add(detailStatus, 1, 0);
            detail.Controls.Add(top, 0, 0);

            var machineInfo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 3, 0, 3) };
            machineInfo.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
            machineInfo.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
            detailMachine = new Label { Text = "Select an incident", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 18F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            detailMachineType = new Label { Text = "Machine type and floor", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 9F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            machineInfo.Controls.Add(detailMachine, 0, 0);
            machineInfo.Controls.Add(detailMachineType, 0, 1);
            detail.Controls.Add(machineInfo, 0, 1);

            var issueCards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = new Padding(0, 3, 0, 4) };
            issueCards.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            issueCards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var categoryCard = CreateReadOnlyCard("ISSUE CATEGORY", out issueCategoryValue);
            var issueCard = CreateReadOnlyCard("REPORTED ISSUE", out reportedIssueValue);
            issueCards.Controls.Add(categoryCard, 0, 0);
            issueCards.Controls.Add(issueCard, 0, 1);
            detail.Controls.Add(issueCards, 0, 2);

            var timeline = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            timeline.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            timeline.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            timeline.Controls.Add(new Label { Text = "RECOVERY TIMELINE", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            timelineFeed = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 2, 4, 0) };
            timeline.Controls.Add(timelineFeed, 0, 1);
            detail.Controls.Add(timeline, 0, 3);

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 0) };
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            detailCaption = new Label { Text = "Resolution requires a recovery note and end time.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            footer.Controls.Add(detailCaption, 0, 0);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            updateIncidentButton = ActionButton("Update Incident", false);
            updateIncidentButton.Dock = DockStyle.Fill;
            updateIncidentButton.Margin = new Padding(0, 2, 4, 0);
            updateIncidentButton.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            updateIncidentButton.FlatAppearance.BorderSize = 1;
            updateIncidentButton.Click += delegate { RunDialogSafely("The incident update form could not be opened.", UpdateIncident); };
            resolveIncidentButton = ActionButton("Mark Resolved", true);
            resolveIncidentButton.Dock = DockStyle.Fill;
            resolveIncidentButton.Margin = new Padding(4, 2, 0, 0);
            resolveIncidentButton.Click += delegate { RunDialogSafely("The incident resolution form could not be opened.", MarkResolved); };
            actions.Controls.Add(updateIncidentButton, 0, 0);
            actions.Controls.Add(resolveIncidentButton, 1, 0);
            footer.Controls.Add(actions, 0, 1);
            detail.Controls.Add(footer, 0, 4);
            SetIncidentDetails(null);
            return Card(detail, Padding.Empty);
        }

        private static Panel CreateReadOnlyCard(string title, out Label value)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Margin = new Padding(0, 2, 0, 3), Padding = new Padding(9, 4, 9, 3) };
            panel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1); };
            var stack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 16F));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            stack.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            value = new Label { Text = "—", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            stack.Controls.Add(value, 0, 1);
            panel.Controls.Add(stack);
            return panel;
        }

        private void LoadEquipment()
        {
            if (incidentGrid == null || IsDisposed) return;
            try
            {
                var selectedId = selected == null ? string.Empty : selected.IncidentId;
                var selectedMachine = machineFilter == null ? "All Machines" : Convert.ToString(machineFilter.SelectedItem, CultureInfo.InvariantCulture);
                machines = ApiGet<List<BranchEquipmentDto>>("api/branchmanager/equipment?status=All%20Machines") ?? new List<BranchEquipmentDto>();
                incidents = ApiGet<List<BranchEquipmentIncidentDto>>("api/branchmanager/equipment/incidents") ?? new List<BranchEquipmentIncidentDto>();
                RefreshMachineFilter(selectedMachine);
                UpdateIncidentTabs();
                UpdateAttentionBanner();
                RefreshIncidentView(selectedId);
            }
            catch (Exception exception) { ShowPageError("Branch equipment could not be loaded.", exception); }
        }

        private void RefreshMachineFilter(string selectedMachine)
        {
            loadingFilters = true;
            try
            {
                machineFilter.Items.Clear();
                machineFilter.Items.Add("All Machines");
                foreach (var machine in (machines ?? new List<BranchEquipmentDto>()).Where(item => item != null).OrderBy(item => item.EquipmentName, StringComparer.CurrentCultureIgnoreCase))
                    if (!machineFilter.Items.Contains(machine.EquipmentName)) machineFilter.Items.Add(machine.EquipmentName);
                machineFilter.SelectedItem = machineFilter.Items.Contains(selectedMachine) ? selectedMachine : "All Machines";
            }
            finally { loadingFilters = false; }
        }

        private void UpdateAttentionBanner()
        {
            var active = incidents.Where(IsActiveIncident).ToList();
            if (active.Count == 0)
            {
                attentionBanner.BackColor = Color.FromArgb(220, 252, 231);
                attentionBorderColor = Color.FromArgb(34, 197, 94);
                attentionText.ForeColor = Color.FromArgb(21, 128, 61);
                attentionText.Text = "All branch equipment operational";
                attentionBanner.Invalidate();
                return;
            }
            var machineCount = active.Select(item => item.MachineName).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            var ticketCount = active.Sum(item => item.AffectedTicketCount);
            attentionBanner.BackColor = Color.FromArgb(254, 243, 199);
            attentionBorderColor = Color.FromArgb(245, 158, 11);
            attentionText.ForeColor = Color.FromArgb(146, 64, 14);
            attentionText.Text = machineCount.ToString(CultureInfo.InvariantCulture) + (machineCount == 1 ? " machine needs attention · " : " machines need attention · ") + ticketCount.ToString(CultureInfo.InvariantCulture) + " tickets affected";
            attentionBanner.Invalidate();
        }

        private void RefreshIncidentView(string preferredIncidentId = null)
        {
            if (incidentGrid == null || search == null || machineFilter == null) return;
            var selectedId = preferredIncidentId ?? (selected == null ? string.Empty : selected.IncidentId);
            var term = SearchValue(search, "Search machine or incident...");
            var machineName = Convert.ToString(machineFilter.SelectedItem, CultureInfo.InvariantCulture);
            var rows = new List<IncidentGridRow>();
            foreach (var incident in incidents)
            {
                if (activeFilter == "Active" && !IsActiveIncident(incident)) continue;
                if (activeFilter == "Resolved" && IsActiveIncident(incident)) continue;
            if (!string.IsNullOrWhiteSpace(machineName) && machineName != "All Machines" && !string.Equals(incident.MachineName, machineName, StringComparison.OrdinalIgnoreCase)) continue;
                var searchText = incident.MachineName + " " + incident.IncidentId + " " + incident.IssueCategory + " " + incident.ReportedIssue;
                if (!string.IsNullOrWhiteSpace(term) && searchText.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0) continue;
                rows.Add(new IncidentGridRow(incident));
            }
            incidentGrid.DataSource = rows;
            if (rows.Count == 0)
            {
                SetIncidentDetails(null);
                return;
            }
            var target = rows.FindIndex(row => row.Incident.IncidentId == selectedId);
            if (target < 0) target = 0;
            incidentGrid.CurrentCell = incidentGrid.Rows[target].Cells[0];
            incidentGrid.Rows[target].Selected = true;
            SetIncidentDetails(rows[target].Incident);
        }

        private void SelectIncidentFromGrid()
        {
            if (incidentGrid == null || incidentGrid.CurrentRow == null) return;
            var row = incidentGrid.CurrentRow.DataBoundItem as IncidentGridRow;
            if (row != null) SetIncidentDetails(row.Incident);
        }

        private void SetIncidentDetails(BranchEquipmentIncidentDto incident)
        {
            selected = incident;
            if (detailMachine == null) return;
            if (incident == null)
            {
                detailSubtitle.Text = "Select an incident to review";
                detailStatus.Text = "No incident";
                detailStatus.SetColors(Color.FromArgb(241, 245, 249), Muted);
                detailMachine.Text = "Select an incident";
                detailMachineType.Text = "Machine type and floor";
                issueCategoryValue.Text = "—";
                reportedIssueValue.Text = "—";
                timelineFeed.Controls.Clear();
                AddTimelineMessage("Select an incident to view its recovery timeline.");
                updateIncidentButton.Enabled = false;
                resolveIncidentButton.Enabled = false;
                detailCaption.Text = "Resolution requires a recovery note and end time.";
                return;
            }
            detailSubtitle.Text = incident.IncidentId + " · Logged by " + (string.IsNullOrWhiteSpace(incident.LoggedBy) ? "Unknown" : incident.LoggedBy);
            detailStatus.Text = incident.IncidentStatus ?? incident.MachineStatus;
            var colors = IncidentStatusColors(incident.IncidentStatus);
            detailStatus.SetColors(colors.Item1, colors.Item2);
            detailMachine.Text = incident.MachineName;
            detailMachineType.Text = (string.IsNullOrWhiteSpace(incident.MachineType) ? "Machine type not specified" : incident.MachineType) + " · Branch equipment";
            issueCategoryValue.Text = string.IsNullOrWhiteSpace(incident.IssueCategory) ? "Uncategorized" : incident.IssueCategory;
            reportedIssueValue.Text = string.IsNullOrWhiteSpace(incident.ReportedIssue) ? "No issue details recorded." : incident.ReportedIssue;
            PopulateTimeline(incident);
            var isActive = IsActiveIncident(incident);
            updateIncidentButton.Enabled = isActive && incident.EquipmentId > 0;
            resolveIncidentButton.Enabled = isActive && incident.EquipmentId > 0;
            detailCaption.Text = isActive ? "Resolution requires a recovery note and end time." : "Resolved " + (incident.ResolvedAt.HasValue ? incident.ResolvedAt.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) : string.Empty);
        }

        private void PopulateTimeline(BranchEquipmentIncidentDto incident)
        {
            timelineFeed.SuspendLayout();
            timelineFeed.Controls.Clear();
            var entries = incident.Timeline ?? new List<BranchEquipmentTimelineDto>();
            foreach (var item in entries.OrderBy(item => item.CreatedAt))
            {
                var eventPanel = new Panel { Width = Math.Max(0, timelineFeed.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8), Height = 62, BackColor = Color.FromArgb(248, 250, 252), Margin = new Padding(0, 0, 0, 6), Padding = new Padding(8, 4, 8, 3) };
                eventPanel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, eventPanel.Width - 1, eventPanel.Height - 1); };
                var eventLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
                eventLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
                eventLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                var stamp = item.CreatedAt.ToLocalTime().ToString("dd MMM yyyy · HH:mm", CultureInfo.CurrentCulture);
                eventLayout.Controls.Add(new Label { Text = item.Action + "  ·  " + stamp, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                var details = (string.IsNullOrWhiteSpace(item.Username) ? string.Empty : item.Username + " · ") + (item.Details ?? string.Empty);
                eventLayout.Controls.Add(new Label { Text = details, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
                eventPanel.Controls.Add(eventLayout);
                timelineFeed.Controls.Add(eventPanel);
            }
            if (entries.Count == 0) AddTimelineMessage("No recovery events have been recorded.");
            timelineFeed.ResumeLayout();
        }

        private void AddTimelineMessage(string message)
        {
            timelineFeed.Controls.Add(new Label { Text = message, Width = Math.Max(0, timelineFeed.ClientSize.Width - 12), Height = 38, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty });
        }

        private void PaintIncidentCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = incidentGrid.Rows[e.RowIndex].DataBoundItem as IncidentGridRow;
            if (row == null) return;
            var property = incidentGrid.Columns[e.ColumnIndex].DataPropertyName;
            if (property == "MachineIncident")
            {
                e.PaintBackground(e.CellBounds, true);
                var firstLine = row.Incident.MachineName + " · " + row.Incident.IncidentId;
                var secondLine = string.IsNullOrWhiteSpace(row.Incident.ReportedIssue) ? row.Incident.IssueCategory : row.Incident.ReportedIssue;
                var color = e.State.HasFlag(DataGridViewElementStates.Selected) ? Navy : e.CellStyle.ForeColor;
                using (var titleFont = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                using (var detailFont = new Font("Segoe UI", 7.5F))
                {
                    TextRenderer.DrawText(e.Graphics, firstLine, titleFont, new Rectangle(e.CellBounds.Left + 6, e.CellBounds.Top + 7, e.CellBounds.Width - 12, 19), color, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(e.Graphics, secondLine ?? string.Empty, detailFont, new Rectangle(e.CellBounds.Left + 6, e.CellBounds.Top + 29, e.CellBounds.Width - 12, 18), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
                }
                e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
                e.Handled = true;
            }
            else if (property == "Status")
            {
                e.PaintBackground(e.CellBounds, true);
                var colors = IncidentStatusColors(row.Incident.IncidentStatus);
                var text = row.Incident.IncidentStatus ?? string.Empty;
                var width = Math.Min(e.CellBounds.Width - 8, TextRenderer.MeasureText(text, e.CellStyle.Font).Width + 18);
                var pill = new Rectangle(e.CellBounds.Left + (e.CellBounds.Width - width) / 2, e.CellBounds.Top + (e.CellBounds.Height - 24) / 2, width, 24);
                using (var path = RoundedPath(pill, 12)) using (var brush = new SolidBrush(colors.Item1)) e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, text, e.CellStyle.Font, pill, colors.Item2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
                e.Handled = true;
            }
        }

        private void ReportDowntime()
        {
            if (machines == null || machines.Count == 0 || !machines.Any(machine => machine != null && machine.EquipmentId > 0))
            {
                MessageBox.Show(this, "No branch equipment is available to report.", "Log downtime", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new Form { Text = "Log Machine Downtime", ClientSize = new Size(740, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = true })
            {
                var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12), BackColor = Color.White, Margin = Padding.Empty };
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
                body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                var machineChoices = new List<BranchEquipmentDto> { new BranchEquipmentDto { EquipmentId = 0, EquipmentName = "Select machine..." } };
                machineChoices.AddRange(machines.Where(item => item != null && item.EquipmentId > 0));
                var machine = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), DataSource = machineChoices, DisplayMember = "EquipmentName", ValueMember = "EquipmentId", Margin = new Padding(2) };
                if (machine.Items.Count > 0) machine.SelectedIndex = 0;
                if (selected != null)
                {
                    var currentMachine = machineChoices.FirstOrDefault(item => item.EquipmentId == selected.EquipmentId);
                    if (currentMachine != null) machine.SelectedItem = currentMachine;
                }
                var status = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(2) };
                status.Items.AddRange(new object[] { "Maintenance", "Down" }); if (status.Items.Count > 0) status.SelectedIndex = 0;
                var category = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(2) };
                category.Items.AddRange(new object[] { "Select issue category...", "Mechanical failure", "Electrical issue", "Scheduled maintenance", "Software / connectivity", "Consumables / supplies", "Other" }); if (category.Items.Count > 0) category.SelectedIndex = 0;
                var topFields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
                topFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); topFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
                topFields.Controls.Add(CreateField("MACHINE", machine), 0, 0); topFields.Controls.Add(CreateField("EQUIPMENT STATUS", status), 1, 0);
                body.Controls.Add(topFields, 0, 0);
                body.Controls.Add(CreateField("ISSUE CATEGORY", category), 0, 1);
                var reason = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 250, Multiline = true, Margin = new Padding(2) };
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(reason, "Describe the reported issue or downtime reason...");
                body.Controls.Add(CreateField("REPORTED ISSUE / REASON", reason), 0, 2);

                var impact = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.FromArgb(248, 250, 252), CellBorderStyle = TableLayoutPanelCellBorderStyle.Single, Padding = new Padding(8), Margin = Padding.Empty };
                impact.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F)); impact.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
                impact.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F)); impact.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                impact.Controls.Add(new Label { Text = "AFFECTED QUEUED TICKETS", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                impact.Controls.Add(new Label { Text = "REROUTE TO OPERATIONAL MACHINE", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 1, 0);
                var affectedTickets = new ListBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(248, 250, 252) };
                var target = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(4) };
                var reroutePanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = new Padding(4) };
                reroutePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); reroutePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                var previewLabel = new Label { Text = "Select a machine to load its queued tickets.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
                reroutePanel.Controls.Add(target, 0, 0); reroutePanel.Controls.Add(previewLabel, 0, 1);
                impact.Controls.Add(affectedTickets, 0, 1); impact.Controls.Add(reroutePanel, 1, 1);
                body.Controls.Add(impact, 0, 3);

                var preview = new ReroutePreviewDto();
                var previewLoaded = false;
                Action loadPreview = delegate
                {
                    if (dialog.IsDisposed || machine.IsDisposed || affectedTickets.IsDisposed || target.IsDisposed || previewLabel.IsDisposed) return;
                    var selectedMachine = machine.SelectedItem as BranchEquipmentDto;
                    affectedTickets.Items.Clear();
                    target.DataSource = null;
                    target.Items.Clear();
                    target.Enabled = false;
                    previewLoaded = false;
                    if (selectedMachine == null || selectedMachine.EquipmentId <= 0)
                    {
                        previewLabel.Text = "Select a machine to load its queued tickets.";
                        return;
                    }
                    try
                    {
                        preview = ApiGet<ReroutePreviewDto>("api/branchmanager/equipment/reroute-preview?equipment=" + Uri.EscapeDataString(selectedMachine.EquipmentName)) ?? new ReroutePreviewDto();
                        previewLoaded = true;
                        if (preview.QueuedTicketNumbers != null) foreach (var ticket in preview.QueuedTicketNumbers) affectedTickets.Items.Add(ticket);
                        previewLabel.Text = preview.QueuedTickets == 0 ? "No queued tickets need rerouting." : preview.QueuedTickets.ToString(CultureInfo.InvariantCulture) + " queued tickets will be rerouted.";
                        if (preview.QueuedTickets > 0)
                        {
                            target.Items.Add("Select destination machine...");
                            foreach (var destination in preview.AvailableEquipment ?? new List<string>()) target.Items.Add(destination);
                            if (target.Items.Count > 0) target.SelectedIndex = 0;
                            target.Enabled = true;
                        }
                    }
                    catch (Exception exception)
                    {
                        previewLabel.Text = "Queued-ticket preview failed: " + exception.Message;
                        previewLabel.ForeColor = Color.FromArgb(185, 28, 28);
                    }
                };
                machine.SelectedIndexChanged += delegate { loadPreview(); };
                loadPreview();

                var save = ActionButton("Save Downtime", true);
                save.Width = 138;
                save.Click += delegate
                {
                    var selectedMachine = machine.SelectedItem as BranchEquipmentDto;
                    var issueCategory = Convert.ToString(category.SelectedItem, CultureInfo.InvariantCulture);
                    if (selectedMachine == null || selectedMachine.EquipmentId <= 0 || !previewLoaded || string.IsNullOrWhiteSpace(reason.Text) || string.IsNullOrWhiteSpace(issueCategory) || issueCategory == "Select issue category...")
                    {
                        MessageBox.Show(dialog, "Select a machine and issue category, and enter the reported issue. Confirm the queued-ticket preview is loaded.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var destination = target.SelectedIndex > 0 ? Convert.ToString(target.SelectedItem, CultureInfo.InvariantCulture) : null;
                    if (preview.QueuedTickets > 0 && string.IsNullOrWhiteSpace(destination))
                    {
                        MessageBox.Show(dialog, "Select an operational machine for the affected queued tickets.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    try
                    {
                        ApiPost<BranchMutationDto>("api/branchmanager/equipment/downtime", new { EquipmentName = selectedMachine.EquipmentName, Status = Convert.ToString(status.SelectedItem, CultureInfo.InvariantCulture), IssueCategory = issueCategory, Reason = reason.Text.Trim(), TargetEquipment = destination });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, exception.Message, "Downtime error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Width = 90; cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
                dialog.Controls.Add(body); dialog.Controls.Add(save); dialog.Controls.Add(cancel);
                PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Log Machine Downtime", "Record the issue, review affected queued tickets, and reroute work safely.");
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadEquipment();
            }
        }

        private void UpdateIncident()
        {
            var incident = selected;
            if (incident == null || !IsActiveIncident(incident) || IsDisposed) return;
            using (var dialog = new Form { Text = "Update Machine Incident", ClientSize = new Size(760, 420), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false })
            {
                var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(14), BackColor = Color.FromArgb(248, 250, 252), Margin = Padding.Empty };
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); body.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                var status = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(2) };
                status.Items.AddRange(new object[] { "Maintenance", "Down" }); status.SelectedItem = incident.MachineStatus == "Down" ? "Down" : "Maintenance";
                var category = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 60, Margin = new Padding(2) };
                category.Text = incident.IssueCategory ?? string.Empty;
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(category, "Enter issue category...");
                var reason = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Multiline = true, MaxLength = 250, Margin = new Padding(2) };
                reason.Text = incident.ReportedIssue ?? string.Empty;
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(reason, "Enter updated incident details...");
                body.Controls.Add(CreateField("INCIDENT STATUS", status), 0, 0);
                body.Controls.Add(CreateField("ISSUE CATEGORY", category), 0, 1);
                body.Controls.Add(CreateField("REPORTED ISSUE / REASON", reason), 0, 2);
                var save = ActionButton("Save Update", true); save.Width = 120;
                save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(category.Text) || string.IsNullOrWhiteSpace(reason.Text))
                    {
                        MessageBox.Show(dialog, "Enter an issue category and reported issue.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    try
                    {
                        ApiPut<BranchMutationDto>("api/branchmanager/equipment/" + incident.EquipmentId.ToString(CultureInfo.InvariantCulture) + "/incident", new { Status = Convert.ToString(status.SelectedItem, CultureInfo.InvariantCulture), IssueCategory = category.Text.Trim(), Reason = reason.Text.Trim() });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, exception.Message, "Incident update error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Width = 90; cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
                dialog.Controls.Add(body); dialog.Controls.Add(save); dialog.Controls.Add(cancel);
                PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Update Incident", incident.IncidentId + " · " + incident.MachineName);
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadEquipment();
            }
        }

        private void MarkResolved()
        {
            var incident = selected;
            if (incident == null || !IsActiveIncident(incident) || IsDisposed) return;
            using (var dialog = new Form { Text = "Resolve Machine Incident", ClientSize = new Size(700, 360), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false })
            {
                var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(14), BackColor = Color.FromArgb(248, 250, 252), Margin = Padding.Empty };
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                body.Controls.Add(new Label { Text = "Add a recovery note to close " + incident.IncidentId + " and restore " + incident.MachineName + " to Operational.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 9F), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                var note = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Multiline = true, MaxLength = 300, Margin = new Padding(2) };
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(note, "Enter recovery actions, repair results, or follow-up...");
                body.Controls.Add(CreateField("RECOVERY NOTE", note), 0, 1);
                var save = ActionButton("Resolve Incident", true); save.Width = 144;
                save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(note.Text))
                    {
                        MessageBox.Show(dialog, "A recovery note is required before resolving the incident.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    try
                    {
                        ApiPost<BranchMutationDto>("api/branchmanager/equipment/operational", new { EquipmentName = incident.MachineName, RecoveryNote = note.Text.Trim() });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, exception.Message, "Recovery error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Width = 90; cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
                dialog.Controls.Add(body); dialog.Controls.Add(save); dialog.Controls.Add(cancel);
                PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Resolve Machine Incident", "A recovery note is required; the resolution timestamp is recorded automatically.");
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadEquipment();
            }
        }

        private static Control CreateField(string title, Control input)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(4, 1, 4, 1), Padding = Padding.Empty };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F)); field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 0);
            input.Dock = DockStyle.Fill;
            field.Controls.Add(input, 0, 1);
            return field;
        }

        private void RunDialogSafely(string errorMessage, Action openDialog)
        {
            try
            {
                if (IsDisposed || Disposing) return;
                openDialog();
            }
            catch (Exception exception)
            {
                var message = errorMessage + " " + exception.Message;
                if (IsDisposed || Disposing) MessageBox.Show(message, "Machine downtime", MessageBoxButtons.OK, MessageBoxIcon.Error);
                else MessageBox.Show(this, message, "Machine downtime", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool IsActiveIncident(BranchEquipmentIncidentDto incident)
        {
            return incident != null && !string.Equals(incident.IncidentStatus, "Resolved", StringComparison.OrdinalIgnoreCase);
        }

        private static Tuple<Color, Color> IncidentStatusColors(string status)
        {
            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Operational", StringComparison.OrdinalIgnoreCase))
                return Tuple.Create(Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61));
            if (string.Equals(status, "In repair", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Maintenance", StringComparison.OrdinalIgnoreCase))
                return Tuple.Create(Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9));
            return Tuple.Create(Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28));
        }

        private static string FormatDuration(BranchEquipmentIncidentDto incident)
        {
            var end = incident.ResolvedAt ?? DateTime.UtcNow;
            var minutes = Math.Max(0, (int)(end - incident.StartedAt).TotalMinutes);
            var days = minutes / 1440;
            var hours = minutes % 1440 / 60;
            var remainingMinutes = minutes % 60;
            if (days > 0) return days.ToString(CultureInfo.InvariantCulture) + "d " + hours.ToString(CultureInfo.InvariantCulture) + "h";
            if (hours > 0) return hours.ToString(CultureInfo.InvariantCulture) + "h " + remainingMinutes.ToString(CultureInfo.InvariantCulture) + "m";
            return remainingMinutes.ToString(CultureInfo.InvariantCulture) + "m";
        }

        private static GraphicsPath RoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public sealed class ReroutePreviewDto
        {
            public int QueuedTickets { get; set; }
            public List<string> QueuedTicketNumbers { get; set; }
            public List<string> AvailableEquipment { get; set; }
        }

        private sealed class IncidentGridRow
        {
            public BranchEquipmentIncidentDto Incident { get; private set; }
            public string MachineIncident { get { return Incident.MachineName + " · " + Incident.IncidentId; } }
            public string Started { get { return Incident.StartedAt.ToLocalTime().ToString("dd MMM HH:mm", CultureInfo.CurrentCulture); } }
            public string Duration { get { return FormatDuration(Incident); } }
            public string Impact { get { return Incident.AffectedTicketCount.ToString(CultureInfo.InvariantCulture) + " tickets"; } }
            public string Status { get { return Incident.IncidentStatus; } }
            public IncidentGridRow(BranchEquipmentIncidentDto incident) { Incident = incident; }
        }
    }
}