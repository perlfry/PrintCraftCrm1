using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminDashboardForm : SuperAdminPageForm
    {
        private readonly Label[] metricValues = new Label[4];
        private readonly Label[] metricDescriptions = new Label[4];
        private readonly StatusPillLabel[] metricStatuses = new StatusPillLabel[4];
        private readonly FrontDeskRepository repository = new FrontDeskRepository();
        private DataGridView branchGrid;
        private FlowLayoutPanel activityFeed;
        private Label branchCount;
        private ComboBox branchFilter;
        private DateTimePicker fromDate;
        private DateTimePicker toDate;
        private bool loadingFilters;
        private readonly Timer refreshTimer = new Timer { Interval = 60000 };

        public SuperAdminDashboardForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Dashboard")
        {
            BuildPage(); LoadBranches(); RefreshDashboard();
            refreshTimer.Tick += delegate { RefreshDashboard(); };
            VisibleChanged += delegate { if (Visible) refreshTimer.Start(); else refreshTimer.Stop(); };
            FormClosed += delegate { refreshTimer.Stop(); refreshTimer.Dispose(); };
        }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 126F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = PageHeading("Dashboard", "Monitor branch operations, platform health, and privileged activity.");
            branchFilter = new ComboBox { Width = 160, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F), Margin = Padding.Empty };
            fromDate = new DateTimePicker { Width = 112, Height = 36, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-29), Font = new Font("Segoe UI", 8F), Margin = Padding.Empty };
            toDate = new DateTimePicker { Width = 112, Height = 36, Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 8F), Margin = Padding.Empty };
            var filters = new FlowLayoutPanel { Width = 420, Height = 54, Location = new Point(0, 20), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            filters.Controls.Add(FilterField("Branch", branchFilter, 166)); filters.Controls.Add(FilterField("From", fromDate, 116)); filters.Controls.Add(FilterField("To", toDate, 116));
            heading.Controls.Add(filters); heading.Resize += delegate { filters.Left = Math.Max(0, heading.ClientSize.Width - filters.Width); };
            branchFilter.SelectedIndexChanged += delegate { if (!loadingFilters) RefreshDashboard(); };
            fromDate.ValueChanged += delegate { if (!loadingFilters) RefreshDashboard(); };
            toDate.ValueChanged += delegate { if (!loadingFilters) RefreshDashboard(); };
            layout.Controls.Add(heading, 0, 0);
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            var titles = new[] { "Active Branches", "Platform Transactions", "Active Subscriptions", "Security Alerts" };
            for (var i = 0; i < 4; i++) { metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F)); metrics.Controls.Add(MetricCard(titles[i], i), i, 0); }
            layout.Controls.Add(metrics, 0, 1);
            var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F)); lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            lower.Controls.Add(BuildBranchHealthCard(), 0, 0); lower.Controls.Add(BuildActivityCard(), 1, 0);
            layout.Controls.Add(lower, 0, 2); PageHost.Controls.Add(layout);
        }

        private Control MetricCard(string title, int index)
        {
            var card = Surface(); card.Margin = new Padding(0, 0, 10, 0); card.Padding = new Padding(14, 11, 12, 8);
            var titleLabel = new Label { Text = title, Location = new Point(14, 11), Size = new Size(175, 20), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true };
            metricStatuses[index] = CreateStatusPill("Loading", "Warning"); metricStatuses[index].Location = new Point(0, 10); card.Controls.Add(metricStatuses[index]);
            metricValues[index] = new Label { Text = "—", Location = new Point(13, 39), Size = new Size(220, 38), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), AutoEllipsis = true };
            metricDescriptions[index] = new Label { Text = "Loading live data...", Location = new Point(14, 82), Size = new Size(250, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true };
            card.Controls.Add(titleLabel); card.Controls.Add(metricValues[index]); card.Controls.Add(metricDescriptions[index]);
            card.Resize += delegate { LayoutMetric(card, titleLabel, metricStatuses[index], metricValues[index], metricDescriptions[index]); };
            metricStatuses[index].SizeChanged += delegate { LayoutMetric(card, titleLabel, metricStatuses[index], metricValues[index], metricDescriptions[index]); };
            LayoutMetric(card, titleLabel, metricStatuses[index], metricValues[index], metricDescriptions[index]);
            var destination = index < 2 ? "Manage Cloud Sync & DB Health" : index == 2 ? "Manage System Subscriptions" : "View Audit Logs";
            AttachClick(card, delegate { NavigateTo(destination); });
            return card;
        }

        private Control BuildBranchHealthCard()
        {
            var card = Surface(); card.Padding = new Padding(14); card.Margin = new Padding(0, 0, 8, 0);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            header.Controls.Add(new Label { Text = "Branch Health & Sync Status", Location = new Point(0, 0), Size = new Size(350, 22), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Tenant-wide replication heartbeat shared across branches.", Location = new Point(0, 25), Size = new Size(440, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true });
            branchCount = new Label { Text = "0 branches", AutoSize = true, ForeColor = Navy, BackColor = Color.FromArgb(248, 250, 252), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Padding = new Padding(8, 5, 8, 5), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            header.Controls.Add(branchCount); header.Resize += delegate { branchCount.Left = header.ClientSize.Width - branchCount.Width; };
            branchGrid = CreateGrid(); branchGrid.AutoGenerateColumns = false; branchGrid.RowTemplate.Height = 46; branchGrid.ColumnHeadersHeight = 38; branchGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            branchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BranchDisplay", HeaderText = "BRANCH", FillWeight = 26 });
            branchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OrdersDisplay", HeaderText = "ORDERS", FillWeight = 12 });
            branchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Health", HeaderText = "HEALTH", FillWeight = 16 });
            branchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "LastSyncDisplay", HeaderText = "LAST SYNC", FillWeight = 27 });
            branchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "LatencyDisplay", HeaderText = "LATENCY", FillWeight = 19 });
            branchGrid.CellPainting += PaintBranchCell;
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var showing = new Label { Text = "Showing 0 of 0 branches", Location = new Point(0, 9), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) };
            var view = ActionButton("View cloud health", false); view.Width = 142; view.Height = 32; view.Anchor = AnchorStyles.Top | AnchorStyles.Right; view.Click += delegate { NavigateTo("Manage Cloud Sync & DB Health"); };
            footer.Controls.Add(showing); footer.Controls.Add(view); footer.Resize += delegate { view.Left = footer.ClientSize.Width - view.Width; };
            branchGrid.Tag = showing; content.Controls.Add(header, 0, 0); content.Controls.Add(branchGrid, 0, 1); content.Controls.Add(footer, 0, 2); card.Controls.Add(content);
            return card;
        }

        private Control BuildActivityCard()
        {
            var card = Surface(); card.Padding = new Padding(14); card.Margin = new Padding(8, 0, 0, 0);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            header.Controls.Add(new Label { Text = "Recent SuperAdmin Actions", Location = new Point(0, 0), Size = new Size(350, 22), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true });
            header.Controls.Add(new Label { Text = "Privileged changes across the workspace.", Location = new Point(0, 25), Size = new Size(350, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true });
            activityFeed = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Padding = Padding.Empty, Margin = Padding.Empty };
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            footer.Controls.Add(new Label { Text = "All times in PHT", Location = new Point(0, 10), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            var view = ActionButton("View audit logs", false); view.Width = 132; view.Height = 32; view.Anchor = AnchorStyles.Top | AnchorStyles.Right; view.Click += delegate { NavigateTo("View Audit Logs"); };
            footer.Controls.Add(view); footer.Resize += delegate { view.Left = footer.ClientSize.Width - view.Width; };
            content.Controls.Add(header, 0, 0); content.Controls.Add(activityFeed, 0, 1); content.Controls.Add(footer, 0, 2); card.Controls.Add(content);
            return card;
        }

        private void RefreshDashboard()
        {
            try
            {
                if (toDate.Value.Date < fromDate.Value.Date) { loadingFilters = true; toDate.Value = fromDate.Value.Date; loadingFilters = false; }
                var branchId = branchFilter.SelectedValue == null ? 0 : Convert.ToInt32(branchFilter.SelectedValue);
                var data = repository.GetSuperAdminDashboardData(fromDate.Value.Date, toDate.Value.Date, branchId);
                var overview = data.Tables[0].Rows[0];
                var activeBranches = Convert.ToInt32(overview["ActiveBranches"]); var registeredBranches = Convert.ToInt32(overview["RegisteredBranches"]);
                var transactionCount = Convert.ToInt32(overview["PlatformTransactions"]); var activeSubscriptions = Convert.ToInt32(overview["ActiveSubscriptions"]);
                var renewalDue = Convert.ToInt32(overview["RenewalDue"]); var alerts = Convert.ToInt32(overview["SecurityAlerts"]);
                var branchRows = data.Tables[1].Rows.Cast<DataRow>().ToList();
                var healthy = branchRows.Count(row => string.Equals(Convert.ToString(row["Health"]), "Healthy", StringComparison.OrdinalIgnoreCase));
                metricValues[0].Text = activeBranches.ToString("N0"); metricDescriptions[0].Text = activeBranches.ToString("N0") + " of " + registeredBranches.ToString("N0") + " registered branches";
                metricStatuses[0].SetStatus(healthy == branchRows.Count && branchRows.Count > 0 ? "All online" : "Needs review", healthy == branchRows.Count && branchRows.Count > 0 ? "Healthy" : "Warning");
                metricValues[1].Text = transactionCount.ToString("N0") + " orders"; metricDescriptions[1].Text = "Across active branches in range";
                metricStatuses[1].SetStatus("Live sync", "Healthy");
                metricValues[2].Text = activeSubscriptions.ToString("N0"); metricDescriptions[2].Text = "Active branch plans";
                metricStatuses[2].SetStatus(renewalDue == 0 ? "All active" : renewalDue.ToString("N0") + " renewal due", renewalDue == 0 ? "Healthy" : "Warning");
                metricValues[3].Text = alerts.ToString("N0"); metricDescriptions[3].Text = "Open events requiring review";
                metricStatuses[3].SetStatus(alerts == 0 ? "All clear" : "Needs review", alerts == 0 ? "Healthy" : "Warning");
                var rows = branchRows.Select(row => new BranchHealthDisplayRow
                {
                    BranchDisplay = Convert.ToString(row["BranchName"]) + " · " + Convert.ToString(row["BranchCode"]),
                    OrdersDisplay = Convert.ToInt32(row["OrderCount"]).ToString("N0"),
                    Health = Convert.ToString(row["Health"]),
                    LastSyncDisplay = row.IsNull("LastSync") ? "Never" : PhtDateTime((DateTime)row["LastSync"], "dd MMM hh:mm tt"),
                    LatencyDisplay = Convert.ToInt32(row["LatencyMs"]).ToString("N0") + " ms"
                }).ToList();
                branchGrid.DataSource = rows;
                branchCount.Text = rows.Count.ToString("N0") + " branches";
                ((Label)branchGrid.Tag).Text = "Showing " + rows.Count.ToString("N0") + " of " + registeredBranches.ToString("N0") + " branches";
                LoadActivity(data.Tables[2]);
            }
            catch (Exception exception) { ShowPageError("The platform dashboard could not be loaded.", exception); }
        }

        private void LoadBranches()
        {
            try
            {
                loadingFilters = true;
                var rows = repository.GetSuperAdminBranches().Rows.Cast<DataRow>().Select(row => new BranchFilterOption { BranchId = Convert.ToInt32(row["BranchId"]), BranchName = Convert.ToString(row["BranchName"]) }).ToList();
                rows.Insert(0, new BranchFilterOption { BranchId = 0, BranchName = "All tenants & branches" });
                branchFilter.DisplayMember = "BranchName"; branchFilter.ValueMember = "BranchId"; branchFilter.DataSource = rows;
            }
            catch (Exception exception) { ShowPageError("The branch filter could not be loaded.", exception); }
            finally { loadingFilters = false; }
        }

        private static Control FilterField(string label, Control input, int width)
        {
            var field = new Panel { Width = width, Height = 54, BackColor = Canvas, Margin = new Padding(0, 0, 6, 0) };
            field.Controls.Add(new Label { Text = label, Location = new Point(0, 0), Size = new Size(width, 14), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            input.Location = new Point(0, 15); field.Controls.Add(input); return field;
        }

        private static void LayoutMetric(Control card, Control title, StatusPillLabel pill, Label value, Label description)
        {
            pill.Left = card.ClientSize.Width - pill.Width - 12;
            title.Width = Math.Max(40, pill.Left - title.Left - 8);
            value.Width = Math.Max(100, card.ClientSize.Width - 24);
            description.Width = Math.Max(100, card.ClientSize.Width - 24);
            FitMetricValue(value, value.Width);
        }

        private static void FitMetricValue(Label label, int availableWidth)
        {
            var size = 22F;
            while (size > 14F)
            {
                using (var font = new Font("Segoe UI", size, FontStyle.Bold)) if (TextRenderer.MeasureText(label.Text, font).Width <= availableWidth) break;
                size -= 1F;
            }
            if (Math.Abs(label.Font.Size - size) > 0.1F)
            {
                var previous = label.Tag as Font;
                if (previous != null) previous.Dispose();
                var current = new Font("Segoe UI", size, FontStyle.Bold);
                label.Font = current; label.Tag = current;
            }
        }

        private void LoadActivity(DataTable actions)
        {
            activityFeed.SuspendLayout(); activityFeed.Controls.Clear();
            if (actions == null || actions.Rows.Count == 0) activityFeed.Controls.Add(new Label { Text = "No privileged actions have been recorded yet.", Width = Math.Max(250, activityFeed.ClientSize.Width - 18), Height = 42, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft });
            else foreach (DataRow item in actions.Rows)
            {
                var row = new Panel { Width = Math.Max(260, activityFeed.ClientSize.Width - 20), Height = 64, BackColor = Color.White, Margin = new Padding(0, 0, 0, 2) };
                var icon = new Panel { Location = new Point(0, 4), Size = new Size(34, 34), BackColor = Color.FromArgb(255, 247, 237) };
                icon.Controls.Add(new Label { Text = "A", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Orange, Font = new Font("Segoe UI", 9F, FontStyle.Bold) }); row.Controls.Add(icon);
                row.Controls.Add(new Label { Text = Convert.ToString(item["Action"]) ?? Convert.ToString(item["Module"]) ?? "Workspace update", Location = new Point(44, 2), Size = new Size(row.Width - 54, 20), ForeColor = Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), AutoEllipsis = true });
                row.Controls.Add(new Label { Text = Convert.ToString(item["Username"]) + " · " + Convert.ToString(item["Module"]) + (item.IsNull("Details") || string.IsNullOrWhiteSpace(Convert.ToString(item["Details"])) ? string.Empty : " · " + Convert.ToString(item["Details"])), Location = new Point(44, 23), Size = new Size(row.Width - 54, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true });
                row.Controls.Add(new Label { Text = item.IsNull("CreatedAt") ? string.Empty : PhtDateTime((DateTime)item["CreatedAt"], "dd MMM, hh:mm tt"), Location = new Point(44, 42), Size = new Size(row.Width - 54, 17), ForeColor = Muted, Font = new Font("Segoe UI", 7F) }); activityFeed.Controls.Add(row);
            }
            activityFeed.ResumeLayout();
        }

        private void PaintBranchCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != 0 && e.ColumnIndex != 2)) return;
            e.PaintBackground(e.CellBounds, true); var text = Convert.ToString(e.FormattedValue) ?? string.Empty;
            if (e.ColumnIndex == 0)
            {
                using (var branchFont = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, branchFont, new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 12, e.CellBounds.Height - 8), e.CellStyle.ForeColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                e.Handled = true; return;
            }
            var healthy = string.Equals(text, "Healthy", StringComparison.OrdinalIgnoreCase); var fill = healthy ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 243, 199); var fore = healthy ? Color.FromArgb(21, 128, 61) : Color.FromArgb(180, 83, 9);
            var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 11, Math.Max(1, Math.Min(74, e.CellBounds.Width - 14)), 22); var radius = rect.Height;
            using (var path = new GraphicsPath()) using (var brush = new SolidBrush(fill))
            {
                path.AddArc(rect.X, rect.Y, radius, radius, 90, 180); path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 180); path.CloseFigure(); e.Graphics.FillPath(brush, path);
            }
            using (var statusFont = new Font("Segoe UI", 7.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, statusFont, rect, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
        }

        private static void AttachClick(Control control, Action action)
        {
            control.Cursor = Cursors.Hand; control.Click += delegate { action(); };
            foreach (Control child in control.Controls) AttachClick(child, action);
        }

        private sealed class BranchFilterOption { public int BranchId { get; set; } public string BranchName { get; set; } }
        private sealed class BranchHealthDisplayRow { public string BranchDisplay { get; set; } public string OrdersDisplay { get; set; } public string Health { get; set; } public string LastSyncDisplay { get; set; } public string LatencyDisplay { get; set; } }
    }
}
