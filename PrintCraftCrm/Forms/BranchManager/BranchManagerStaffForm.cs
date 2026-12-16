using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerStaffForm : BranchManagerPageForm
    {
        private DataGridView staffGrid;
        private TextBox search;
        private ComboBox statusFilter;
        private DateTimePicker fromDateFilter;
        private DateTimePicker toDateFilter;
        private bool syncingDateRange;
        private Label rosterSubtitle;
        private Label detailName;
        private Label detailRole;
        private Label detailCode;
        private Label detailStatus;
        private Label completedValue;
        private Label onTimeValue;
        private Label averageValue;
        private Label fastestValue;
        private Label reworkValue;
        private Label latestNoteText;
        private Label latestNoteMeta;
        private Button noteButton;
        private int selectedId;
        private string activeRoleTab = "All Staff";
        private readonly List<Button> roleTabs = new List<Button>();
        private System.Windows.Forms.Timer performanceRefreshTimer;
        private bool performanceRefreshInProgress;
        private bool performanceRefreshPending;
        private bool performanceRefreshErrorDisplayed;
        private bool applyingStaffRows;

        public BranchManagerStaffForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Staff & Performance")
        {
            BuildPage();
            LoadStaff();
            BranchManagerPageForm.PerformanceDataChanged += HandlePerformanceDataChanged;
            performanceRefreshTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            performanceRefreshTimer.Tick += async delegate { await RefreshStaffAsync(); };
            VisibleChanged += delegate { if (Visible) performanceRefreshTimer.Start(); else performanceRefreshTimer.Stop(); };
            Shown += delegate { performanceRefreshTimer.Start(); };
            FormClosed += delegate
            {
                BranchManagerPageForm.PerformanceDataChanged -= HandlePerformanceDataChanged;
                performanceRefreshTimer.Stop();
                performanceRefreshTimer.Dispose();
            };
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(BuildStaffHeading(), 0, 0);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            var roster = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Padding = new Padding(14), Margin = new Padding(0, 0, 12, 0) };
            roster.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            roster.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            roster.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            roster.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            roster.Controls.Add(BuildRosterHeader(), 0, 0);

            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (var role in new[] { "All Staff", "Front Desk", "Production" })
            {
                var tab = new Button { Width = 112, Height = 36, Text = string.Empty, Tag = role, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Navy, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0), UseMnemonic = false };
                tab.FlatAppearance.BorderSize = 0;
                tab.Paint += PaintRoleTab;
                tab.Click += delegate { activeRoleTab = role; UpdateRoleTabs(); LoadStaff(); };
                roleTabs.Add(tab);
                tabs.Controls.Add(tab);
            }
            roster.Controls.Add(tabs, 0, 1);

            var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138F));
            search = new TextBox { Dock = DockStyle.Fill, Height = 36, Font = new Font("Segoe UI", 9.5F), ForeColor = Navy, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 2, 8, 2) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(search, "Search staff name or role...");
            search.TextChanged += delegate { LoadStaff(); };
            statusFilter = new ComboBox { Dock = DockStyle.Fill, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 2, 0, 2) };
            statusFilter.Items.AddRange(new object[] { "All statuses", "Active", "On shift", "Archived" });
            statusFilter.SelectedIndex = 0;
            statusFilter.SelectedIndexChanged += delegate { LoadStaff(); };
            toolbar.Controls.Add(search, 0, 0);
            toolbar.Controls.Add(statusFilter, 1, 0);
            roster.Controls.Add(toolbar, 0, 2);

            staffGrid = CreateGrid();
            staffGrid.AutoGenerateColumns = false;
            staffGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            staffGrid.RowTemplate.Height = 42;
            staffGrid.ColumnHeadersHeight = 38;
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "StaffUserId", Visible = false });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "FullName", HeaderText = "STAFF NAME", FillWeight = 122, MinimumWidth = 105 });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RoleName", HeaderText = "ROLE", FillWeight = 76, MinimumWidth = 78 });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OrdersHandled", HeaderText = "JOBS HANDLED", FillWeight = 65, MinimumWidth = 68, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TurnaroundRate", HeaderText = "ON-TIME %", FillWeight = 68, MinimumWidth = 68, DefaultCellStyle = new DataGridViewCellStyle { Format = "N1", Alignment = DataGridViewContentAlignment.MiddleCenter } });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "IsActive", HeaderText = "STATUS", FillWeight = 65, MinimumWidth = 72 });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Actions", HeaderText = "ACTIONS", FillWeight = 116, MinimumWidth = 116, SortMode = DataGridViewColumnSortMode.NotSortable });
            staffGrid.CellFormatting += FormatStaffCells;
            staffGrid.CellPainting += PaintStaffCells;
            staffGrid.SelectionChanged += delegate { if (!applyingStaffRows) ShowSelected(); };
            staffGrid.CellMouseClick += StaffCellClick;
            roster.Controls.Add(staffGrid, 0, 3);
            body.Controls.Add(Card(roster, Padding.Empty), 0, 0);
            body.Controls.Add(BuildOperatorCard(), 1, 0);
            layout.Controls.Add(body, 0, 1);
            PageHostPanel.Controls.Add(layout);
            UpdateRoleTabs();
        }

        private Control BuildStaffHeading()
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = "Staff & Performance", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            var headingSubtitle = new Label { Text = "Support your team, review performance, and capture shift context.", AutoSize = false, Location = new Point(1, 54), Size = new Size(600, 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false };
            heading.Controls.Add(headingSubtitle);
            var dateFilters = new Panel { Size = new Size(420, 36), Location = new Point(0, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Canvas };
            dateFilters.Controls.Add(new Label { Text = "From", Location = new Point(0, 0), Size = new Size(36, 36), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            fromDateFilter = CreateDateFilter(); fromDateFilter.Location = new Point(38, 0);
            dateFilters.Controls.Add(fromDateFilter);
            dateFilters.Controls.Add(new Label { Text = "To", Location = new Point(176, 0), Size = new Size(24, 36), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            toDateFilter = CreateDateFilter(); toDateFilter.Location = new Point(202, 0);
            dateFilters.Controls.Add(toDateFilter);
            var resetDateRange = new LinkLabel { Text = "Reset / Today", AutoSize = true, Location = new Point(340, 9), LinkColor = Orange, ActiveLinkColor = Color.FromArgb(234, 88, 12), Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false };
            resetDateRange.LinkClicked += delegate
            {
                syncingDateRange = true;
                fromDateFilter.Value = toDateFilter.Value = DateTime.Today;
                syncingDateRange = false;
                LoadStaff();
            };
            dateFilters.Controls.Add(resetDateRange);
            var today = DateTime.Today;
            fromDateFilter.Value = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            toDateFilter.Value = today;
            fromDateFilter.ValueChanged += DateRangeChanged;
            toDateFilter.ValueChanged += DateRangeChanged;
            heading.Controls.Add(dateFilters);
            heading.Resize += delegate { dateFilters.Left = heading.ClientSize.Width - dateFilters.Width; headingSubtitle.Width = Math.Max(0, dateFilters.Left - headingSubtitle.Left - 8); };
            return heading;
        }

        private static DateTimePicker CreateDateFilter()
        {
            return new DateTimePicker { Width = 130, Height = 36, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 9F), AutoSize = false, Margin = Padding.Empty };
        }

        private void DateRangeChanged(object sender, EventArgs e)
        {
            if (syncingDateRange) return;
            syncingDateRange = true;
            if (fromDateFilter.Value.Date > toDateFilter.Value.Date)
            {
                if (ReferenceEquals(sender, fromDateFilter)) toDateFilter.Value = fromDateFilter.Value.Date;
                else fromDateFilter.Value = toDateFilter.Value.Date;
            }
            syncingDateRange = false;
            LoadStaff();
        }

        private Control BuildRosterHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "Branch roster", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            rosterSubtitle = new Label { Text = "0 staff members · This week", AutoSize = false, Location = new Point(0, 23), Size = new Size(240, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false };
            header.Controls.Add(rosterSubtitle);
            var add = ActionButton("+ Add Staff", true);
            add.Size = new Size(122, 34);
            add.Location = new Point(0, 4);
            add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            add.Margin = Padding.Empty;
            add.Click += delegate { EditStaff(null); };
            header.Controls.Add(add);
            header.Resize += delegate { add.Left = header.ClientSize.Width - add.Width; };
            return header;
        }

        private Control BuildOperatorCard()
        {
            var details = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = Color.White, Padding = new Padding(16), Margin = Padding.Empty };
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 145F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));

            var titlePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            titlePanel.Controls.Add(new Label { Text = "Operator Performance Card", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            detailRole = new Label { Text = "Selected staff · Role", AutoSize = false, Location = new Point(0, 24), Size = new Size(280, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false };
            titlePanel.Controls.Add(detailRole);
            details.Controls.Add(titlePanel, 0, 0);

            var identity = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            detailName = new Label { Text = "Select a staff member", AutoSize = false, Location = new Point(0, 0), Size = new Size(250, 32), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
            detailStatus = new Label { Text = "", AutoSize = false, Size = new Size(74, 24), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Visible = false, Tag = "StaffStatusPill" };
            detailStatus.Paint += delegate(object sender, PaintEventArgs e) { PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, new Rectangle(0, 0, detailStatus.Width - 1, detailStatus.Height - 1), detailStatus.Text, detailStatus.Font, detailStatus.BackColor, detailStatus.ForeColor); };
            identity.Controls.Add(detailName);
            detailCode = new Label { Text = string.Empty, AutoSize = false, Location = new Point(0, 34), Size = new Size(280, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false };
            identity.Controls.Add(detailCode);
            identity.Controls.Add(detailStatus);
            identity.Resize += delegate { detailStatus.Location = new Point(Math.Max(0, identity.ClientSize.Width - detailStatus.Width), 4); detailName.Width = Math.Max(0, detailStatus.Left - 8); detailCode.Width = identity.ClientSize.Width; };
            details.Controls.Add(identity, 0, 1);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 63F));
            metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37F));
            for (var index = 0; index < 5; index++) metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
            completedValue = AddMetricRow(metrics, "Jobs handled", 0);
            onTimeValue = AddMetricRow(metrics, "On-time completion", 1, Color.FromArgb(22, 163, 74));
            averageValue = AddMetricRow(metrics, "Average turnaround", 2);
            fastestValue = AddMetricRow(metrics, "Fastest turnaround", 3);
            reworkValue = AddMetricRow(metrics, "Rework rate", 4);
            details.Controls.Add(metrics, 0, 2);

            var noteCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(12), Margin = Padding.Empty };
            noteCard.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, noteCard.Width - 1, noteCard.Height - 1); };
            noteCard.Controls.Add(new Label { Text = "LATEST SHIFT NOTE", Dock = DockStyle.Top, Height = 18, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            latestNoteText = new Label { Text = "No shift note recorded.", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F), AutoEllipsis = true, UseMnemonic = false, Padding = new Padding(0, 3, 0, 2) };
            latestNoteMeta = new Label { Text = string.Empty, Dock = DockStyle.Bottom, Height = 18, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true, UseMnemonic = false };
            noteCard.Controls.Add(latestNoteText);
            noteCard.Controls.Add(latestNoteMeta);
            details.Controls.Add(noteCard, 0, 3);

            noteButton = ActionButton("+ Log Shift Note", true);
            noteButton.Dock = DockStyle.Fill;
            noteButton.Margin = Padding.Empty;
            noteButton.Enabled = false;
            noteButton.Click += delegate { LogShiftNote(); };
            details.Controls.Add(noteButton, 0, 4);
            details.Controls.Add(new Label { Text = "Performance is based on completed branch tickets.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false }, 0, 5);
            return Card(details, Padding.Empty);
        }

        private static Label AddMetricRow(TableLayoutPanel layout, string title, int row, Color? valueColor = null)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            panel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1); };
            panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Left, Width = 180, ForeColor = Blue, Font = new Font("Segoe UI", 9F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false });
            var value = new Label { Text = "—", Dock = DockStyle.Fill, ForeColor = valueColor ?? Navy, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true, UseMnemonic = false };
            panel.Controls.Add(value);
            layout.Controls.Add(panel, 0, row);
            layout.SetColumnSpan(panel, 2);
            return value;
        }

        private void PaintRoleTab(object sender, PaintEventArgs e)
        {
            var tab = (Button)sender;
            var active = string.Equals(Convert.ToString(tab.Tag), activeRoleTab, StringComparison.Ordinal);
            e.Graphics.Clear(Color.White);
            var textBounds = new Rectangle(2, 0, Math.Max(0, tab.Width - 4), tab.Height - 3);
            using (var font = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, Convert.ToString(tab.Tag), font, textBounds, active ? Navy : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (active) using (var brush = new SolidBrush(Navy)) e.Graphics.FillRectangle(brush, 8, tab.Height - 3, tab.Width - 16, 3);
        }

        private void UpdateRoleTabs()
        {
            foreach (var tab in roleTabs) tab.Invalidate();
        }

        private void FormatStaffCells(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (staffGrid.Columns[e.ColumnIndex].DataPropertyName == "RoleName")
            {
                e.Value = DisplayRole(Convert.ToString(e.Value));
                e.FormattingApplied = true;
                return;
            }
            if (staffGrid.Columns[e.ColumnIndex].Name != "Status") return;
            var staff = staffGrid.Rows[e.RowIndex].DataBoundItem as BranchStaffDto;
            if (staff == null) return;
            e.Value = staff.IsArchived ? "Archived" : staff.IsActive ? "Active" : "Inactive";
            e.FormattingApplied = true;
        }

        private void PaintStaffCells(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var columnName = staffGrid.Columns[e.ColumnIndex].Name;
            if (columnName != "Status" && columnName != "Actions") return;
            var staff = staffGrid.Rows[e.RowIndex].DataBoundItem as BranchStaffDto;
            if (staff == null) return;
            e.PaintBackground(e.CellBounds, true);
            if (columnName == "Status")
            {
                var text = StaffStatusText(staff);
                var fill = staff.IsArchived ? Color.FromArgb(241, 245, 249) : staff.IsActive ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
                var fore = staff.IsArchived ? Muted : staff.IsActive ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
                int textWidth;
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) textWidth = TextRenderer.MeasureText(text, font).Width;
                var width = Math.Min(e.CellBounds.Width - 8, textWidth + 18);
                var bounds = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - width) / 2, e.CellBounds.Y + (e.CellBounds.Height - 23) / 2, width, 23);
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold))
                    PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, bounds, text, font, fill, fore);
            }
            else
            {
                var bounds = GetActionBounds(e.CellBounds, staff.IsArchived);
                DrawActionButton(e.Graphics, bounds.Edit, "Edit", Color.White, Blue, Border);
                DrawActionButton(e.Graphics, bounds.Archive, staff.IsArchived ? "Restore" : "Archive", staff.IsArchived ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 242, 242), staff.IsArchived ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28), staff.IsArchived ? Color.FromArgb(187, 247, 208) : Color.FromArgb(254, 202, 202));
            }
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
            e.Handled = true;
        }

        private static void DrawActionButton(Graphics graphics, Rectangle bounds, string text, Color fill, Color fore, Color border)
        {
            using (var path = PrintCraftCrm.UI.SaaSThemeHelper.RoundedPath(bounds, 6))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }
            using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                TextRenderer.DrawText(graphics, text, font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private static StaffActionBounds GetActionBounds(Rectangle cellBounds, bool archived)
        {
            const int editWidth = 42;
            const int gap = 4;
            var archiveWidth = archived ? 58 : 54;
            var totalWidth = editWidth + gap + archiveWidth;
            var left = cellBounds.X + Math.Max(2, (cellBounds.Width - totalWidth) / 2);
            var top = cellBounds.Y + (cellBounds.Height - 26) / 2;
            return new StaffActionBounds(new Rectangle(left, top, editWidth, 26), new Rectangle(left + editWidth + gap, top, archiveWidth, 26));
        }

        private void LoadStaff()
        {
            if (staffGrid == null || fromDateFilter == null || toDateFilter == null || statusFilter == null) return;
            try
            {
                ApplyStaffRows(ApiGet<List<BranchStaffDto>>(BuildStaffPath()) ?? new List<BranchStaffDto>(), true);
            }
            catch (Exception exception) { ShowPageError("Branch staff could not be loaded.", exception); }
        }

        private string BuildStaffPath()
        {
            var status = Convert.ToString(statusFilter.SelectedItem) ?? "All statuses";
            return "api/branchmanager/staff?search=" + Uri.EscapeDataString(search == null ? string.Empty : search.Text.Trim()) +
                "&fromDate=" + Uri.EscapeDataString(fromDateFilter.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) +
                "&toDate=" + Uri.EscapeDataString(toDateFilter.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) + "&status=" + Uri.EscapeDataString(status);
        }

        private async Task RefreshStaffAsync()
        {
            if (!Visible || IsDisposed || staffGrid == null) return;
            if (performanceRefreshInProgress)
            {
                performanceRefreshPending = true;
                return;
            }
            performanceRefreshInProgress = true;
            try
            {
                var path = BuildStaffPath();
                var rows = await Task.Run(() => ApiGet<List<BranchStaffDto>>(path) ?? new List<BranchStaffDto>());
                if (!IsDisposed && Visible)
                {
                    ApplyStaffRows(rows, false);
                    performanceRefreshErrorDisplayed = false;
                }
            }
            catch (Exception exception)
            {
                if (!performanceRefreshErrorDisplayed && !IsDisposed && Visible)
                {
                    ShowPageError("Branch staff could not be refreshed.", exception);
                    performanceRefreshErrorDisplayed = true;
                }
            }
            finally
            {
                performanceRefreshInProgress = false;
                var refreshAgain = performanceRefreshPending && Visible && !IsDisposed;
                performanceRefreshPending = false;
                if (refreshAgain) await RefreshStaffAsync();
            }
        }

        private void ApplyStaffRows(List<BranchStaffDto> rows, bool refreshShiftNote)
        {
            var filtered = new List<BranchStaffDto>();
            foreach (var row in rows)
            {
                var role = row.RoleName ?? string.Empty;
                if (activeRoleTab == "Front Desk" && role != "Front Desk" && role != "FrontDesk") continue;
                if (activeRoleTab == "Production" && role != "Production") continue;
                filtered.Add(row);
            }
            applyingStaffRows = true;
            try
            {
                staffGrid.DataSource = filtered;
                rosterSubtitle.Text = filtered.Count.ToString("N0", CultureInfo.CurrentCulture) + " staff members · " + fromDateFilter.Value.ToString("dd MMM yyyy", CultureInfo.CurrentCulture) + " – " + toDateFilter.Value.ToString("dd MMM yyyy", CultureInfo.CurrentCulture);
                if (filtered.Count > 0)
                {
                    var selectedIndex = filtered.FindIndex(row => row.StaffUserId == selectedId);
                    if (selectedIndex < 0) selectedIndex = 0;
                    foreach (DataGridViewCell cell in staffGrid.Rows[selectedIndex].Cells)
                        if (cell.Visible) { staffGrid.CurrentCell = cell; break; }
                    staffGrid.Rows[selectedIndex].Selected = true;
                    ShowSelected(refreshShiftNote);
                }
                else ClearDetails();
            }
            finally { applyingStaffRows = false; }
        }

        private async void HandlePerformanceDataChanged(object sender, EventArgs e)
        {
            if (IsDisposed || !Visible) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(delegate { HandlePerformanceDataChanged(sender, e); }));
                return;
            }
            await RefreshStaffAsync();
        }

        private BranchStaffDto SelectedStaff()
        {
            return staffGrid.CurrentRow == null ? null : staffGrid.CurrentRow.DataBoundItem as BranchStaffDto;
        }

        private void ShowSelected(bool refreshShiftNote = true)
        {
            var staff = SelectedStaff();
            if (staff == null) { ClearDetails(); return; }
            selectedId = staff.StaffUserId;
            detailName.Text = string.IsNullOrWhiteSpace(staff.FullName) ? staff.Username : staff.FullName;
            detailRole.Text = "Selected staff · " + DisplayRole(staff.RoleName);
            detailCode.Text = "STF-" + staff.StaffUserId.ToString("000", CultureInfo.InvariantCulture) + " · " + DisplayRole(staff.RoleName);
            detailStatus.Text = StaffStatusText(staff);
            detailStatus.BackColor = staff.IsArchived ? Color.FromArgb(241, 245, 249) : staff.IsActive ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
            detailStatus.ForeColor = staff.IsArchived ? Muted : staff.IsActive ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
            detailStatus.Visible = true;
            noteButton.Enabled = !staff.IsArchived;
            completedValue.Text = staff.OrdersHandled.ToString("N0", CultureInfo.CurrentCulture) + " jobs";
            onTimeValue.Text = staff.CompletedJobs > 0 ? staff.TurnaroundRate.ToString("N1", CultureInfo.CurrentCulture) + "%" : "—";
            averageValue.Text = staff.CompletedJobs > 0 ? Duration((double)staff.AverageTurnaroundMinutes) : "—";
            fastestValue.Text = staff.CompletedJobs > 0 ? Duration(staff.FastestTurnaroundMinutes) : "—";
            reworkValue.Text = staff.OrdersHandled > 0 ? staff.ReworkRate.ToString("N1", CultureInfo.CurrentCulture) + "%" : "—";
            if (!refreshShiftNote) return;
            try
            {
                var note = ApiGet<BranchShiftNoteDto>("api/branchmanager/staff/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/shift-note");
                if (note == null)
                {
                    latestNoteText.Text = "No shift note recorded.";
                    latestNoteMeta.Text = string.Empty;
                }
                else
                {
                    latestNoteText.Text = string.IsNullOrWhiteSpace(note.Details) ? "No note details recorded." : note.Details;
                    var category = string.IsNullOrWhiteSpace(note.Category) ? string.Empty : note.Category + " · ";
                    var shiftDate = note.ShiftDate.HasValue ? "Shift " + note.ShiftDate.Value.ToString("dd MMM", CultureInfo.CurrentCulture) + " · " : string.Empty;
                    latestNoteMeta.Text = category + shiftDate + "By " + note.Username + " · " + note.CreatedAt.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture);
                }
            }
            catch (Exception exception)
            {
                latestNoteText.Text = "The latest shift note could not be loaded.";
                latestNoteMeta.Text = exception.Message;
            }
        }

        private void ClearDetails()
        {
            selectedId = 0;
            if (detailName == null) return;
            detailName.Text = "Select a staff member";
            detailRole.Text = "Selected staff · Role";
            detailCode.Text = string.Empty;
            detailStatus.Visible = false;
            completedValue.Text = onTimeValue.Text = averageValue.Text = fastestValue.Text = reworkValue.Text = "—";
            latestNoteText.Text = "Select a staff member to view shift context.";
            latestNoteMeta.Text = string.Empty;
            noteButton.Enabled = false;
        }

        private static string Duration(double minutes)
        {
            if (minutes < 0) return "—";
            var value = TimeSpan.FromMinutes(minutes);
            return value.TotalHours >= 1 ? ((int)value.TotalHours).ToString("N0", CultureInfo.CurrentCulture) + "h " + value.Minutes.ToString("00", CultureInfo.CurrentCulture) + "m" : value.Minutes.ToString("N0", CultureInfo.CurrentCulture) + "m";
        }

        private void StaffCellClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || staffGrid.Columns[e.ColumnIndex].Name != "Actions") return;
            var staff = staffGrid.Rows[e.RowIndex].DataBoundItem as BranchStaffDto;
            if (staff == null) return;
            var bounds = GetActionBounds(staffGrid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false), staff.IsArchived);
            var point = new Point(e.X + staffGrid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false).X, e.Y + staffGrid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false).Y);
            if (bounds.Edit.Contains(point)) EditStaff(staff);
            else if (bounds.Archive.Contains(point)) SetArchived(staff, !staff.IsArchived);
        }

        private void SetArchived(BranchStaffDto staff, bool archived)
        {
            if (staff == null) return;
            if (archived && MessageBox.Show(this, "Archive " + staff.FullName + "? This account will no longer be able to sign in. You can restore it later.", "Archive staff", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPut<BranchMutationDto>("api/branchmanager/staff/" + staff.StaffUserId.ToString(CultureInfo.InvariantCulture) + "/archive", new { Archived = archived });
                LoadStaff();
            }
            catch (Exception exception) { ShowPageError("Staff archive status could not be changed.", exception); }
        }

        private void EditStaff(BranchStaffDto staff)
        {
            var editing = staff != null;
            using (var dialog = new Form { Text = editing ? "Edit Branch Staff" : "Add Branch Staff", ClientSize = new Size(760, 500), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, BackColor = Color.White, Font = new Font("Segoe UI", 9.5F), AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Margin = Padding.Empty };
                card.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1); };
                var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, BackColor = card.BackColor, Margin = Padding.Empty, Padding = new Padding(24, 12, 24, 12) };
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                for (var index = 0; index < 4; index++) fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));

                var username = CreateTextField("Username", editing ? staff.Username : string.Empty, "Enter username...");
                var role = CreateComboField("Role", new[] { "Front Desk", "Production" }, editing ? DisplayRole(staff.RoleName) : "Front Desk");
                var firstName = CreateTextField("First Name", editing ? staff.FirstName : string.Empty, "Enter first name...");
                var lastName = CreateTextField("Last Name", editing ? staff.LastName : string.Empty, "Enter last name...");
                var email = CreateTextField("Email Address", editing ? staff.EmailAddress : string.Empty, "Enter email address...");
                var password = CreateTextField("Password", string.Empty, editing ? "Leave blank to keep current password" : "Enter password...");
                password.UseSystemPasswordChar = true;
                var statusValue = editing && staff.IsOnShift ? "On shift" : editing && !staff.IsActive ? "Inactive" : "Active";
                var status = CreateComboField("Status", new[] { "Active", "On shift", "Inactive" }, statusValue);
                fields.Controls.Add(CreateStaffField("Username", username, new Padding(0, 0, 12, 0)), 0, 0);
                fields.Controls.Add(CreateStaffField("Role", role, new Padding(12, 0, 0, 0)), 1, 0);
                fields.Controls.Add(CreateStaffField("First Name", firstName, new Padding(0, 0, 12, 0)), 0, 1);
                fields.Controls.Add(CreateStaffField("Last Name", lastName, new Padding(12, 0, 0, 0)), 1, 1);
                fields.Controls.Add(CreateStaffField("Email Address", email, new Padding(0, 0, 12, 0)), 0, 2);
                fields.Controls.Add(CreateStaffField("Password", password, new Padding(12, 0, 0, 0)), 1, 2);
                fields.Controls.Add(CreateStaffField("Status", status, new Padding(12, 0, 0, 0)), 1, 3);
                card.Controls.Add(fields);
                dialog.Controls.Add(card);

                var cancel = ActionButton("Cancel", false);
                cancel.Size = new Size(96, 38);
                cancel.DialogResult = DialogResult.Cancel;
                var save = ActionButton(editing ? "Save Staff" : "Add Staff", true);
                save.Size = new Size(124, 38);
                save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(username.Text) || string.IsNullOrWhiteSpace(firstName.Text) || string.IsNullOrWhiteSpace(lastName.Text) || role.SelectedItem == null || (!editing && string.IsNullOrWhiteSpace(password.Text)))
                    {
                        MessageBox.Show(dialog, "Enter a username, first and last name, role and password for new accounts.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    try
                    {
                        var selectedStatus = Convert.ToString(status.SelectedItem);
                        var payload = new { Username = username.Text.Trim(), FirstName = firstName.Text.Trim(), LastName = lastName.Text.Trim(), RoleName = Convert.ToString(role.SelectedItem), IsActive = !string.Equals(selectedStatus, "Inactive", StringComparison.Ordinal), IsOnShift = string.Equals(selectedStatus, "On shift", StringComparison.Ordinal), Password = password.Text, EmailAddress = email.Text.Trim() };
                        if (editing) ApiPut<BranchMutationDto>("api/branchmanager/staff/" + staff.StaffUserId.ToString(CultureInfo.InvariantCulture), payload);
                        else ApiPost<BranchMutationDto>("api/branchmanager/staff", payload);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The staff account could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dialog.Controls.Add(cancel);
                dialog.Controls.Add(save);
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, editing ? "Edit Branch Staff" : "Add Branch Staff", "Manage account details, role, access, and branch assignment.");
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadStaff();
            }
        }

        private static TextBox CreateTextField(string label, string value, string placeholder)
        {
            var box = new TextBox { Dock = DockStyle.Fill, Text = value ?? string.Empty, Font = new Font("Segoe UI", 9.5F), ForeColor = Navy, BorderStyle = BorderStyle.FixedSingle, MaxLength = label == "Password" ? 100 : label == "Username" ? 50 : 150, Margin = Padding.Empty };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(box, placeholder);
            return box;
        }

        private static ComboBox CreateComboField(string label, string[] items, string selected)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F), Margin = Padding.Empty };
            combo.Items.AddRange(items);
            combo.SelectedItem = selected;
            if (combo.SelectedIndex < 0 && combo.Items.Count > 0) combo.SelectedIndex = 0;
            return combo;
        }

        private static string StaffStatusText(BranchStaffDto staff)
        {
            if (staff.IsArchived) return "Archived";
            if (staff.IsOnShift && staff.IsActive) return "On shift";
            return staff.IsActive ? "Active" : "Inactive";
        }

        private static string DisplayRole(string role)
        {
            return string.Equals(role, "FrontDesk", StringComparison.OrdinalIgnoreCase) ? "Front Desk" : string.IsNullOrWhiteSpace(role) ? "Role" : role;
        }

        private static Control CreateStaffField(string label, Control input, Padding padding)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.FromArgb(248, 250, 252), Margin = Padding.Empty, Padding = padding };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = label.ToUpperInvariant(), Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            input.Dock = DockStyle.Fill;
            input.Height = 36;
            field.Controls.Add(input, 0, 1);
            return field;
        }

        private void LogShiftNote()
        {
            if (selectedId <= 0) { MessageBox.Show(this, "Select a branch staff member first.", "Shift note", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var dialog = new Form { Text = "Log Shift Note", ClientSize = new Size(620, 480), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var card = new Panel { Location = new Point(24, 0), Size = new Size(570, 292), BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                card.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1); };
                var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = card.BackColor, Margin = Padding.Empty, Padding = Padding.Empty };
                fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
                fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
                fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                var date = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F), Margin = Padding.Empty };
                var category = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F), Margin = Padding.Empty };
                category.Items.AddRange(new object[] { "Coaching", "Attendance", "Recognition", "Follow-up" });
                category.SelectedIndex = 0;
                var note = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 400, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, Margin = Padding.Empty };
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(note, "Enter shift note details or follow-up action...");
                fields.Controls.Add(CreateLabeledControl("SHIFT DATE", date), 0, 0);
                fields.Controls.Add(CreateLabeledControl("CATEGORY", category), 0, 1);
                fields.Controls.Add(CreateLabeledControl("SHIFT NOTE", note), 0, 2);
                card.Controls.Add(fields);
                dialog.Controls.Add(card);

                var cancel = ActionButton("Cancel", false);
                cancel.Size = new Size(96, 38);
                cancel.DialogResult = DialogResult.Cancel;
                var save = ActionButton("Save Note", true);
                save.Size = new Size(120, 38);
                save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(note.Text)) { MessageBox.Show(dialog, "Enter a shift note.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    try
                    {
                        ApiPost<BranchMutationDto>("api/branchmanager/staff/" + selectedId.ToString(CultureInfo.InvariantCulture) + "/shift-note", new { ShiftDate = date.Value.Date, Category = Convert.ToString(category.SelectedItem), Note = note.Text.Trim() });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The shift note could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dialog.Controls.Add(cancel);
                dialog.Controls.Add(save);
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Log Shift Note", "Capture coaching, attendance, recognition, or follow-up context.");
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadStaff();
            }
        }

        private static Control CreateLabeledControl(string label, Control input)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.FromArgb(248, 250, 252), Margin = new Padding(0, 0, 0, 8), Padding = Padding.Empty };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            field.Controls.Add(input, 0, 1);
            return field;
        }

        private sealed class StaffActionBounds
        {
            public Rectangle Edit { get; private set; }
            public Rectangle Archive { get; private set; }
            public StaffActionBounds(Rectangle edit, Rectangle archive) { Edit = edit; Archive = archive; }
        }
    }
}