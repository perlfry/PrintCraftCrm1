using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerAnalyticsForm : BranchManagerPageForm
    {
        private ComboBox dateRange, category;
        private DataGridView categoryGrid, staffGrid;
        private Panel salesChart, categoryBars, staffBars;
        private Label headerSubtitle;
        private readonly Label[] kpiValues = new Label[4];
        private readonly Label[] kpiSubtitles = new Label[4];
        private readonly ToolTip chartTooltip = new ToolTip();
        private BranchAnalyticsDto analytics;
        private bool updatingCategories;

        public BranchManagerAnalyticsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Branch Analytics")
        {
            if (!SubscriptionFeatureGate.CanUseBusinessIntelligence) { PageHostPanel.Visible = false; return; }
            BuildPage();
            LoadAnalytics();
            StartAutoRefresh(LoadAnalytics, "Branch sales analytics could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 106F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Branch Sales Analytics", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            headerSubtitle = new Label { Text = "Real-time revenue performance, product demand, and team output.", Location = new Point(0, 51), Size = new Size(720, 19), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false };
            header.Controls.Add(headerSubtitle);
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(BuildFilterCard(), 0, 1);
            layout.Controls.Add(BuildKpiCards(), 0, 2);
            layout.Controls.Add(BuildWorkspace(), 0, 3);
            PageHostPanel.Controls.Add(layout);
        }

        private Control BuildFilterCard()
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 8);
            card.Padding = new Padding(14, 8, 14, 8);
            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            fields.Controls.Add(FilterLabel("DATE FILTER"), 0, 0);
            fields.Controls.Add(FilterLabel("PRODUCT CATEGORY"), 1, 0);
            dateRange = FilterCombo(SubscriptionFeatureGate.CanUseBusinessIntelligence
                ? new object[] { "Today", "This Week", "This Month", "This Year" }
                : new object[] { "Today", "This Week", "This Month" });
            dateRange.SelectedItem = "This Week";
            category = FilterCombo(new object[] { "All Products" });
            category.SelectedIndex = 0;
            dateRange.SelectedIndexChanged += delegate { if (!updatingCategories) LoadAnalytics(); };
            category.SelectedIndexChanged += delegate { if (!updatingCategories) LoadAnalytics(); };
            fields.Controls.Add(dateRange, 0, 1);
            fields.Controls.Add(category, 1, 1);
            card.Controls.Add(fields);
            return card;
        }

        private Control BuildKpiCards()
        {
            var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty };
            for (var index = 0; index < 4; index++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            cards.Controls.Add(CreateKpiCard(0, "TOTAL PERIOD REVENUE"), 0, 0);
            cards.Controls.Add(CreateKpiCard(1, "TOTAL ORDERS VOLUME"), 1, 0);
            cards.Controls.Add(CreateKpiCard(2, "AVERAGE ORDER VALUE"), 2, 0);
            cards.Controls.Add(CreateKpiCard(3, "TOP PERFORMING CATEGORY"), 3, 0);
            return cards;
        }

        private Control CreateKpiCard(int index, string title)
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 8);
            card.Padding = new Padding(12, 8, 12, 6);
            card.Cursor = Cursors.Hand;
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            content.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false }, 0, 0);
            kpiValues[index] = new Label { Text = "—", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", index == 3 ? 15F : 18F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };
            kpiSubtitles[index] = new Label { Text = "", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, UseMnemonic = false };
            content.Controls.Add(kpiValues[index], 0, 1);
            content.Controls.Add(kpiSubtitles[index], 0, 2);
            card.Controls.Add(content);
            card.Click += delegate { OpenKpiDrilldown(index); };
            foreach (Control child in content.Controls) child.Click += delegate { OpenKpiDrilldown(index); };
            return card;
        }

        private Control BuildWorkspace()
        {
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Canvas, Margin = Padding.Empty };
            var workspace = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty };
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 292F));
            workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 268F));
            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            top.Controls.Add(BuildSalesCard(), 0, 0);
            top.Controls.Add(BuildCategoryCard(), 1, 0);
            workspace.Controls.Add(top, 0, 0);
            workspace.Controls.Add(BuildStaffCard(), 0, 1);
            scroll.Controls.Add(workspace);
            return scroll;
        }

        private Control BuildSalesCard()
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 8);
            card.Padding = new Padding(14, 10, 14, 10);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = CardHeading("Revenue & Order Volume Trend", "Revenue by transaction date · hover or click a bar for details");
            HookClick(heading, delegate { OpenKpiDrilldown(0); });
            content.Controls.Add(heading, 0, 0);
            salesChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Cursor = Cursors.Hand, Margin = Padding.Empty };
            salesChart.Paint += DrawSalesChart;
            salesChart.MouseMove += SalesChartMouseMove;
            salesChart.MouseLeave += delegate { chartTooltip.Hide(salesChart); };
            salesChart.Click += SalesChartClick;
            content.Controls.Add(salesChart, 0, 1);
            card.Controls.Add(content);
            card.Click += delegate { OpenKpiDrilldown(0); };
            return card;
        }

        private Control BuildCategoryCard()
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 8);
            card.Padding = new Padding(14, 10, 14, 10);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = CardHeading("Product Mix & Revenue Share", "Orders, paid revenue, and share of branch sales");
            HookClick(heading, OpenProductSummary);
            content.Controls.Add(heading, 0, 0);
            categoryBars = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Cursor = Cursors.Hand };
            categoryBars.Paint += DrawCategoryBars;
            categoryBars.Click += CategoryBarClick;
            content.Controls.Add(categoryBars, 0, 1);
            categoryGrid = CreateGrid();
            categoryGrid.AutoGenerateColumns = false;
            categoryGrid.ColumnHeadersHeight = 32;
            categoryGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Category", HeaderText = "CATEGORY", FillWeight = 80, MinimumWidth = 72 });
            categoryGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OrderCount", HeaderText = "ORDERS", FillWeight = 48, MinimumWidth = 45, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
            categoryGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Revenue", HeaderText = "REVENUE", FillWeight = 75, MinimumWidth = 72, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
            categoryGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "SharePercent", HeaderText = "SHARE", FillWeight = 50, MinimumWidth = 44, DefaultCellStyle = new DataGridViewCellStyle { Format = "0.0'%'" } });
            categoryGrid.CellClick += CategoryGridCellClick;
            content.Controls.Add(categoryGrid, 0, 2);
            card.Controls.Add(content);
            card.Click += delegate { OpenProductSummary(); };
            return card;
        }

        private Control BuildStaffCard()
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 8);
            card.Padding = new Padding(14, 10, 14, 10);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = CardHeading("Staff & Production Throughput Leaderboard", "Handled and completed orders · branch revenue contribution · efficiency share");
            HookClick(heading, OpenStaffSummary);
            content.Controls.Add(heading, 0, 0);
            staffBars = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Cursor = Cursors.Hand };
            staffBars.Paint += DrawStaffBars;
            staffBars.Click += StaffBarClick;
            content.Controls.Add(staffBars, 0, 1);
            staffGrid = CreateGrid();
            staffGrid.AutoGenerateColumns = false;
            staffGrid.ColumnHeadersHeight = 32;
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "StaffName", HeaderText = "STAFF MEMBER", FillWeight = 115, MinimumWidth = 110 });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "HandledOrders", HeaderText = "HANDLED", FillWeight = 65, MinimumWidth = 58, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CompletedOrders", HeaderText = "COMPLETED", FillWeight = 75, MinimumWidth = 70, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Revenue", HeaderText = "REVENUE", FillWeight = 90, MinimumWidth = 78, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
            staffGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "EfficiencyShare", HeaderText = "EFFICIENCY SHARE", FillWeight = 85, MinimumWidth = 85, DefaultCellStyle = new DataGridViewCellStyle { Format = "0.0'%'" } });
            staffGrid.CellClick += StaffGridCellClick;
            content.Controls.Add(staffGrid, 0, 2);
            card.Controls.Add(content);
            card.Click += delegate { OpenStaffSummary(); };
            return card;
        }

        private static Control CardHeading(string title, string subtitle)
        {
            var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            heading.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            heading.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 11F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false }, 0, 0);
            heading.Controls.Add(new Label { Text = subtitle, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, UseMnemonic = false }, 0, 1);
            return heading;
        }

        private static ComboBox FilterCombo(object[] options)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 10, 1) };
            combo.Items.AddRange(options);
            return combo;
        }

        private static Label FilterLabel(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false };
        }

        private void LoadAnalytics()
        {
            try
            {
                var selectedRange = Uri.EscapeDataString(Convert.ToString(dateRange.SelectedItem) ?? "This Week");
                var selectedCategory = Uri.EscapeDataString(Convert.ToString(category.SelectedItem) ?? "All Products");
                analytics = ApiGet<BranchAnalyticsDto>("api/branchmanager/analytics?range=" + selectedRange + "&category=" + selectedCategory);
                if (analytics == null) throw new InvalidOperationException("The analytics service returned no response.");
                UpdateCategoryOptions();
                UpdateKpis();
                categoryGrid.DataSource = analytics.CategoryMetrics ?? new List<BranchAnalyticsCategoryDto>();
                staffGrid.DataSource = analytics.StaffMetrics ?? new List<BranchAnalyticsStaffDto>();
                var subtitle = string.IsNullOrWhiteSpace(analytics.BranchName) ? "Branch" : analytics.BranchName;
                headerSubtitle.Text = "Real-time revenue performance, product demand, and team output. · " + subtitle + " · " + Convert.ToString(dateRange.SelectedItem);
                salesChart.Invalidate();
                categoryBars.Invalidate();
                staffBars.Invalidate();
            }
            catch (Exception exception) { ShowPageError("Branch sales analytics could not be loaded.", exception); }
        }

        private void UpdateCategoryOptions()
        {
            var current = Convert.ToString(category.SelectedItem) ?? "All Products";
            var available = analytics.AvailableCategories ?? new List<string>();
            var choices = new List<string> { "All Products" };
            choices.AddRange(available.Where(item => !string.IsNullOrWhiteSpace(item)).Distinct(StringComparer.OrdinalIgnoreCase));
            updatingCategories = true;
            try
            {
                category.Items.Clear();
                category.Items.AddRange(choices.Cast<object>().ToArray());
                category.SelectedItem = choices.FirstOrDefault(item => string.Equals(item, current, StringComparison.OrdinalIgnoreCase)) ?? "All Products";
            }
            finally { updatingCategories = false; }
        }

        private void UpdateKpis()
        {
            var revenueChange = ChangePercent(analytics.TotalRevenue, analytics.PreviousRevenue);
            kpiValues[0].Text = "PHP " + analytics.TotalRevenue.ToString("N2", CultureInfo.CurrentCulture);
            kpiSubtitles[0].Text = revenueChange + " vs prior period";
            kpiSubtitles[0].ForeColor = ChangeColor(analytics.TotalRevenue - analytics.PreviousRevenue);

            kpiValues[1].Text = analytics.TotalOrderCount.ToString("N0", CultureInfo.CurrentCulture) + " orders";
            kpiSubtitles[1].Text = "Avg daily orders: " + analytics.AverageDailyOrders.ToString("N1", CultureInfo.CurrentCulture) + " · " + ChangePercent(analytics.TotalOrderCount, analytics.PreviousOrderCount) + " vs prior";
            kpiSubtitles[1].ForeColor = ChangeColor(analytics.TotalOrderCount - analytics.PreviousOrderCount);

            kpiValues[2].Text = "PHP " + analytics.AverageOrderValue.ToString("N2", CultureInfo.CurrentCulture);
            kpiSubtitles[2].Text = "Revenue per ticket · " + ChangePercent(analytics.AverageOrderValue, analytics.PreviousAverageOrderValue) + " vs prior";
            kpiSubtitles[2].ForeColor = ChangeColor(analytics.AverageOrderValue - analytics.PreviousAverageOrderValue);

            var top = (analytics.CategoryMetrics ?? new List<BranchAnalyticsCategoryDto>()).OrderByDescending(item => item.Revenue).FirstOrDefault();
            kpiValues[3].Text = top == null ? "—" : top.Category;
            kpiSubtitles[3].Text = top == null ? "No category sales in this period" : top.SharePercent.ToString("0.0", CultureInfo.CurrentCulture) + "% share of sales";
            kpiSubtitles[3].ForeColor = Muted;
        }

        private static string ChangePercent(decimal current, decimal previous)
        {
            if (previous == 0m) return current == 0m ? "0.0%" : "New activity";
            return ((current - previous) / Math.Abs(previous) * 100m).ToString("+0.0;-0.0;0.0", CultureInfo.CurrentCulture) + "%";
        }

        private static Color ChangeColor(decimal difference)
        {
            return difference > 0m ? Color.FromArgb(21, 128, 61) : difference < 0m ? Color.FromArgb(194, 65, 12) : Muted;
        }

        private void DrawSalesChart(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            var points = analytics == null ? null : analytics.SalesTrend;
            if (points == null || points.Count == 0) { DrawEmpty(e.Graphics, panel.ClientRectangle, "No paid sales for the selected period."); return; }
            var bounds = panel.ClientRectangle;
            var left = 58; var right = bounds.Width - 10; var top = 18; var bottom = bounds.Height - 36;
            if (right <= left || bottom <= top) return;
            var plotHeight = bottom - top;
            var plotWidth = right - left;
            var maximumRevenue = Math.Max(1m, points.Max(item => item.Value));
            var maximumOrders = Math.Max(1, points.Max(item => item.OrderCount));
            using (var gridPen = new Pen(Color.FromArgb(226, 232, 240)))
            using (var barBrush = new SolidBrush(Navy))
            using (var linePen = new Pen(Orange, 2.5F))
            using (var dotBrush = new SolidBrush(Orange))
            using (var axisFont = new Font("Segoe UI", 7F))
            using (var valueFont = new Font("Segoe UI", 7F, FontStyle.Bold))
            {
                for (var line = 0; line <= 3; line++)
                {
                    var y = top + plotHeight * line / 3;
                    e.Graphics.DrawLine(gridPen, left, y, right, y);
                    var value = maximumRevenue * (3 - line) / 3m;
                    TextRenderer.DrawText(e.Graphics, CompactCurrency(value), axisFont, new Rectangle(0, y - 8, left - 6, 16), Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                var slot = plotWidth / (float)points.Count;
                var barWidth = Math.Max(5, Math.Min(30, slot * 0.55F));
                var trend = new List<PointF>();
                for (var index = 0; index < points.Count; index++)
                {
                    var point = points[index];
                    var height = (int)Math.Max(1, plotHeight * (double)(point.Value / maximumRevenue));
                    var center = left + index * slot + slot / 2F;
                    var bar = new Rectangle((int)(center - barWidth / 2F), bottom - height, (int)barWidth, height);
                    e.Graphics.FillRectangle(barBrush, bar);
                    var orderY = bottom - (int)(plotHeight * point.OrderCount / (double)maximumOrders);
                    trend.Add(new PointF(center, orderY));
                    TextRenderer.DrawText(e.Graphics, FormatAxisLabel(point.Label), axisFont, new Rectangle(left + (int)(index * slot), bottom + 3, Math.Max(1, (int)slot), 30), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
                if (trend.Count > 1) e.Graphics.DrawLines(linePen, trend.ToArray());
                foreach (var point in trend) e.Graphics.FillEllipse(dotBrush, point.X - 3, point.Y - 3, 6, 6);
                var legendY = 2;
                e.Graphics.FillRectangle(barBrush, left + 4, legendY + 2, 9, 9);
                TextRenderer.DrawText(e.Graphics, "Revenue", valueFont, new Point(left + 17, legendY), Navy, TextFormatFlags.NoPadding);
                e.Graphics.DrawLine(linePen, left + 83, legendY + 7, left + 98, legendY + 7);
                TextRenderer.DrawText(e.Graphics, "Orders", valueFont, new Point(left + 102, legendY), Navy, TextFormatFlags.NoPadding);
            }
        }

        private void SalesChartMouseMove(object sender, MouseEventArgs e)
        {
            var points = analytics == null ? null : analytics.SalesTrend;
            if (points == null || points.Count == 0) return;
            var plotLeft = 58;
            var slot = Math.Max(1, (salesChart.ClientSize.Width - plotLeft - 10) / points.Count);
            var index = Math.Max(0, Math.Min(points.Count - 1, (e.X - plotLeft) / slot));
            var point = points[index];
            chartTooltip.Show(point.Label + "\r\nPHP " + point.Value.ToString("N2", CultureInfo.CurrentCulture) + " · " + point.OrderCount.ToString("N0", CultureInfo.CurrentCulture) + " orders", salesChart, e.Location.X + 12, e.Location.Y + 12, 1800);
        }

        private void SalesChartClick(object sender, EventArgs e)
        {
            if (analytics == null || analytics.SalesTrend == null || analytics.SalesTrend.Count == 0) return;
            var position = salesChart.PointToClient(Cursor.Position);
            var slot = Math.Max(1, (salesChart.ClientSize.Width - 68) / analytics.SalesTrend.Count);
            var index = Math.Max(0, Math.Min(analytics.SalesTrend.Count - 1, (position.X - 58) / slot));
            var point = analytics.SalesTrend[index];
            var details = FilterDetails(analytics.SalesTransactions, point.Label);
            ShowDrilldown("Revenue & Order Volume Trend · " + point.Label, "Paid revenue and order volume for this date or month.", details, analytics.TotalRevenue, analytics.PreviousRevenue, point.Label + " · PHP " + point.Value.ToString("N2", CultureInfo.CurrentCulture) + " · " + point.OrderCount.ToString("N0", CultureInfo.CurrentCulture) + " orders");
        }

        private void DrawCategoryBars(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            var categories = analytics == null ? null : analytics.CategoryMetrics;
            if (categories == null || categories.Count == 0) { DrawEmpty(e.Graphics, panel.ClientRectangle, "No product category sales for this period."); return; }
            var rows = categories.OrderByDescending(item => item.Revenue).Take(4).ToList();
            var maximum = Math.Max(1m, rows.Max(item => item.Revenue));
            using (var barBrush = new SolidBrush(Orange))
            using (var labelFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (var detailFont = new Font("Segoe UI", 7F))
            using (var trackBrush = new SolidBrush(Color.FromArgb(241, 245, 249)))
            {
                var rowHeight = Math.Max(20, panel.ClientSize.Height / rows.Count);
                for (var index = 0; index < rows.Count; index++)
                {
                    var row = rows[index];
                    var y = index * rowHeight;
                    TextRenderer.DrawText(e.Graphics, row.Category, labelFont, new Rectangle(0, y, 105, 17), Navy, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    var track = new Rectangle(108, y + 2, Math.Max(20, panel.ClientSize.Width - 166), 9);
                    e.Graphics.FillRectangle(trackBrush, track);
                    e.Graphics.FillRectangle(barBrush, track.X, track.Y, Math.Max(1, (int)(track.Width * row.Revenue / maximum)), track.Height);
                    var detail = row.OrderCount.ToString("N0", CultureInfo.CurrentCulture) + " orders · " + row.SharePercent.ToString("0.0", CultureInfo.CurrentCulture) + "%";
                    TextRenderer.DrawText(e.Graphics, detail, detailFont, new Rectangle(108, y + 11, Math.Max(20, panel.ClientSize.Width - 112), 15), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
            }
        }

        private void CategoryBarClick(object sender, EventArgs e)
        {
            if (analytics == null || analytics.CategoryMetrics == null || analytics.CategoryMetrics.Count == 0) return;
            var position = categoryBars.PointToClient(Cursor.Position);
            var index = Math.Max(0, Math.Min(3, position.Y / Math.Max(20, categoryBars.ClientSize.Height / Math.Min(4, analytics.CategoryMetrics.Count))));
            var item = analytics.CategoryMetrics.OrderByDescending(row => row.Revenue).Skip(index).FirstOrDefault();
            if (item != null) OpenCategoryDrilldown(item);
        }

        private void CategoryGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var item = categoryGrid.Rows[e.RowIndex].DataBoundItem as BranchAnalyticsCategoryDto;
            if (item != null) OpenCategoryDrilldown(item);
        }

        private void OpenCategoryDrilldown(BranchAnalyticsCategoryDto item)
        {
            var details = (analytics.ProductTransactions ?? new List<BranchAnalyticsDetailDto>()).Where(row => string.Equals(row.Label, item.Category, StringComparison.OrdinalIgnoreCase)).ToList();
            ShowDrilldown("Product Mix · " + item.Category, "Category order count, paid revenue, and share of total branch sales.", details, item.Revenue, item.PreviousRevenue, item.Category + " · " + item.OrderCount.ToString("N0", CultureInfo.CurrentCulture) + " orders · " + item.SharePercent.ToString("0.0", CultureInfo.CurrentCulture) + "% of sales");
        }

        private void DrawStaffBars(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            var staff = analytics == null ? null : analytics.StaffMetrics;
            if (staff == null || staff.Count == 0) { DrawEmpty(e.Graphics, panel.ClientRectangle, "No staff-attributed completions for this period."); return; }
            var rows = staff.OrderByDescending(item => item.CompletedOrders).Take(5).ToList();
            var maximum = Math.Max(1, rows.Max(item => item.CompletedOrders));
            using (var barBrush = new SolidBrush(Navy))
            using (var trackBrush = new SolidBrush(Color.FromArgb(241, 245, 249)))
            using (var labelFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (var detailFont = new Font("Segoe UI", 7F))
            {
                var rowHeight = Math.Max(16, panel.ClientSize.Height / rows.Count);
                for (var index = 0; index < rows.Count; index++)
                {
                    var row = rows[index]; var y = index * rowHeight;
                    TextRenderer.DrawText(e.Graphics, row.StaffName, labelFont, new Rectangle(0, y, 150, 16), Navy, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    var track = new Rectangle(154, y + 2, Math.Max(30, panel.ClientSize.Width - 290), 9);
                    e.Graphics.FillRectangle(trackBrush, track);
                    e.Graphics.FillRectangle(barBrush, track.X, track.Y, Math.Max(1, (int)(track.Width * row.CompletedOrders / (double)maximum)), track.Height);
                    TextRenderer.DrawText(e.Graphics, row.CompletedOrders.ToString(CultureInfo.CurrentCulture) + " completed · PHP " + row.Revenue.ToString("N0", CultureInfo.CurrentCulture), detailFont, new Rectangle(track.Right + 7, y, Math.Max(80, panel.ClientSize.Width - track.Right - 8), 16), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
            }
        }

        private void StaffBarClick(object sender, EventArgs e)
        {
            if (analytics == null || analytics.StaffMetrics == null || analytics.StaffMetrics.Count == 0) return;
            var position = staffBars.PointToClient(Cursor.Position);
            var index = Math.Max(0, Math.Min(4, position.Y / Math.Max(16, staffBars.ClientSize.Height / Math.Min(5, analytics.StaffMetrics.Count))));
            var item = analytics.StaffMetrics.OrderByDescending(row => row.CompletedOrders).Skip(index).FirstOrDefault();
            if (item != null) OpenStaffDrilldown(item);
        }

        private void StaffGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var item = staffGrid.Rows[e.RowIndex].DataBoundItem as BranchAnalyticsStaffDto;
            if (item != null) OpenStaffDrilldown(item);
        }

        private void OpenStaffDrilldown(BranchAnalyticsStaffDto item)
        {
            var details = (analytics.StaffTransactions ?? new List<BranchAnalyticsDetailDto>()).Where(row => string.Equals(row.Counterparty, item.StaffName, StringComparison.OrdinalIgnoreCase)).ToList();
            ShowDrilldown("Staff Throughput · " + item.StaffName, "Staff member's handled tickets, completed orders, and contribution to branch output.", details, item.CompletedOrders, analytics.StaffPreviousTotal, item.StaffName + " · " + item.HandledOrders.ToString("N0", CultureInfo.CurrentCulture) + " handled · " + item.CompletedOrders.ToString("N0", CultureInfo.CurrentCulture) + " completed · " + item.EfficiencyShare.ToString("0.0", CultureInfo.CurrentCulture) + "% share");
        }

        private void OpenProductSummary()
        {
            if (analytics == null) return;
            var top = (analytics.CategoryMetrics ?? new List<BranchAnalyticsCategoryDto>()).OrderByDescending(item => item.Revenue).FirstOrDefault();
            if (top != null) OpenCategoryDrilldown(top);
            else ShowDrilldown("Product Mix & Revenue Share", "Product demand and revenue by category for the selected period.", analytics.ProductTransactions, analytics.ProductRevenueCurrentTotal, analytics.ProductRevenuePreviousTotal, "No product category sales");
        }

        private void OpenStaffSummary()
        {
            if (analytics == null) return;
            var top = (analytics.StaffMetrics ?? new List<BranchAnalyticsStaffDto>()).OrderByDescending(item => item.CompletedOrders).FirstOrDefault();
            if (top != null) OpenStaffDrilldown(top);
            else ShowDrilldown("Staff & Production Throughput", "Staff-attributed orders and production output for the selected period.", analytics.StaffTransactions, analytics.StaffCurrentTotal, analytics.StaffPreviousTotal, "No staff-attributed completions");
        }

        private void OpenKpiDrilldown(int index)
        {
            if (!SubscriptionFeatureGate.CanUseBusinessIntelligence) return;
            if (analytics == null) return;
            if (index == 0) ShowDrilldown("Total Period Revenue", "Revenue from paid branch transactions, compared with the previous period.", analytics.SalesTransactions, analytics.TotalRevenue, analytics.PreviousRevenue, "Branch revenue · " + ChangePercent(analytics.TotalRevenue, analytics.PreviousRevenue));
            else if (index == 1) ShowDrilldown("Total Orders Volume", "Completed ticket volume and average daily order count.", analytics.SalesTransactions, analytics.TotalOrderCount, analytics.PreviousOrderCount, "Orders · " + analytics.AverageDailyOrders.ToString("N1", CultureInfo.CurrentCulture) + " average per day");
            else if (index == 2) ShowDrilldown("Average Order Value", "Paid revenue per distinct ticket compared with the previous period.", analytics.SalesTransactions, analytics.AverageOrderValue, analytics.PreviousAverageOrderValue, "Average ticket value · PHP " + analytics.AverageOrderValue.ToString("N2", CultureInfo.CurrentCulture));
            else
            {
                var top = (analytics.CategoryMetrics ?? new List<BranchAnalyticsCategoryDto>()).OrderByDescending(item => item.Revenue).FirstOrDefault();
                if (top != null) OpenCategoryDrilldown(top);
            }
        }

        private void ShowDrilldown(string title, string description, IList<BranchAnalyticsDetailDto> details, decimal current, decimal previous, string driver)
        {
            var variance = previous == 0m ? (current == 0m ? "No activity in either period." : "New activity; no prior-period baseline.") : ChangePercent(current, previous) + " vs previous period";
            var insight = "Selected period: " + Convert.ToString(dateRange.SelectedItem) + " · " + Convert.ToString(category.SelectedItem) + "\r\n" +
                "Current: " + current.ToString("N2", CultureInfo.CurrentCulture) + " · " + variance + "\r\n" +
                "Peak driver: " + driver + "\r\n" + description;
            using (var dialog = new Form { Text = title, ClientSize = new Size(740, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true, BackColor = Color.White })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16), BackColor = Color.White };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                layout.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false }, 0, 0);
                var note = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(10, 6, 10, 6), Margin = new Padding(0, 0, 0, 6) };
                note.Controls.Add(new Label { Text = insight, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false });
                BorderPanel(note);
                layout.Controls.Add(note, 0, 1);
                var transactions = CreateGrid();
                transactions.AutoGenerateColumns = false;
                transactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Reference", HeaderText = "REFERENCE", FillWeight = 72 });
                transactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Counterparty", HeaderText = "CLIENT / STAFF", FillWeight = 92 });
                transactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Label", HeaderText = "PRODUCT / CATEGORY", FillWeight = 90 });
                transactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Detail", HeaderText = "DETAIL", FillWeight = 110 });
                transactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Value", HeaderText = "VALUE", FillWeight = 65, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
                transactions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Timestamp", HeaderText = "DATE", FillWeight = 76, DefaultCellStyle = new DataGridViewCellStyle { Format = "g" } });
                transactions.DataSource = details == null ? new List<BranchAnalyticsDetailDto>() : details.ToList();
                layout.Controls.Add(transactions, 0, 2);
                dialog.Controls.Add(layout);
                PrepareDialog(dialog);
                dialog.ShowDialog(this);
            }
        }

        private static List<BranchAnalyticsDetailDto> FilterDetails(IEnumerable<BranchAnalyticsDetailDto> details, string periodLabel)
        {
            DateTime date;
            if (!DateTime.TryParseExact(periodLabel, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) && !DateTime.TryParseExact(periodLabel, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return (details ?? Enumerable.Empty<BranchAnalyticsDetailDto>()).ToList();
            var monthly = periodLabel.Length == 7;
            return (details ?? Enumerable.Empty<BranchAnalyticsDetailDto>()).Where(item => item.Timestamp.HasValue && (monthly ? item.Timestamp.Value.Year == date.Year && item.Timestamp.Value.Month == date.Month : item.Timestamp.Value.Date == date.Date)).ToList();
        }

        private static string FormatAxisLabel(string label)
        {
            DateTime date;
            if (DateTime.TryParseExact(label, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return date.ToString("MMM", CultureInfo.CurrentCulture);
            if (DateTime.TryParseExact(label, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return date.ToString("MMM d", CultureInfo.CurrentCulture);
            return label ?? string.Empty;
        }

        private static string CompactCurrency(decimal value)
        {
            if (value >= 1000000m) return "PHP " + (value / 1000000m).ToString("0.#", CultureInfo.CurrentCulture) + "M";
            if (value >= 1000m) return "PHP " + (value / 1000m).ToString("0.#", CultureInfo.CurrentCulture) + "K";
            return "PHP " + value.ToString("0", CultureInfo.CurrentCulture);
        }

        private static void DrawEmpty(Graphics graphics, Rectangle bounds, string text)
        {
            using (var font = new Font("Segoe UI", 8.5F)) TextRenderer.DrawText(graphics, text, font, bounds, Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        private static void BorderPanel(Control panel)
        {
            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(203, 213, 225))) e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
        }

        private static void HookClick(Control control, Action action)
        {
            control.Cursor = Cursors.Hand;
            control.Click += delegate { action(); };
            foreach (Control child in control.Controls) HookClick(child, action);
        }
    }

    public sealed class BranchAnalyticsDto
    {
        public string BranchName { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal PreviousRevenue { get; set; }
        public decimal TotalOrderCount { get; set; }
        public decimal PreviousOrderCount { get; set; }
        public decimal AverageDailyOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal PreviousAverageOrderValue { get; set; }
        public string TopCategory { get; set; }
        public decimal TopCategoryShare { get; set; }
        public List<string> AvailableCategories { get; set; }
        public List<BranchAnalyticsCategoryDto> CategoryMetrics { get; set; }
        public List<BranchAnalyticsStaffDto> StaffMetrics { get; set; }
        public decimal ProductRevenueCurrentTotal { get; set; }
        public decimal ProductRevenuePreviousTotal { get; set; }
        public List<BranchMetricDto> SalesTrend { get; set; }
        public List<BranchMetricDto> ProductMix { get; set; }
        public List<BranchMetricDto> StaffThroughput { get; set; }
        public decimal SalesPreviousTotal { get; set; }
        public decimal ProductPreviousTotal { get; set; }
        public decimal StaffCurrentTotal { get; set; }
        public decimal StaffPreviousTotal { get; set; }
        public List<BranchAnalyticsDetailDto> SalesTransactions { get; set; }
        public List<BranchAnalyticsDetailDto> ProductTransactions { get; set; }
        public List<BranchAnalyticsDetailDto> StaffTransactions { get; set; }
    }

    public sealed class BranchAnalyticsCategoryDto
    {
        public string Category { get; set; }
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal SharePercent { get; set; }
        public decimal PreviousRevenue { get; set; }
    }

    public sealed class BranchAnalyticsStaffDto
    {
        public string StaffName { get; set; }
        public int HandledOrders { get; set; }
        public int CompletedOrders { get; set; }
        public decimal Revenue { get; set; }
        public decimal EfficiencyShare { get; set; }
    }

    public sealed class BranchAnalyticsDetailDto
    {
        public string Reference { get; set; }
        public string Counterparty { get; set; }
        public string Label { get; set; }
        public string Detail { get; set; }
        public decimal Value { get; set; }
        public DateTime? Timestamp { get; set; }
    }
}
