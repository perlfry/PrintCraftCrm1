using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.Admin
{
    public sealed class BiSalesAnalyticsForm : AdminFormBase
    {
        private ComboBox branch;
        private DateTimePicker fromDate;
        private DateTimePicker toDate;
        private Label[] values;
        private Label[] badges;
        private Label[] details;
        private Dictionary<string, object> currentSummary;
        private Dictionary<string, DataTable> currentCharts = new Dictionary<string, DataTable>(StringComparer.OrdinalIgnoreCase);

        public BiSalesAnalyticsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "BI & Sales Analytics")
        {
            BuildPage(); LoadBranches(); RefreshAnalytics();
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            var title = new Label { Text = "BI & Sales Analytics", AutoSize = false, Location = new Point(0, 1), Size = new Size(360, 30), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), AutoEllipsis = true };
            var subtitle = new Label { Text = "A complete view of sales, orders, and branch profitability.", AutoSize = false, Location = new Point(1, 35), Size = new Size(390, 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true };
            heading.Controls.Add(title); heading.Controls.Add(subtitle);
            var filters = new Panel { Size = new Size(426, 58), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Canvas };
            branch = new ComboBox { Width = 158, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Location = new Point(0, 20) };
            fromDate = new DateTimePicker { Width = 124, Height = 36, Format = DateTimePickerFormat.Short, Value = SubscriptionFeatureGate.CanUseBusinessIntelligence ? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) : DateTime.Today.AddMonths(-1), Font = new Font("Segoe UI", 8.5F), Location = new Point(168, 20) };
            toDate = new DateTimePicker { Width = 124, Height = 36, Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 8.5F), Location = new Point(302, 20) };
            fromDate.Enabled = true;
            toDate.Enabled = true;
            branch.Enabled = true;
            filters.Controls.Add(new Label { Text = "Branch", AutoSize = true, Location = new Point(0, 2), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            filters.Controls.Add(new Label { Text = "From", AutoSize = true, Location = new Point(168, 2), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            filters.Controls.Add(new Label { Text = "To", AutoSize = true, Location = new Point(302, 2), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            filters.Controls.Add(branch); filters.Controls.Add(fromDate); filters.Controls.Add(toDate); heading.Controls.Add(filters);
            heading.Resize += delegate { filters.Left = Math.Max(0, heading.ClientSize.Width - filters.Width); title.Width = Math.Max(180, filters.Left - 18); subtitle.Width = title.Width; };
            layout.Controls.Add(heading, 0, 0);
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            values = new Label[4]; badges = new Label[4]; details = new Label[4]; var titles = new[] { "Gross Revenue", "Total Orders", "At-Risk Clients", "Active Clients" };
            var detailTexts = new[] { "Total sales in selected period", "Completed & active print jobs", "No purchase in the last 60 days", "Customers with orders in period" };
            for (var i = 0; i < values.Length; i++)
            {
                var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8) };
                card.Cursor = Cursors.Hand;
                var cardTitle = new Label { Text = titles[i], AutoSize = false, Location = new Point(12, 10), Size = new Size(170, 20), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, Cursor = Cursors.Hand };
                card.Controls.Add(cardTitle);
                badges[i] = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 9), Size = new Size(92, 20), Font = new Font("Segoe UI", 7F, FontStyle.Bold), Cursor = Cursors.Hand };
                card.Controls.Add(badges[i]);
                var badge = badges[i];
                values[i] = new Label { Text = "—", AutoSize = false, Location = new Point(12, 36), Size = new Size(240, 34), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), AutoEllipsis = true, Cursor = Cursors.Hand };
                card.Controls.Add(values[i]);
                details[i] = new Label { Text = detailTexts[i], AutoSize = false, Location = new Point(12, 78), Size = new Size(240, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true, Cursor = Cursors.Hand };
                card.Controls.Add(details[i]);
                var metricValue = values[i];
                var metricDetail = details[i];
                card.Resize += delegate { if (!card.IsDisposed) { badge.Left = card.ClientSize.Width - badge.Width - 12; cardTitle.Width = Math.Max(75, badge.Left - cardTitle.Left - 8); metricValue.Width = Math.Max(80, card.ClientSize.Width - 24); metricDetail.Width = Math.Max(80, card.ClientSize.Width - 24); FitMetricValue(metricValue, metricValue.Width); } };
                var module = i == 0 ? "Executive Reports" : i == 1 ? "Service Catalog" : i == 2 ? "Promos & Discounts" : "Client Tiers";
                EventHandler navigate = delegate { OpenModule(module); };
                AddClickHandler(card, navigate);
                card.MouseEnter += delegate { card.BorderColor = Orange; card.Invalidate(); };
                card.MouseLeave += delegate { card.BorderColor = Border; card.Invalidate(); };
                metrics.Controls.Add(card, i, 0);
            }
            layout.Controls.Add(metrics, 0, 1);
            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Canvas, Margin = new Padding(0, 5, 0, 5) };
            for (var i = 0; i < 3; i++) charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F)); for (var i = 0; i < 2; i++) charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            var chartTitles = new[] { "Monthly Revenue Trend", "Sales by Print Category", "Customer Activity Breakdown", "Branch Revenue Comparison", "Order Status Pipeline", "Material Cost vs. Gross Margin" };
            var chartKeys = new[] { "monthlyRevenue", "serviceVolume", "customerActivity", "branchComparison", "orderPipeline", "costProfit" };
            var chartSubtitles = new[] { "Paid revenue by branch · selected period", "Billed sales · selected period", "Returning, new, and at-risk clients", "Paid revenue by active branch", "Queued through completed jobs", "PHP · gross margin and material cost" };
            var chartKinds = new[] { "line", "column", "donut", "horizontal", "funnel", "area" };
            var chartDescriptions = new[]
            {
                "Tracks monthly paid revenue by active branch. Use changes across months to compare demand and spot branches that need operational support.",
                "Compares billed sales across print categories. Category mix helps prioritize service capacity, pricing, and material availability.",
                "Shows active customers by purchase recency and history. A larger at-risk segment signals a need for timely retention outreach.",
                "Compares paid revenue for active branches over the selected dates. Use the spread to review branch performance and resource allocation.",
                "Counts orders at each production stage. A buildup in an early stage can identify a queue or capacity bottleneck.",
                "Compares paid revenue after material cost with material spending. Review cost-heavy periods for pricing or purchasing opportunities."
            };
            for (var i = 0; i < chartTitles.Length; i++)
            {
                charts.Controls.Add(ChartCard(chartTitles[i], chartSubtitles[i], chartKeys[i], chartKinds[i], chartDescriptions[i]), i % 3, i / 3);
            }
            layout.Controls.Add(charts, 0, 2); PageHost.Controls.Add(layout);
            branch.SelectedIndexChanged += delegate { RefreshAnalytics(); };
            fromDate.ValueChanged += delegate { RefreshAnalytics(); };
            toDate.ValueChanged += delegate { RefreshAnalytics(); };
        }

        private void LoadBranches()
        {
            try
            {
                var result = ApiGetRows("api/admin/lookups?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                branch.Items.Clear(); branch.Items.Add("All branches");
                foreach (var row in result) if (row.ContainsKey("BranchName")) branch.Items.Add(Convert.ToString(row["BranchName"]));
                if (branch.Items.Count > 0) branch.SelectedIndex = 0;
            }
            catch (Exception exception) { MessageBox.Show(this, "The branch list could not be loaded. " + exception.Message, "Admin data error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void RefreshAnalytics()
        {
            if (branch == null || branch.Items.Count == 0 || branch.SelectedIndex < 0 || fromDate == null || toDate == null) return;
            if (fromDate.Value.Date > toDate.Value.Date)
            {
                toDate.Value = fromDate.Value.Date;
                return;
            }
            try
            {
                var branchName = branch.SelectedIndex > 0 ? Convert.ToString(branch.SelectedItem) : string.Empty;
                var path = "api/admin/analytics?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + "&branchName=" + Q(branchName)
                    + "&fromDate=" + Q(fromDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
                    + "&toDate=" + Q(toDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
                var response = ApiGet<Dictionary<string, object>>(path);
                var summary = response == null ? null : response.ContainsKey("summary") ? response["summary"] as Dictionary<string, object> : null;
                var chartData = response == null ? null : response.ContainsKey("charts") ? response["charts"] as Dictionary<string, object> : null;
                if (summary == null || chartData == null) throw new InvalidOperationException("The analytics service returned an incomplete response.");
                currentSummary = summary;
                currentCharts = chartData.ToDictionary(pair => pair.Key, pair => ToDataTable(pair.Value), StringComparer.OrdinalIgnoreCase);
                var revenue = Metric(summary, "grossRevenue");
                var orderCount = Metric(summary, "totalOrders");
                var atRisk = Metric(summary, "atRiskClients");
                var activeClients = Metric(summary, "activeClients");
                values[0].Text = "PHP " + revenue.ToString("N2", System.Globalization.CultureInfo.CurrentCulture);
                values[1].Text = orderCount.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " orders";
                values[2].Text = atRisk.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);
                values[3].Text = activeClients.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " clients";
                for (var i = 0; i < values.Length; i++) FitMetricValue(values[i], values[i].Width);
                SetBadge(0, revenue > 0 ? "Active" : "No sales", revenue == 0);
                SetBadge(1, orderCount > 0 ? "On track" : "No orders", orderCount == 0);
                SetBadge(2, atRisk == 0 ? "Healthy" : "Needs action", atRisk > 0);
                SetBadge(3, activeClients > 0 ? "Growing" : "Quiet", activeClients == 0);
                details[0].Text = "Total sales in selected period";
                details[1].Text = "Completed & active print jobs";
                details[2].Text = "No purchase in the last 60 days";
                details[3].Text = "Customers with orders in period";
                foreach (Control control in PageHost.Controls) SetChartData(control, chartData);
            }
            catch (Exception exception) { MessageBox.Show(this, "Analytics could not be loaded. " + exception.Message, "Admin data error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void SetBadge(int index, string text, bool warning)
        {
            badges[index].Text = text;
            badges[index].BackColor = warning ? Color.FromArgb(254, 243, 199) : Color.FromArgb(220, 252, 231);
            badges[index].ForeColor = warning ? Color.FromArgb(180, 83, 9) : Color.FromArgb(21, 128, 61);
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
                label.Font = current;
                label.Tag = current;
            }
        }

        private static decimal Metric(Dictionary<string, object> summary, string name)
        {
            object value;
            return summary.TryGetValue(name, out value) && value != null ? Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture) : 0m;
        }

        private static void SetChartData(Control control, Dictionary<string, object> data)
        {
            var plot = control as Panel;
            if (plot != null && data.ContainsKey(plot.Name))
            {
                var current = plot.Tag as Tuple<string, DataTable>;
                var table = ToDataTable(data[plot.Name]);
                if (current != null && current.Item1 == "area" && table.Columns.Contains("GrossRevenue") && table.Columns.Contains("MaterialCost"))
                {
                    if (!table.Columns.Contains("GrossMargin")) table.Columns.Add("GrossMargin", typeof(decimal));
                    foreach (DataRow row in table.Rows) row["GrossMargin"] = Convert.ToDecimal(row["GrossRevenue"]) - Convert.ToDecimal(row["MaterialCost"]);
                }
                plot.Tag = Tuple.Create(current == null ? string.Empty : current.Item1, table);
                plot.Invalidate(); return;
            }
            foreach (Control child in control.Controls) SetChartData(child, data);
        }

        private void ShowChartAnalysis(string key, string title, string description)
        {
            DataTable data;
            currentCharts.TryGetValue(key, out data);
            data = data ?? new DataTable();
            var valueColumn = FindColumn(data, "Value") ?? FindColumn(data, "GrossRevenue") ?? FindColumn(data, "GrossMargin");
            var topRow = valueColumn == null ? null : data.Rows.Cast<DataRow>().OrderByDescending(row => ReadNumber(row, valueColumn)).FirstOrDefault();
            var topDriver = topRow == null ? "No leading value" : ReadLabel(topRow) + " · PHP " + ReadNumber(topRow, valueColumn).ToString("N2");
            var currentRevenue = currentSummary == null ? 0m : Metric(currentSummary, "grossRevenue");
            var previousRevenue = currentSummary == null ? 0m : Metric(currentSummary, "previousGrossRevenue");
            var variance = previousRevenue == 0m ? (currentRevenue == 0m ? "No change" : "New activity") : ((currentRevenue - previousRevenue) / previousRevenue).ToString("P1", System.Globalization.CultureInfo.CurrentCulture);
            var recommendation = key == "orderPipeline" ? "Review queues with the largest order counts and rebalance production capacity."
                : key == "customerActivity" ? "Prioritize outreach to at-risk clients and follow up with new customers."
                : key == "serviceVolume" ? "Align staffing and material purchasing with the highest-volume print categories."
                : key == "costProfit" ? "Review periods where material cost approaches or exceeds gross margin."
                : key == "branchComparison" ? "Compare the leading branch's practices with lower-revenue branches."
                : "Compare the selected period with the prior period and investigate changes in branch demand.";

            using (var dialog = new Form
            {
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(820, 520),
                MinimumSize = new Size(680, 440),
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            })
            {
                var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Navy, Padding = new Padding(18, 9, 18, 8) };
                header.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 25, ForeColor = Color.White, Font = new Font("Segoe UI", 15F, FontStyle.Bold), AutoEllipsis = true });
                header.Controls.Add(new Label { Text = "STRATEGIC CHART ANALYSIS", Dock = DockStyle.Bottom, Height = 16, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(18, 12, 18, 10), BackColor = Color.White };
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));
                content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
                content.Controls.Add(new Label { Text = description, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);

                var insights = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
                for (var i = 0; i < 3; i++) insights.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
                insights.Controls.Add(AnalysisCard("Period-over-period", variance, "Gross revenue change"), 0, 0);
                insights.Controls.Add(AnalysisCard("Top revenue driver", topDriver, "Highest chart value"), 1, 0);
                insights.Controls.Add(AnalysisCard("Recommendation", recommendation, "Suggested action"), 2, 0);
                content.Controls.Add(insights, 0, 1);

                var grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AutoGenerateColumns = true,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    BackgroundColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    GridColor = Border,
                    RowHeadersVisible = false,
                    EnableHeadersVisualStyles = false,
                    ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252), ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold) },
                    DefaultCellStyle = new DataGridViewCellStyle { ForeColor = Navy, Font = new Font("Segoe UI", 8F), SelectionBackColor = Color.FromArgb(255, 237, 213), SelectionForeColor = Navy },
                    DataSource = data
                };
                ApplyAdminGridStyle(grid);
                content.Controls.Add(grid, 0, 2);
                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
                var close = ActionButton("Close", false); close.Size = new Size(92, 34); close.Anchor = AnchorStyles.Right | AnchorStyles.Bottom; close.Click += delegate { dialog.Close(); };
                footer.Controls.Add(close); footer.Resize += delegate { close.Location = new Point(footer.ClientSize.Width - close.Width, (footer.ClientSize.Height - close.Height) / 2); };
                content.Controls.Add(footer, 0, 3);
                dialog.Controls.Add(content);
                dialog.Controls.Add(header);
                PrintCraftCrm.UI.SaaSThemeHelper.ConfigureBorderlessModal(dialog, close);
                dialog.ShowDialog(this);
            }
        }

        private static Control AnalysisCard(string title, string value, string caption)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 8, 0), Padding = new Padding(8, 5, 8, 4) };
            card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 16, ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold), AutoEllipsis = true });
            card.Controls.Add(new Label { Text = value, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft });
            card.Controls.Add(new Label { Text = caption, Dock = DockStyle.Bottom, Height = 14, ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), AutoEllipsis = true });
            return card;
        }

        private Control ChartCard(string title, string subtitle, string key, string kind, string description)
        {
            var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 0, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 9, 9), Padding = new Padding(10), Cursor = Cursors.Hand };
            var header = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, AutoSize = false, Location = new Point(0, 0), Size = new Size(360, 20), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, Cursor = Cursors.Hand });
            header.Controls.Add(new Label { Text = subtitle, AutoSize = false, Location = new Point(0, 21), Size = new Size(360, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true, Cursor = Cursors.Hand });
            var plot = new Panel { Name = key, Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Tag = Tuple.Create(kind, (DataTable)null), Cursor = Cursors.Hand };
            plot.Paint += Chart_Paint;
            card.Controls.Add(plot); card.Controls.Add(header);
            EventHandler openAnalysis = delegate { ShowChartAnalysis(key, title, description); };
            AddClickHandler(card, openAnalysis);
            card.MouseEnter += delegate { card.BorderColor = Orange; card.Invalidate(); };
            card.MouseLeave += delegate { card.BorderColor = Border; card.Invalidate(); };
            card.Resize += delegate { foreach (Control control in header.Controls) control.Width = Math.Max(40, header.ClientSize.Width); };
            return card;
        }

        private static void AddClickHandler(Control control, EventHandler handler)
        {
            control.Click += handler;
            foreach (Control child in control.Controls) AddClickHandler(child, handler);
        }

        private static void Chart_Paint(object sender, PaintEventArgs e)
        {
            var plot = sender as Panel;
            var model = plot == null ? null : plot.Tag as Tuple<string, DataTable>;
            if (model == null || plot.ClientSize.Width < 40 || plot.ClientSize.Height < 45) return;
            var data = model.Item2;
            if (data == null || data.Rows.Count == 0)
            {
                DrawChartText(e.Graphics, "No transactions in this selection", 8F, FontStyle.Regular, new Rectangle(4, 4, plot.ClientSize.Width - 8, plot.ClientSize.Height - 8), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            switch (model.Item1)
            {
                case "line": DrawLineChart(e.Graphics, plot.ClientSize, data); break;
                case "column": DrawColumnChart(e.Graphics, plot.ClientSize, data); break;
                case "donut": DrawDonutChart(e.Graphics, plot.ClientSize, data); break;
                case "horizontal": DrawComparisonChart(e.Graphics, plot.ClientSize, data); break;
                case "funnel": DrawFunnelChart(e.Graphics, plot.ClientSize, data); break;
                case "area": DrawAreaChart(e.Graphics, plot.ClientSize, data); break;
            }
        }

        private static void DrawLineChart(Graphics graphics, Size size, DataTable data)
        {
            var valueColumn = FindColumn(data, "Value");
            if (valueColumn == null || !data.Columns.Contains("Branch") || !data.Columns.Contains("Label")) return;
            var plot = new Rectangle(32, 8, Math.Max(10, size.Width - 42), Math.Max(10, size.Height - 38));
            DrawChartGrid(graphics, plot);
            var maximum = data.Rows.Cast<DataRow>().Select(row => ReadNumber(row, valueColumn)).DefaultIfEmpty(1d).Max();
            maximum = Math.Max(1d, maximum);
            var labels = data.Rows.Cast<DataRow>().Select(row => ReadCell(row, "Label")).Distinct().OrderBy(label => label, StringComparer.Ordinal).ToList();
            var series = data.Rows.Cast<DataRow>().GroupBy(row => ReadCell(row, "Branch")).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase).ToList();
            foreach (var group in series)
            {
                var amounts = group.ToDictionary(row => ReadCell(row, "Label"), row => ReadNumber(row, valueColumn), StringComparer.Ordinal);
                var points = new List<PointF>();
                for (var i = 0; i < labels.Count; i++)
                {
                    double amount;
                    amounts.TryGetValue(labels[i], out amount);
                    var x = plot.Left + (labels.Count == 1 ? plot.Width / 2F : i * plot.Width / (float)(labels.Count - 1));
                    points.Add(new PointF(x, plot.Bottom - (float)(amount / maximum) * plot.Height));
                }
                var color = BranchColor(group.Key);
                using (var pen = new Pen(color, 2F)) if (points.Count > 1) graphics.DrawLines(pen, points.ToArray());
                using (var brush = new SolidBrush(color)) foreach (var point in points) graphics.FillEllipse(brush, point.X - 2.5F, point.Y - 2.5F, 5, 5);
            }
            var slot = plot.Width / Math.Max(1, labels.Count);
            for (var i = 0; i < labels.Count; i++) DrawChartText(graphics, MonthLabel(labels[i]), 6F, FontStyle.Regular, new Rectangle(plot.Left + i * slot, plot.Bottom + 3, slot, 14), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            DrawLineLegend(graphics, size, series.Select(group => group.Key).ToList());
        }

        private static void DrawColumnChart(Graphics graphics, Size size, DataTable data)
        {
            var valueColumn = FindColumn(data, "Value");
            if (valueColumn == null) return;
            var plot = new Rectangle(20, 26, Math.Max(10, size.Width - 30), Math.Max(10, size.Height - 58));
            var maximum = Math.Max(1d, data.Rows.Cast<DataRow>().Select(row => ReadNumber(row, valueColumn)).DefaultIfEmpty(1d).Max());
            DrawChartGrid(graphics, plot);
            var slot = plot.Width / Math.Max(1, data.Rows.Count);
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var value = ReadNumber(data.Rows[i], valueColumn); var height = (float)(plot.Height * value / maximum); var barWidth = Math.Max(10, (int)(slot * 0.48));
                var rect = new Rectangle(plot.Left + i * slot + (slot - barWidth) / 2, plot.Bottom - (int)height, barWidth, (int)Math.Max(2, height));
                using (var path = RoundedRectPath(rect, Math.Min(6, barWidth / 2))) using (var brush = new SolidBrush(i == 0 ? Orange : Navy)) graphics.FillPath(brush, path);
                DrawChartText(graphics, "PHP " + value.ToString("N0"), 6.5F, FontStyle.Bold, new Rectangle(rect.Left - 20, rect.Top - 18, rect.Width + 40, 16), Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
                DrawChartText(graphics, ReadLabel(data.Rows[i]), 6F, FontStyle.Regular, new Rectangle(plot.Left + i * slot, plot.Bottom + 3, slot, 25), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak);
            }
        }

        private static void DrawDonutChart(Graphics graphics, Size size, DataTable data)
        {
            var valueColumn = FindColumn(data, "Value");
            if (valueColumn == null) return;
            var diameter = Math.Max(32, Math.Min(size.Height - 24, size.Width / 2)); var x = Math.Max(4, (size.Width - diameter) / 2 - 35); var y = Math.Max(2, (size.Height - diameter) / 2);
            var total = data.Rows.Cast<DataRow>().Sum(row => ReadNumber(row, valueColumn));
            if (total <= 0) return;
            var start = -90F;
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var sweep = (float)(ReadNumber(data.Rows[i], valueColumn) * 360 / total);
                using (var brush = new SolidBrush(SegmentColor(ReadLabel(data.Rows[i])))) graphics.FillPie(brush, x, y, diameter, diameter, start, sweep);
                start += sweep;
            }
            var hole = new Rectangle(x + diameter / 4, y + diameter / 4, diameter / 2, diameter / 2);
            using (var brush = new SolidBrush(Color.White)) graphics.FillEllipse(brush, hole);
            var active = data.Rows.Cast<DataRow>().Where(row => !string.Equals(ReadLabel(row), "At risk", StringComparison.OrdinalIgnoreCase)).Sum(row => ReadNumber(row, valueColumn));
            DrawChartText(graphics, active.ToString("N0"), 9F, FontStyle.Bold, new Rectangle(hole.Left + 2, hole.Top + hole.Height / 2 - 13, hole.Width - 4, 16), Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            DrawChartText(graphics, "active", 6F, FontStyle.Regular, new Rectangle(hole.Left + 2, hole.Top + hole.Height / 2 + 2, hole.Width - 4, 12), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            var legendX = x + diameter + 12; var legendY = y + 8;
            for (var i = 0; i < data.Rows.Count; i++)
            {
                using (var brush = new SolidBrush(SegmentColor(ReadLabel(data.Rows[i])))) graphics.FillRectangle(brush, legendX, legendY + i * 31, 9, 9);
                var countText = ReadNumber(data.Rows[i], valueColumn).ToString("N0");
                DrawChartText(graphics, ReadLabel(data.Rows[i]), 6.5F, FontStyle.Regular, new Rectangle(legendX + 14, legendY + i * 31 - 4, Math.Max(35, size.Width - legendX - 70), 22), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                DrawChartText(graphics, countText, 6.5F, FontStyle.Bold, new Rectangle(size.Width - 48, legendY + i * 31 - 4, 44, 22), Navy, TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawComparisonChart(Graphics graphics, Size size, DataTable data)
        {
            var valueColumn = FindColumn(data, "Value");
            if (valueColumn == null) return;
            var maximum = Math.Max(1d, data.Rows.Cast<DataRow>().Select(row => ReadNumber(row, valueColumn)).DefaultIfEmpty(1d).Max());
            var rowHeight = Math.Max(24, (size.Height - 40) / Math.Max(1, data.Rows.Count)); var labelWidth = Math.Min(84, size.Width / 3); var barLeft = labelWidth + 7; var barWidth = Math.Max(10, size.Width - barLeft - 68);
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var y = 8 + i * rowHeight; var value = ReadNumber(data.Rows[i], valueColumn);
                DrawChartText(graphics, ReadLabel(data.Rows[i]), 6.5F, FontStyle.Regular, new Rectangle(0, y, labelWidth, 20), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                var track = new Rectangle(barLeft, y + 3, barWidth, 12);
                using (var trackPath = RoundedRectPath(track, 6)) using (var trackBrush = new SolidBrush(Color.FromArgb(241, 245, 249))) graphics.FillPath(trackBrush, trackPath);
                var fill = new Rectangle(barLeft, y + 3, Math.Max(2, (int)(barWidth * value / maximum)), 12);
                using (var fillPath = RoundedRectPath(fill, 6)) using (var brush = new SolidBrush(i == 0 ? Orange : Navy)) graphics.FillPath(brush, fillPath);
                DrawChartText(graphics, "PHP " + value.ToString("N0"), 6F, FontStyle.Bold, new Rectangle(barLeft + barWidth + 4, y, Math.Max(1, size.Width - barLeft - barWidth - 4), 20), Navy, TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            }
            var top = data.Rows.Cast<DataRow>().OrderByDescending(row => ReadNumber(row, valueColumn)).FirstOrDefault();
            if (top != null)
            {
                var total = data.Rows.Cast<DataRow>().Sum(row => ReadNumber(row, valueColumn));
                var share = total <= 0 ? 0 : ReadNumber(top, valueColumn) / total;
                DrawChartText(graphics, "Leading branch: " + ReadLabel(top) + " · " + share.ToString("P0"), 6F, FontStyle.Bold, new Rectangle(0, size.Height - 17, size.Width, 15), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawFunnelChart(Graphics graphics, Size size, DataTable data)
        {
            var valueColumn = FindColumn(data, "Value");
            if (valueColumn == null) return;
            var centerX = size.Width / 2; var maxWidth = Math.Max(100, size.Width - 24); var rowHeight = Math.Max(20, (size.Height - 30) / Math.Max(1, data.Rows.Count)); var maximum = Math.Max(1d, data.Rows.Cast<DataRow>().Select(row => ReadNumber(row, valueColumn)).DefaultIfEmpty(1).Max());
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var value = ReadNumber(data.Rows[i], valueColumn); var y = 4 + i * rowHeight; var width = Math.Min(maxWidth, Math.Max(60, (int)(maxWidth * value / maximum))); var left = centerX - width / 2;
                using (var path = new GraphicsPath()) using (var brush = new SolidBrush(Orange)) { path.AddPolygon(new[] { new Point(left, y), new Point(left + width, y), new Point(left + width - 8, y + Math.Min(18, rowHeight - 2)), new Point(left + 8, y + Math.Min(18, rowHeight - 2)) }); graphics.FillPath(brush, path); }
                DrawChartText(graphics, ReadLabel(data.Rows[i]) + "   " + value.ToString("N0"), 7F, FontStyle.Bold, new Rectangle(left, y, width, 18), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            var completed = data.Rows.Cast<DataRow>().FirstOrDefault(row => string.Equals(ReadLabel(row), "Completed", StringComparison.OrdinalIgnoreCase));
            DrawChartText(graphics, "Completed orders: " + (completed == null ? "0" : ReadNumber(completed, valueColumn).ToString("N0")), 6.5F, FontStyle.Bold, new Rectangle(0, size.Height - 16, size.Width, 15), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static void DrawAreaChart(Graphics graphics, Size size, DataTable data)
        {
            var revenueColumn = FindColumn(data, "GrossMargin"); var costColumn = FindColumn(data, "MaterialCost");
            if (revenueColumn == null || costColumn == null) return;
            var plot = new Rectangle(34, 21, Math.Max(10, size.Width - 48), Math.Max(10, size.Height - 55)); var maximum = 1d;
            foreach (DataRow row in data.Rows) maximum = Math.Max(maximum, Math.Max(ReadNumber(row, revenueColumn), ReadNumber(row, costColumn)));
            DrawChartGrid(graphics, plot);
            var cost = new List<PointF>(); var profit = new List<PointF>();
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var x = plot.Left + (data.Rows.Count == 1 ? plot.Width / 2F : i * plot.Width / (float)(data.Rows.Count - 1));
                cost.Add(new PointF(x, plot.Bottom - (float)(ReadNumber(data.Rows[i], costColumn) / maximum) * plot.Height));
                profit.Add(new PointF(x, plot.Bottom - (float)(Math.Max(0, ReadNumber(data.Rows[i], revenueColumn)) / maximum) * plot.Height));
                DrawChartText(graphics, MonthLabel(ReadLabel(data.Rows[i])), 7F, FontStyle.Regular, new Rectangle((int)x - 24, plot.Bottom + 4, 48, 16), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            }
            DrawAreaSeries(graphics, plot, profit, Color.FromArgb(80, 15, 23, 42), Navy);
            DrawAreaSeries(graphics, plot, cost, Color.FromArgb(85, 249, 115, 22), Orange);
            DrawChartLegend(graphics, size, new[] { "Gross margin", "Material cost" }, new[] { Navy, Orange });
        }

        private static void DrawAreaSeries(Graphics graphics, Rectangle plot, List<PointF> points, Color fill, Color line)
        {
            if (points.Count == 0) return;
            var polygon = new List<PointF>(points); polygon.Add(new PointF(points[points.Count - 1].X, plot.Bottom)); polygon.Add(new PointF(points[0].X, plot.Bottom));
            using (var path = new GraphicsPath()) using (var brush = new SolidBrush(fill)) using (var pen = new Pen(line, 1.8F)) { path.AddPolygon(polygon.ToArray()); graphics.FillPath(brush, path); if (points.Count > 1) graphics.DrawLines(pen, points.ToArray()); }
        }

        private static void DrawChartGrid(Graphics graphics, Rectangle plot)
        {
            using (var pen = new Pen(Color.FromArgb(226, 232, 240))) for (var i = 0; i < 4; i++) graphics.DrawLine(pen, plot.Left, plot.Top + i * plot.Height / 3, plot.Right, plot.Top + i * plot.Height / 3);
        }

        private static void DrawChartLegend(Graphics graphics, Size size, string[] labels, Color[] colors)
        {
            var totalWidth = labels.Length * 100; var x = Math.Max(6, (size.Width - totalWidth) / 2); var y = size.Height - 15;
            for (var i = 0; i < labels.Length; i++)
            {
                using (var brush = new SolidBrush(colors[i])) graphics.FillRectangle(brush, x + i * 100, y + 3, 9, 8);
                DrawChartText(graphics, labels[i], 6.5F, FontStyle.Regular, new Rectangle(x + i * 100 + 13, y - 2, 84, 16), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawChartText(Graphics graphics, string text, float size, FontStyle style, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            using (var font = new Font("Segoe UI", size, style)) TextRenderer.DrawText(graphics, text ?? string.Empty, font, bounds, color, flags);
        }

        private static DataColumn FindColumn(DataTable table, string name)
        {
            return table.Columns.Contains(name) ? table.Columns[name] : null;
        }

        private static string ReadCell(DataRow row, string name)
        {
            return row != null && row.Table.Columns.Contains(name) && !row.IsNull(name) ? Convert.ToString(row[name]) ?? string.Empty : string.Empty;
        }

        private static Color BranchColor(string branchName)
        {
            if (branchName.IndexOf("main", StringComparison.OrdinalIgnoreCase) >= 0) return Navy;
            if (branchName.IndexOf("north", StringComparison.OrdinalIgnoreCase) >= 0) return Orange;
            if (branchName.IndexOf("south", StringComparison.OrdinalIgnoreCase) >= 0) return Color.FromArgb(16, 185, 129);
            var palette = new[] { Navy, Orange, Color.FromArgb(16, 185, 129), Color.FromArgb(59, 130, 246) };
            return palette[(int)((uint)StringComparer.OrdinalIgnoreCase.GetHashCode(branchName ?? string.Empty) % (uint)palette.Length)];
        }

        private static Color SegmentColor(string label)
        {
            if (string.Equals(label, "Returning", StringComparison.OrdinalIgnoreCase)) return Navy;
            if (string.Equals(label, "New", StringComparison.OrdinalIgnoreCase)) return Orange;
            return Color.FromArgb(16, 185, 129);
        }

        private static string MonthLabel(string value)
        {
            DateTime month;
            return DateTime.TryParseExact(value, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out month)
                ? month.ToString("MMM", System.Globalization.CultureInfo.InvariantCulture)
                : value;
        }

        private static GraphicsPath RoundedRectPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var diameter = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
            if (diameter <= 1)
            {
                path.AddRectangle(bounds);
                return path;
            }
            var arc = new Rectangle(bounds.X, bounds.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void DrawLineLegend(Graphics graphics, Size size, List<string> branches)
        {
            if (branches.Count == 0) return;
            var shown = Math.Min(3, branches.Count);
            var slot = Math.Max(55, size.Width / shown);
            for (var i = 0; i < shown; i++)
            {
                var x = 6 + i * slot;
                using (var brush = new SolidBrush(BranchColor(branches[i]))) graphics.FillRectangle(brush, x, size.Height - 10, 8, 7);
                DrawChartText(graphics, branches[i], 6F, FontStyle.Regular, new Rectangle(x + 11, size.Height - 14, Math.Max(30, slot - 14), 14), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            if (branches.Count > shown) DrawChartText(graphics, "+" + (branches.Count - shown), 6F, FontStyle.Bold, new Rectangle(size.Width - 30, size.Height - 14, 26, 14), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
        }

        private static double ReadNumber(DataRow row, DataColumn column)
        {
            return row == null || column == null || row.IsNull(column) ? 0d : Convert.ToDouble(row[column]);
        }

        private static string ReadLabel(DataRow row)
        {
            var column = row == null ? null : row.Table.Columns.Contains("Label") ? row.Table.Columns["Label"] : null;
            return column == null || row.IsNull(column) ? string.Empty : Convert.ToString(row[column]);
        }
    }
}
