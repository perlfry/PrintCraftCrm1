using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerDashboardForm : BranchManagerPageForm
    {
        private BranchDashboardDto dashboard;
        private DataGridView requestsGrid;
        private Panel salesChart;
        private Label[] metricValues;
        private PrintCraftCrm.UI.StatusPill[] metricPills;
        private Label branchTitle;
        private Label salesChartTitle;
        private Label salesDelta;
        private Label goalSummary;
        private Label pendingCount;
        private DateTimePicker fromDate;
        private DateTimePicker toDate;
        private bool syncingDateRange;
        private Label salesPeriodSubtitle;

        public BranchManagerDashboardForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Dashboard")
        {
            BuildPage();
            RefreshDashboard();
            StartAutoRefresh(RefreshDashboard, "The branch dashboard could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 124F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            branchTitle = new Label { Text = "Main Branch Dashboard", AutoSize = false, Size = new Size(600, 32), Location = new Point(0, 20), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
            heading.Controls.Add(branchTitle);
            var headingSubtitle = new Label { Text = "Your branch at a glance. Keep sales, service, and approvals on track.", AutoSize = false, Location = new Point(1, 53), Size = new Size(600, 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false };
            heading.Controls.Add(headingSubtitle);
            var dateFilters = new Panel { Size = new Size(420, 36), Location = new Point(0, 28), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Canvas };
            dateFilters.Controls.Add(new Label { Text = "From", Location = new Point(0, 0), Size = new Size(36, 36), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            fromDate = CreateDateFilter(); fromDate.Location = new Point(38, 0);
            dateFilters.Controls.Add(fromDate);
            dateFilters.Controls.Add(new Label { Text = "To", Location = new Point(176, 0), Size = new Size(24, 36), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            toDate = CreateDateFilter(); toDate.Location = new Point(202, 0);
            dateFilters.Controls.Add(toDate);
            var resetDateRange = new LinkLabel { Text = "Reset / Today", AutoSize = true, Location = new Point(340, 9), LinkColor = Orange, ActiveLinkColor = Color.FromArgb(234, 88, 12), Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false };
            resetDateRange.LinkClicked += delegate
            {
                syncingDateRange = true;
                fromDate.Value = toDate.Value = DateTime.Today;
                syncingDateRange = false;
                RefreshDashboard();
            };
            dateFilters.Controls.Add(resetDateRange);
            var today = DateTime.Today;
            fromDate.Value = PrintCraftCrm.Data.SubscriptionFeatureGate.CanUseBusinessIntelligence
                ? today.AddDays(-(((int)today.DayOfWeek + 6) % 7))
                : new DateTime(today.Year, today.Month, 1);
            toDate.Value = today;
            fromDate.Enabled = true;
            toDate.Enabled = true;
            resetDateRange.Enabled = true;
            fromDate.ValueChanged += DateRangeChanged;
            toDate.ValueChanged += DateRangeChanged;
            heading.Controls.Add(dateFilters);
            heading.Resize += delegate { dateFilters.Left = heading.ClientSize.Width - dateFilters.Width; branchTitle.Width = Math.Max(0, dateFilters.Left - branchTitle.Left - 8); headingSubtitle.Width = Math.Max(0, dateFilters.Left - headingSubtitle.Left - 8); };
            layout.Controls.Add(heading, 0, 0);
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metricValues = new Label[4];
            string[] titles = { "Branch Sales", "Completed Orders", "Low Stock Alerts", "Pending Overrides" };
            string[] statuses = { "On track", "No completions", "Healthy", "Clear" };
            string[] hints = { "Sales inside selected date range", "Orders fulfilled & ready", "Materials below reorder level", "Voids & refunds in selected date range" };
            metricPills = new PrintCraftCrm.UI.StatusPill[4];
            for (var i = 0; i < 4; i++) metrics.Controls.Add(MetricCard(titles[i], statuses[i], hints[i], i), i, 0);
            layout.Controls.Add(metrics, 0, 1);
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 12, 0, 0) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47F));
            var salesContent = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            salesContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F)); salesContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F)); salesContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F)); salesContent.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); salesContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            var salesTitleRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            salesChartTitle = new Label { Text = "Weekly Branch Sales Trend", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            salesTitleRow.Controls.Add(salesChartTitle);
            salesDelta = new Label { Text = "0.0% vs last week", AutoSize = false, Size = new Size(150, 22), Anchor = AnchorStyles.Top | AnchorStyles.Right, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(21, 128, 61), BackColor = Color.FromArgb(220, 252, 231), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            salesTitleRow.Controls.Add(salesDelta); salesTitleRow.Resize += delegate { salesDelta.Left = salesTitleRow.ClientSize.Width - salesDelta.Width; };
            salesPeriodSubtitle = new Label { Text = "Daily branch revenue · " + fromDate.Value.ToString("dd MMM yyyy", System.Globalization.CultureInfo.CurrentCulture) + " – " + toDate.Value.ToString("dd MMM yyyy", System.Globalization.CultureInfo.CurrentCulture), Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            salesContent.Controls.Add(salesPeriodSubtitle, 0, 1);
            var legend = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            legend.Controls.Add(new Panel { BackColor = Blue, Size = new Size(10, 10), Margin = new Padding(2, 7, 5, 0) });
            legend.Controls.Add(new Label { Text = "Revenue", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(0, 4, 16, 0) });
            legend.Controls.Add(new Panel { BackColor = Orange, Size = new Size(18, 2), Margin = new Padding(0, 11, 5, 0) });
            legend.Controls.Add(new Label { Text = "Trend", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(0, 4, 0, 0) });
            salesChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Cursor = Cursors.Hand }; salesChart.Paint += PaintSalesChart; salesChart.MouseClick += SalesChartClick;
            var goal = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 253, 244), Padding = new Padding(10, 5, 8, 4), Margin = Padding.Empty };
            goalSummary = new Label { Text = "Weekly goal progress", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(21, 128, 61), Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            goal.Controls.Add(goalSummary);
            salesContent.Controls.Add(salesTitleRow, 0, 0); salesContent.Controls.Add(legend, 0, 2); salesContent.Controls.Add(salesChart, 0, 3); salesContent.Controls.Add(goal, 0, 4);
            split.Controls.Add(Card(salesContent, Padding.Empty), 0, 0);
            var approvalsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            approvalsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F)); approvalsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); approvalsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            var approvalHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            approvalHeader.Controls.Add(new Label { Text = "Pending Voids & Refund Overrides", AutoSize = false, Location = new Point(0, 0), Size = new Size(280, 22), ForeColor = Navy, Font = new Font("Segoe UI", 11F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            approvalHeader.Controls.Add(new Label { Text = "Review each request before a decision is recorded.", AutoSize = false, Location = new Point(0, 25), Size = new Size(300, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true, UseMnemonic = false });
            pendingCount = new Label { Text = "0 pending", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 5), ForeColor = Color.FromArgb(185, 28, 28), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            approvalHeader.Controls.Add(pendingCount); approvalHeader.Resize += delegate { pendingCount.Left = approvalHeader.ClientSize.Width - pendingCount.Width; };
            requestsGrid = CreateGrid(); requestsGrid.AutoGenerateColumns = false;
            requestsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OverrideRequestId", Visible = false });
            requestsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RequestCode", HeaderText = "REQ #", FillWeight = 58, MinimumWidth = 58 });
            requestsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TypeTicket", HeaderText = "TYPE / TICKET", FillWeight = 120, MinimumWidth = 106 });
            requestsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Amount", HeaderText = "AMOUNT", FillWeight = 72, MinimumWidth = 62, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
            requestsGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Action", HeaderText = "ACTION", FillWeight = 115, MinimumWidth = 104 });
            requestsGrid.RowTemplate.Height = 62; requestsGrid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            requestsGrid.CellMouseClick += ApprovalCellClick; requestsGrid.CellPainting += PaintApprovalActions; requestsGrid.CellFormatting += FormatApprovalContext;
            var approvalFooter = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var openApprovals = ActionButton("View all requests →", false); openApprovals.Dock = DockStyle.Fill; openApprovals.Margin = Padding.Empty; openApprovals.Click += delegate { OpenModule("Voids & Refunds"); };
            approvalFooter.Controls.Add(openApprovals); approvalFooter.Resize += delegate { openApprovals.Left = approvalFooter.ClientSize.Width - openApprovals.Width; };
            approvalsLayout.Controls.Add(approvalHeader, 0, 0); approvalsLayout.Controls.Add(requestsGrid, 0, 1); approvalsLayout.Controls.Add(approvalFooter, 0, 2);
            split.Controls.Add(Card(approvalsLayout, Padding.Empty), 1, 0);
            layout.Controls.Add(split, 0, 2); PageHostPanel.Controls.Add(layout);
        }

        private static DateTimePicker CreateDateFilter()
        {
            return new DateTimePicker { Width = 130, Height = 36, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 9F), AutoSize = false, Margin = Padding.Empty };
        }

        private void DateRangeChanged(object sender, EventArgs e)
        {
            if (syncingDateRange) return;
            syncingDateRange = true;
            if (fromDate.Value.Date > toDate.Value.Date)
            {
                if (ReferenceEquals(sender, fromDate)) toDate.Value = fromDate.Value.Date;
                else fromDate.Value = toDate.Value.Date;
            }
            syncingDateRange = false;
            RefreshDashboard();
        }

        private Control MetricCard(string title, string status, string detail, int index)
        {
            var card = new MetricSurface { Dock = DockStyle.Fill, Margin = new Padding(4), Padding = new Padding(14, 10, 12, 8), Cursor = Cursors.Hand };
            var statusColors = StatusColors(status);
            var pill = new PrintCraftCrm.UI.StatusPill(status, statusColors.Item1, statusColors.Item2) { AutoSize = true, MinimumSize = new Size(0, 22), Padding = new Padding(8, 2, 8, 2), Size = new Size(TextRenderer.MeasureText(status, new Font("Segoe UI", 7.5F, FontStyle.Bold)).Width + 18, 24), Location = new Point(0, 9), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            metricPills[index] = pill;
            card.Controls.Add(pill);
            var titleLabel = new Label { Text = title, AutoSize = false, Location = new Point(14, 10), Width = 0, Height = 22, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 9F), AutoEllipsis = true, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            card.Controls.Add(titleLabel);
            var value = new Label { Text = "—", AutoSize = true, Location = new Point(12, 37), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), UseMnemonic = false, Cursor = Cursors.Hand };
            metricValues[index] = value; card.Controls.Add(value);
            var detailLabel = new Label { Text = detail, AutoEllipsis = true, Location = new Point(12, 83), Size = new Size(180, 24), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), UseMnemonic = false, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            card.Controls.Add(detailLabel);
            Action positionHeader = delegate { pill.Left = card.ClientSize.Width - pill.Width - 12; titleLabel.Width = Math.Max(0, pill.Left - 22); pill.BringToFront(); };
            card.Resize += delegate { positionHeader(); detailLabel.Width = Math.Max(0, card.ClientSize.Width - detailLabel.Left - 12); };
            card.Click += delegate { OpenMetric(index); };
            foreach (Control child in card.Controls) child.Click += delegate { OpenMetric(index); };
            card.MouseEnter += delegate { card.Hovered = true; card.Invalidate(); };
            card.MouseLeave += delegate { card.Hovered = false; card.Invalidate(); };
            foreach (Control child in card.Controls)
            {
                child.MouseEnter += delegate { card.Hovered = true; card.Invalidate(); };
                child.MouseLeave += delegate { card.Hovered = false; card.Invalidate(); };
            }
            positionHeader();
            return card;
        }

        private static Tuple<Color, Color> StatusColors(string status)
        {
            if (status == "Healthy" || status == "Clear" || status == "Goal reached" || status == "Active") return Tuple.Create(Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61));
            if (status == "On track" || status == "Action needed" || status == "Watch") return Tuple.Create(Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9));
            if (status == "Urgent" || status == "Needs attention") return Tuple.Create(Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28));
            return Tuple.Create(Color.FromArgb(226, 232, 240), Color.FromArgb(71, 85, 105));
        }

        private void UpdateMetricStatus(int index, string text)
        {
            var colors = StatusColors(text);
            metricPills[index].Text = text;
            metricPills[index].SetColors(colors.Item1, colors.Item2);
            metricPills[index].Size = new Size(TextRenderer.MeasureText(text, metricPills[index].Font).Width + 18, 24);
            var card = metricPills[index].Parent;
            metricPills[index].Left = card.ClientSize.Width - metricPills[index].Width - 12;
            var title = card.Controls[1] as Label;
            if (title != null) title.Width = Math.Max(0, metricPills[index].Left - 22);
        }

        private void OpenMetric(int index)
        {
            if (!SubscriptionFeatureGate.CanUseBusinessIntelligence && index < 2)
            {
                var title = index == 0 ? "Branch Sales" : "Completed Orders";
                var value = metricValues[index].Text;
                var range = fromDate.Value.ToString("dd MMM yyyy", System.Globalization.CultureInfo.CurrentCulture)
                    + " – " + toDate.Value.ToString("dd MMM yyyy", System.Globalization.CultureInfo.CurrentCulture);
                var detail = index == 0
                    ? "Revenue for the selected branch and date range. Click a chart point for its daily breakdown."
                    : "Completed orders for the selected branch and date range.";
                MessageBox.Show(this, value + Environment.NewLine + range + Environment.NewLine + detail, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string[] pages = { "Branch Analytics", "Branch Reports", "Material Stock", "Voids & Refunds" };
            OpenModule(pages[index]);
        }

        private void RefreshDashboard()
        {
            try
            {
                var from = fromDate.Value.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                var to = toDate.Value.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                dashboard = ApiGet<BranchDashboardDto>("api/branchmanager/dashboard?fromDate=" + Uri.EscapeDataString(from) + "&toDate=" + Uri.EscapeDataString(to));
                branchTitle.Text = string.IsNullOrWhiteSpace(dashboard.BranchName) ? "Main Branch Dashboard" : dashboard.BranchName + " Dashboard";
                var rangeDays = (toDate.Value.Date - fromDate.Value.Date).Days + 1;
                var trendFrequency = rangeDays > 180 ? "Monthly" : rangeDays > 31 ? "Weekly" : "Daily";
                salesChartTitle.Text = rangeDays <= 7 ? "Weekly Branch Sales Trend" : "Branch Sales Trend";
                salesPeriodSubtitle.Text = trendFrequency + " branch revenue · " + fromDate.Value.ToString("dd MMM yyyy", System.Globalization.CultureInfo.CurrentCulture) + " – " + toDate.Value.ToString("dd MMM yyyy", System.Globalization.CultureInfo.CurrentCulture);
                decimal current = 0m; decimal previous = 0m; if (dashboard.SalesTrend != null) foreach (var day in dashboard.SalesTrend) { current += day.Revenue; previous += day.PreviousRevenue; }
                metricValues[0].Text = "PHP " + dashboard.PeriodRevenue.ToString("N2"); metricValues[1].Text = dashboard.CompletedOrders.ToString("N0") + " orders";
                metricValues[2].Text = dashboard.LowStockAlerts.ToString("N0"); metricValues[3].Text = dashboard.PendingOverrides.ToString("N0");
                var target = dashboard.RevenueTarget;
                UpdateMetricStatus(0, target <= 0m ? "Active" : dashboard.PeriodRevenue >= target ? "Goal reached" : "On track");
                UpdateMetricStatus(1, dashboard.CompletedOrders > 0 ? "Active" : "No completions");
                UpdateMetricStatus(2, dashboard.LowStockAlerts == 0 ? "Healthy" : "Action needed");
                UpdateMetricStatus(3, dashboard.PendingOverrides == 0 ? "Clear" : "Urgent");
                var change = previous <= 0m ? 0m : (current - previous) / previous * 100m;
                salesDelta.Text = (change >= 0m ? "+" : string.Empty) + change.ToString("N1") + "% vs previous period";
                salesDelta.ForeColor = change >= 0m ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
                salesDelta.BackColor = change >= 0m ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
                goalSummary.Text = target <= 0m
                    ? "All-time branch revenue · PHP " + dashboard.PeriodRevenue.ToString("N0")
                    : dashboard.PeriodLabel + " revenue goal " + (dashboard.PeriodRevenue >= target ? "achieved" : "in progress") + "   ·   PHP " + dashboard.PeriodRevenue.ToString("N0") + " of PHP " + target.ToString("N0") + "   ·   " + (dashboard.PeriodRevenue / target * 100m).ToString("N1") + "% of target";
                var requests = dashboard.PendingRequests ?? new System.Collections.Generic.List<BranchApprovalDto>();
                pendingCount.Text = requests.Count.ToString("N0") + " pending";
                requestsGrid.DataSource = requests; salesChart.Invalidate();
            }
            catch (Exception exception) { ShowPageError("The branch dashboard could not be loaded.", exception); }
        }

        private void PaintSalesChart(object sender, PaintEventArgs e)
        {
            var rect = salesChart.ClientRectangle; if (rect.Width < 80 || rect.Height < 80) return;
            var list = dashboard == null || dashboard.SalesTrend == null ? new BranchSalesDayDto[0] : dashboard.SalesTrend.ToArray();
            var left = 40; var right = Math.Max(left + 1, rect.Width - 14); var top = 14; var bottom = Math.Max(top + 1, rect.Height - 28);
            decimal maximum = 0m; foreach (var day in list) maximum = Math.Max(maximum, Math.Max(day.Revenue, day.PreviousRevenue)); maximum = Math.Max(maximum, 1000m);
            using (var gridPen = new Pen(SaaSThemeHelper.GridDivider)) using (var barBrush = new SolidBrush(Navy)) using (var trendPen = new Pen(Orange, 2F)) using (var dotBrush = new SolidBrush(Orange)) using (var axisPen = new Pen(Border)) using (var labelFont = new Font("Segoe UI", 7F))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (var index = 0; index < 4; index++) e.Graphics.DrawLine(gridPen, left, top + (bottom - top) * index / 3, right, top + (bottom - top) * index / 3);
                e.Graphics.DrawLine(axisPen, left, bottom, right, bottom);
                if (list.Length == 0) { TextRenderer.DrawText(e.Graphics, "No branch sales recorded for this date range.", Font, new Rectangle(left, top + 24, right - left, 32), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
                var slot = (right - left) / (float)list.Length; var previous = PointF.Empty;
                for (var i = 0; i < list.Length; i++)
                {
                    var x = left + slot * (i + .5F); var barHeight = Math.Max(2F, (float)(list[i].Revenue / maximum) * (bottom - top - 8)); var y = bottom - barHeight; var previousY = bottom - Math.Max(2F, (float)(list[i].PreviousRevenue / maximum) * (bottom - top - 8)); var point = new PointF(x, previousY); var barWidth = Math.Max(8F, slot * .46F);
                    var bounds = new Rectangle((int)Math.Round(x - barWidth / 2F), (int)Math.Round(y), Math.Max(1, (int)Math.Round(barWidth)), Math.Max(1, (int)Math.Round(barHeight)));
                    using (var path = SaaSThemeHelper.RoundedPath(bounds, Math.Min(4, bounds.Width / 2))) e.Graphics.FillPath(barBrush, path);
                    if (i > 0) e.Graphics.DrawLine(trendPen, previous, point);
                    e.Graphics.FillEllipse(dotBrush, point.X - 3.5F, point.Y - 3.5F, 7F, 7F); previous = point;
                    var label = string.IsNullOrWhiteSpace(list[i].DayLabel) ? (list[i].SalesDate == DateTime.MinValue ? string.Empty : list[i].SalesDate.ToString("ddd", System.Globalization.CultureInfo.CurrentCulture)) : list[i].DayLabel;
                    var labelInterval = Math.Max(1, (int)Math.Ceiling(42F / slot));
                    if (i % labelInterval == 0 || i == list.Length - 1)
                        TextRenderer.DrawText(e.Graphics, label, labelFont, new Rectangle((int)(x - slot / 2F), bottom + 4, (int)slot, 18), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }
        }

        private void ShowRevenueBreakdown(int dayIndex)
        {
            var days = dashboard == null || dashboard.SalesTrend == null ? null : dashboard.SalesTrend;
            if (days == null || days.Count == 0) return;
            dayIndex = Math.Max(0, Math.Min(dayIndex, days.Count - 1));
            var day = days[dayIndex];
            var averageTicket = day.OrderCount == 0 ? 0m : day.Revenue / day.OrderCount;
            decimal trendRevenue = 0m; foreach (var item in days) trendRevenue += item.Revenue;
            var averageBucketRevenue = days.Count == 0 ? 0m : trendRevenue / days.Count;
            var comparison = day.PreviousRevenue == 0m ? (day.Revenue == 0m ? "No revenue recorded for this trend bucket." : "Revenue recorded; no previous-period baseline is available.") : "Revenue is " + ((day.Revenue - day.PreviousRevenue) / day.PreviousRevenue * 100m).ToString("+0.0;-0.0;0.0") + "% compared with the corresponding previous period.";
            var aboveAverage = day.Revenue >= averageBucketRevenue;
            var insight = comparison + Environment.NewLine + (aboveAverage ? "Revenue is at or above the selected-period bucket average." : "Revenue is below the selected-period bucket average.");
            using (var dialog = new Form { Text = "Branch Revenue & Sales Analysis", ClientSize = new Size(760, 520), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, AutoScaleMode = AutoScaleMode.Dpi, BackColor = Color.White })
            {
                PrepareDialog(dialog);
                var shell = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(18), Margin = new Padding(8) };
                var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty };
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
                var dayDate = day.SalesDate == DateTime.MinValue ? day.DayLabel : day.SalesDate.ToString("dddd, dd MMMM yyyy");
                var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
                header.Controls.Add(new Label { Text = dayDate, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
                var performance = new StatusPill(aboveAverage ? "Above Trend Average" : "Below Trend Average", aboveAverage ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 243, 199), aboveAverage ? Color.FromArgb(21, 128, 61) : Color.FromArgb(180, 83, 9)) { Size = new Size(150, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 10), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
                header.Controls.Add(performance); header.Resize += delegate { performance.Left = header.ClientSize.Width - performance.Width; };
                var kpis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.White, Margin = new Padding(0, 4, 0, 8) };
                for (var index = 0; index < 3; index++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
                kpis.Controls.Add(AnalysisKpi("Period Revenue (PHP)", day.Revenue.ToString("N2")), 0, 0);
                kpis.Controls.Add(AnalysisKpi("Total Orders", day.OrderCount.ToString("N0")), 1, 0);
                kpis.Controls.Add(AnalysisKpi("Average Ticket Value (PHP)", averageTicket.ToString("N2")), 2, 0);
                var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.White, Margin = Padding.Empty }; lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F)); lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
                var products = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Padding = new Padding(0, 4, 8, 0) }; products.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F)); products.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                products.Controls.Add(new Label { Text = "Top Product Breakdown", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                var productGrid = CreateGrid(); productGrid.AutoGenerateColumns = false; productGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Category", HeaderText = "PRODUCT", FillWeight = 100 }); productGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Revenue", HeaderText = "REVENUE", FillWeight = 80, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } }); productGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OrderCount", HeaderText = "ORDERS", FillWeight = 55 }); productGrid.DataSource = day.TopProducts ?? new System.Collections.Generic.List<BranchProductBreakdownDto>(); products.Controls.Add(productGrid, 0, 1);
                var insights = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(12), Margin = new Padding(8, 4, 0, 0) };
                insights.Controls.Add(new Label { Text = "ANALYTICAL INSIGHTS", Dock = DockStyle.Top, Height = 24, ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                insights.Controls.Add(new Label { Text = insight + Environment.NewLine + "Average trend bucket: PHP " + averageBucketRevenue.ToString("N2"), Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9F), UseMnemonic = false });
                lower.Controls.Add(products, 0, 0); lower.Controls.Add(insights, 1, 0);
                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
                var close = ActionButton("Close", false); close.Size = new Size(100, 34); close.Anchor = AnchorStyles.Top | AnchorStyles.Right; close.Click += delegate { dialog.Close(); }; footer.Controls.Add(close); footer.Resize += delegate { close.Left = footer.ClientSize.Width - close.Width; };
                content.Controls.Add(header, 0, 0); content.Controls.Add(kpis, 0, 1); content.Controls.Add(lower, 0, 2); content.Controls.Add(footer, 0, 3); shell.Controls.Add(content); dialog.Controls.Add(shell);
                dialog.ShowDialog(this);
            }
        }

        private static Control AnalysisKpi(string title, string value)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Margin = new Padding(4), Padding = new Padding(10) };
            panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 20, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), AutoEllipsis = true });
            panel.Controls.Add(new Label { Text = value, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true });
            return panel;
        }

        private void SalesChartClick(object sender, MouseEventArgs e)
        {
            if (dashboard == null || dashboard.SalesTrend == null || dashboard.SalesTrend.Count == 0) return;
            var left = 40; var right = Math.Max(left + 1, salesChart.ClientSize.Width - 14);
            var slot = (right - left) / (float)dashboard.SalesTrend.Count;
            var dayIndex = Math.Max(0, Math.Min((int)((e.X - left) / slot), dashboard.SalesTrend.Count - 1));
            ShowRevenueBreakdown(dayIndex);
        }

        private sealed class MetricSurface : Panel
        {
            public bool Hovered { get; set; }
            public MetricSurface() { BackColor = Color.White; Cursor = Cursors.Hand; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Hovered ? Color.FromArgb(248, 250, 252) : Color.White); }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(Hovered ? Orange : Color.FromArgb(203, 213, 225))) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        private void FormatApprovalContext(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || requestsGrid.Columns[e.ColumnIndex].DataPropertyName != "TypeTicket") return;
            var request = requestsGrid.Rows[e.RowIndex].DataBoundItem as BranchApprovalDto;
            if (request == null) return;
            e.Value = request.RequestType + " · " + request.TicketNumber + Environment.NewLine +
                (string.IsNullOrWhiteSpace(request.ClientName) ? request.RequestedBy : request.ClientName) + " · " + request.Reason;
            e.FormattingApplied = true;
        }

        private void PaintApprovalActions(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || requestsGrid.Columns[e.ColumnIndex].Name != "Action") return;
            var selected = (e.State & DataGridViewElementStates.Selected) == DataGridViewElementStates.Selected;
            using (var background = new SolidBrush(selected ? Color.FromArgb(239, 246, 255) : Color.White)) e.Graphics.FillRectangle(background, e.CellBounds);
            using (var divider = new Pen(Color.FromArgb(241, 245, 249))) e.Graphics.DrawLine(divider, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            const int buttonWidth = 48;
            const int buttonHeight = 24;
            const int gap = 4;
            var totalWidth = buttonWidth * 2 + gap;
            var left = e.CellBounds.Left + (e.CellBounds.Width - totalWidth) / 2;
            var top = e.CellBounds.Top + (e.CellBounds.Height - buttonHeight) / 2;
            var approve = new Rectangle(left, top, buttonWidth, buttonHeight);
            var reject = new Rectangle(left + buttonWidth + gap, top, buttonWidth, buttonHeight);
            var cursor = requestsGrid.PointToClient(Cursor.Position);
            var hoverApprove = approve.Contains(cursor.X, cursor.Y);
            var hoverReject = reject.Contains(cursor.X, cursor.Y);
            using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            {
                DrawDecisionButton(e.Graphics, approve, "Approve", hoverApprove ? Color.FromArgb(187, 247, 208) : Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61), font);
                DrawDecisionButton(e.Graphics, reject, "Reject", hoverReject ? Color.FromArgb(254, 202, 202) : Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28), font);
            }
            e.Handled = true;
        }

        private static void DrawDecisionButton(Graphics graphics, Rectangle bounds, string text, Color fill, Color fore, Font font)
        {
            using (var path = SaaSThemeHelper.RoundedPath(bounds, 6))
            using (var brush = new SolidBrush(fill)) graphics.FillPath(brush, path);
            TextRenderer.DrawText(graphics, text, font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void ApprovalCellClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || requestsGrid.Columns[e.ColumnIndex].Name != "Action") return;
            var request = requestsGrid.Rows[e.RowIndex].DataBoundItem as BranchApprovalDto;
            if (request == null) return;
            var totalWidth = 48 * 2 + 4;
            var left = (requestsGrid.Columns[e.ColumnIndex].Width - totalWidth) / 2;
            var decision = e.X < left + 48 ? "Approved" : e.X < left + totalWidth ? "Rejected" : null;
            if (decision == null) return;
            ShowDecisionReason(request, decision);
        }

        private void ShowDecisionReason(BranchApprovalDto request, string decision)
        {
            using (var dialog = new Form { Text = decision == "Approved" ? "Approve Override" : "Reject Override", ClientSize = new Size(480, 300), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, AutoScaleMode = AutoScaleMode.Dpi, BackColor = Color.White })
            {
                PrepareDialog(dialog);
                var shell = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(20), Margin = new Padding(6) };
                var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White };
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
                content.Controls.Add(new Label { Text = (decision == "Approved" ? "Approve " : "Reject ") + request.RequestCode, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                content.Controls.Add(new Label { Text = request.RequestType + " · " + request.TicketNumber + " · PHP " + request.Amount.ToString("N2"), Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 9F), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
                var note = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 250, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 4, 0, 8) };
                SaaSThemeHelper.SetPlaceholder(note, "Enter manager decision reason..."); content.Controls.Add(note, 0, 2);
                var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White };
                var save = ActionButton(decision == "Approved" ? "Approve" : "Reject", true); save.Width = 100; save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(note.Text)) { MessageBox.Show(dialog, "Enter a manager decision reason.", "Reason required", MessageBoxButtons.OK, MessageBoxIcon.Warning); note.Focus(); return; }
                    try
                    {
                        ApiPost<BranchMutationDto>("api/branchmanager/approvals/" + request.OverrideRequestId.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/decision", new { Decision = decision, Note = note.Text.Trim() });
                        dialog.DialogResult = DialogResult.OK; dialog.Close();
                    }
                    catch (Exception exception) { ShowPageError("The override decision could not be saved.", exception); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Width = 90; cancel.Click += delegate { dialog.Close(); };
                footer.Controls.Add(save); footer.Controls.Add(cancel); content.Controls.Add(footer, 0, 3); shell.Controls.Add(content); dialog.Controls.Add(shell);
                if (dialog.ShowDialog(this) == DialogResult.OK) RefreshDashboard();
            }
        }

        private void OpenModule(string page)
        {
            NavigateToPage(page);
        }
    }
}
