using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminSalesAnalyticsForm : SuperAdminPageForm
    {
        private readonly List<Panel> plots = new List<Panel>();
        private SuperAdminSalesAnalyticsDto analytics;
        private ComboBox branchFilter;
        private DateTimePicker fromDate;
        private DateTimePicker toDate;
        private Label[] metricValues;
        private Label[] metricChanges;
        private StatusPillLabel[] metricStatuses;
        private readonly FrontDeskRepository repository = new FrontDeskRepository();
        private bool loadingFilters;
        private string selectedBranchName = "All branches";
        private readonly Timer refreshTimer = new Timer { Interval = 60000 };

        public SuperAdminSalesAnalyticsForm(System.Data.DataRow user, LoginForm loginForm) : base(user, loginForm, "View Sales Analytics")
        {
            BuildPage(); LoadBranches(); LoadAnalytics();
            refreshTimer.Tick += delegate { LoadAnalytics(); };
            VisibleChanged += delegate { if (Visible) refreshTimer.Start(); else refreshTimer.Stop(); };
            FormClosed += delegate { refreshTimer.Stop(); refreshTimer.Dispose(); };
        }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = PageHeading("Sales Analytics", "Compare branch sales, order volume, and profitability across the network.");
            var generate = new Button { Text = "Generate Report", Width = 140, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, Anchor = AnchorStyles.Top | AnchorStyles.Right, UseMnemonic = false };
            generate.FlatAppearance.BorderColor = Orange; generate.FlatAppearance.MouseOverBackColor = Color.FromArgb(234, 88, 12); generate.Click += delegate { ShowReportModal(); };
            heading.Controls.Add(generate); heading.Resize += delegate { generate.Left = heading.ClientSize.Width - generate.Width; };
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(BuildFilters(), 0, 1);
            layout.Controls.Add(BuildKpis(), 0, 2);
            layout.Controls.Add(BuildCharts(), 0, 3);
            PageHost.Controls.Add(layout);
        }

        private Control BuildFilters()
        {
            var card = Surface(); card.Padding = new Padding(10, 7, 10, 7); card.Margin = new Padding(0, 0, 0, 8);
            var row = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            branchFilter = new ComboBox { Width = 220, Height = 34, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 3, 14, 0) };
            fromDate = new DateTimePicker { Width = 135, Format = DateTimePickerFormat.Short, Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5), Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 3, 12, 0) };
            toDate = new DateTimePicker { Width = 135, Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 3, 12, 0) };
            row.Controls.Add(FilterField("Branch", branchFilter, 242)); row.Controls.Add(FilterField("From", fromDate, 158)); row.Controls.Add(FilterField("To", toDate, 158));
            branchFilter.SelectedIndexChanged += delegate { if (!loadingFilters) LoadAnalytics(); };
            fromDate.ValueChanged += delegate { if (!loadingFilters) LoadAnalytics(); }; toDate.ValueChanged += delegate { if (!loadingFilters) LoadAnalytics(); };
            card.Controls.Add(row); return card;
        }

        private static Control FilterField(string label, Control input, int width)
        {
            var field = new Panel { Width = width, Height = 42, BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
            field.Controls.Add(new Label { Text = label, Location = new Point(0, 0), Size = new Size(width, 14), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            input.Location = new Point(0, 15); field.Controls.Add(input); return field;
        }

        private Control BuildKpis()
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            var titles = new[] { "Total Revenue (PHP)", "Total Orders", "Active Clients", "Gross Margin" };
            metricValues = new Label[4]; metricChanges = new Label[4]; metricStatuses = new StatusPillLabel[4];
            for (var i = 0; i < 4; i++) { row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F)); row.Controls.Add(KpiCard(titles[i], i), i, 0); }
            return row;
        }

        private Control KpiCard(string title, int index)
        {
            var card = Surface(); card.Margin = new Padding(0, 0, 10, 0); card.Padding = new Padding(12, 9, 10, 7);
            var titleLabel = new Label { Text = title, Location = new Point(12, 9), Size = new Size(165, 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true };
            metricStatuses[index] = CreateStatusPill("Loading", "Warning"); metricStatuses[index].Location = new Point(0, 8);
            metricValues[index] = new Label { Text = "—", Location = new Point(11, 32), Size = new Size(225, 38), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), AutoEllipsis = true };
            metricChanges[index] = new Label { Text = "vs. previous period", Location = new Point(12, 79), Size = new Size(215, 17), ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true };
            card.Controls.Add(titleLabel); card.Controls.Add(metricValues[index]); card.Controls.Add(metricChanges[index]); card.Controls.Add(metricStatuses[index]);
            card.Resize += delegate { LayoutKpi(card, titleLabel, metricStatuses[index], metricValues[index], metricChanges[index]); };
            metricStatuses[index].SizeChanged += delegate { LayoutKpi(card, titleLabel, metricStatuses[index], metricValues[index], metricChanges[index]); };
            LayoutKpi(card, titleLabel, metricStatuses[index], metricValues[index], metricChanges[index]);
            AttachClick(card, delegate { ShowAnalysisModal("kpi" + index); }); return card;
        }

        private Control BuildCharts()
        {
            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 0) };
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F)); charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            charts.Controls.Add(ChartCard("Monthly Revenue by Branch", "Paid invoice revenue across the selected range", "monthly", "monthly"), 0, 0);
            charts.Controls.Add(ChartCard("Top Print Categories", "Revenue mix and category share", "categories", "categories"), 1, 0);
            charts.Controls.Add(ChartCard("Branch Revenue Bars", "Paid revenue by registered branch", "branches", "branches"), 0, 1);
            charts.Controls.Add(ChartCard("Order Pipeline", "Order volume by current fulfillment stage", "pipeline", "pipeline"), 1, 1);
            return charts;
        }

        private Control ChartCard(string title, string subtitle, string kind, string analysisKind)
        {
            var card = Surface(); card.Padding = new Padding(12); card.Margin = new Padding(0, 0, 8, 8); card.Cursor = Cursors.Hand;
            var header = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.White };
            header.Controls.Add(new Label { Text = title, Location = new Point(2, 0), Size = new Size(480, 20), AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            header.Controls.Add(new Label { Text = subtitle, Location = new Point(2, 21), Size = new Size(480, 18), AutoEllipsis = true, ForeColor = Muted, Font = new Font("Segoe UI", 7F) });
            var plot = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Tag = kind }; plot.Paint += PaintChart; plots.Add(plot);
            card.Controls.Add(plot); card.Controls.Add(header); AttachClick(card, delegate { ShowAnalysisModal(analysisKind); }); return card;
        }

        private void LoadBranches()
        {
            try
            {
                loadingFilters = true;
                var branches = repository.GetSuperAdminBranches().Rows.Cast<DataRow>().Select(row => new SuperAdminBranchDto { BranchId = Convert.ToInt32(row["BranchId"]), BranchName = Convert.ToString(row["BranchName"]) }).ToList();
                var options = new List<BranchOption> { new BranchOption { BranchId = 0, BranchName = "All tenants & branches" } };
                options.AddRange(branches.Select(item => new BranchOption { BranchId = item.BranchId, BranchName = item.BranchName }));
                branchFilter.DisplayMember = "BranchName"; branchFilter.ValueMember = "BranchId"; branchFilter.DataSource = options; branchFilter.SelectedIndex = 0;
            }
            catch (Exception exception) { ShowPageError("The branch filter could not be loaded from the local database.", exception); }
            finally { loadingFilters = false; }
        }

        private void LoadAnalytics()
        {
            if (toDate.Value.Date < fromDate.Value.Date) { loadingFilters = true; toDate.Value = fromDate.Value.Date; loadingFilters = false; }
            try
            {
                var branchId = branchFilter.SelectedValue == null ? 0 : Convert.ToInt32(branchFilter.SelectedValue);
                var option = branchFilter.SelectedItem as BranchOption; selectedBranchName = option == null ? "All branches" : option.BranchName;
                analytics = MapAnalytics(repository.GetSuperAdminSalesAnalyticsData(fromDate.Value.Date, toDate.Value.Date, branchId));
                UpdateKpis(); foreach (var plot in plots) plot.Invalidate();
            }
            catch (Exception exception) { ShowPageError("Platform sales analytics could not be loaded from the local database.", exception); }
        }

        private void UpdateKpis()
        {
            var summary = analytics.Summary;
            metricValues[0].Text = "PHP " + summary.Revenue.ToString("N2"); metricChanges[0].Text = Comparison(summary.Revenue, summary.PreviousRevenue) + " vs. previous period";
            metricValues[1].Text = summary.Orders.ToString("N0"); metricChanges[1].Text = Comparison(summary.Orders, summary.PreviousOrders) + " vs. previous period";
            metricValues[2].Text = summary.ActiveClients.ToString("N0"); metricChanges[2].Text = Comparison(summary.ActiveClients, summary.PreviousActiveClients) + " vs. previous period";
            metricValues[3].Text = summary.GrossMarginPercent.ToString("0.0") + "%"; metricChanges[3].Text = (summary.GrossMarginPercent - summary.PreviousGrossMarginPercent).ToString("+0.0;-0.0;0.0") + " pp vs. previous period";
            metricStatuses[0].SetStatus(summary.Revenue > 0m ? "Active" : "No sales", summary.Revenue > 0m ? "Healthy" : "Warning");
            metricStatuses[1].SetStatus(summary.Orders > 0 ? "On track" : "No orders", summary.Orders > 0 ? "Healthy" : "Warning");
            metricStatuses[2].SetStatus(summary.ActiveClients > 0 ? "Growing" : "Quiet", summary.ActiveClients > 0 ? "Healthy" : "Quiet");
            metricStatuses[3].SetStatus(summary.GrossMarginPercent >= 30m ? "Healthy" : "Needs review", summary.GrossMarginPercent >= 30m ? "Healthy" : "Warning");
            foreach (var value in metricValues) FitMetricValue(value, value.Width);
        }

        private static void LayoutKpi(Control card, Control title, StatusPillLabel pill, Label value, Label caption)
        {
            pill.Left = card.ClientSize.Width - pill.Width - 10;
            title.Width = Math.Max(55, pill.Left - title.Left - 6);
            value.Width = Math.Max(100, card.ClientSize.Width - 22);
            caption.Width = Math.Max(100, card.ClientSize.Width - 24);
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

        private static SuperAdminSalesAnalyticsDto MapAnalytics(DataSet data)
        {
            var summaryRow = data.Tables[0].Rows[0];
            var summary = new SuperAdminAnalyticsSummaryDto
            {
                Revenue = Convert.ToDecimal(summaryRow["Revenue"]),
                PreviousRevenue = Convert.ToDecimal(summaryRow["PreviousRevenue"]),
                Orders = Convert.ToInt32(summaryRow["Orders"]),
                PreviousOrders = Convert.ToInt32(summaryRow["PreviousOrders"]),
                ActiveClients = Convert.ToInt32(summaryRow["ActiveClients"]),
                PreviousActiveClients = Convert.ToInt32(summaryRow["PreviousActiveClients"]),
                MaterialCost = Convert.ToDecimal(summaryRow["MaterialCost"])
            };
            summary.GrossMarginPercent = summary.Revenue == 0m ? 0m : (summary.Revenue - summary.MaterialCost) / summary.Revenue * 100m;
            var previousCost = Convert.ToDecimal(summaryRow["PreviousMaterialCost"]);
            summary.PreviousGrossMarginPercent = summary.PreviousRevenue == 0m ? 0m : (summary.PreviousRevenue - previousCost) / summary.PreviousRevenue * 100m;
            return new SuperAdminSalesAnalyticsDto
            {
                Summary = summary,
                MonthlyRevenue = MapAnalyticsRows(data.Tables[1]),
                CategoryRevenue = MapAnalyticsRows(data.Tables[2]),
                BranchRevenue = MapAnalyticsRows(data.Tables[3]),
                OrderPipeline = MapAnalyticsRows(data.Tables[4])
            };
        }

        private static List<SuperAdminAnalyticsRowDto> MapAnalyticsRows(DataTable table)
        {
            return table.Rows.Cast<DataRow>().Select(row => new SuperAdminAnalyticsRowDto
            {
                Label = Convert.ToString(row["Label"]),
                Branch = table.Columns.Contains("Branch") && !row.IsNull("Branch") ? Convert.ToString(row["Branch"]) : null,
                Value = table.Columns.Contains("Value") && !row.IsNull("Value") ? Convert.ToDecimal(row["Value"]) : 0m,
                Orders = table.Columns.Contains("Orders") && !row.IsNull("Orders") ? Convert.ToInt32(row["Orders"]) : 0,
                Clients = table.Columns.Contains("Clients") && !row.IsNull("Clients") ? Convert.ToInt32(row["Clients"]) : 0,
                MaterialCost = table.Columns.Contains("MaterialCost") && !row.IsNull("MaterialCost") ? Convert.ToDecimal(row["MaterialCost"]) : 0m
            }).ToList();
        }

        private static string Comparison(decimal current, decimal previous)
        {
            if (previous == 0m) return current == 0m ? "0.0%" : "New";
            return ((current - previous) / Math.Abs(previous) * 100m).ToString("+0.0;-0.0;0.0") + "%";
        }

        private void PaintChart(object sender, PaintEventArgs e)
        {
            var plot = (Panel)sender; var rect = plot.ClientRectangle;
            if (analytics == null || rect.Width < 80 || rect.Height < 65) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var kind = Convert.ToString(plot.Tag);
            if (kind == "monthly") PaintMonthly(e.Graphics, rect);
            else if (kind == "categories") PaintCategories(e.Graphics, rect);
            else if (kind == "branches") PaintBranches(e.Graphics, rect);
            else PaintPipeline(e.Graphics, rect);
        }

        private void PaintMonthly(Graphics graphics, Rectangle rect)
        {
            var rows = analytics.MonthlyRevenue ?? new List<SuperAdminAnalyticsRowDto>(); if (rows.Count == 0) { DrawEmpty(graphics, rect); return; }
            var months = rows.Select(row => row.Label).Distinct().OrderBy(value => value).ToList();
            var series = rows.GroupBy(row => row.Branch ?? "Unknown").OrderByDescending(group => group.Sum(row => row.Value)).Take(4).ToList();
            var colors = new[] { Orange, Navy, Color.FromArgb(13, 148, 136), Muted };
            var plot = new Rectangle(38, 22, Math.Max(20, rect.Width - 52), Math.Max(20, rect.Height - 52)); var max = Math.Max(1m, rows.Where(row => series.Any(s => s.Key == row.Branch)).Max(row => row.Value));
            using (var grid = new Pen(Color.FromArgb(226, 232, 240)))
            {
                for (var i = 0; i < 4; i++) graphics.DrawLine(grid, plot.Left, plot.Top + i * plot.Height / 3, plot.Right, plot.Top + i * plot.Height / 3);
                for (var s = 0; s < series.Count; s++)
                {
                    PointF? prior = null; using (var pen = new Pen(colors[s], 2.4F)) using (var brush = new SolidBrush(colors[s]))
                    {
                        for (var i = 0; i < months.Count; i++)
                        {
                            var value = series[s].Where(row => row.Label == months[i]).Sum(row => row.Value); var x = plot.Left + (months.Count < 2 ? plot.Width / 2 : i * plot.Width / (months.Count - 1)); var point = new PointF(x, plot.Bottom - (float)(value / max * plot.Height));
                            if (prior.HasValue) graphics.DrawLine(pen, prior.Value, point); graphics.FillEllipse(brush, point.X - 3, point.Y - 3, 6, 6); prior = point;
                            if (s == 0) TextRenderer.DrawText(graphics, months[i].Length >= 7 ? months[i].Substring(2) : months[i], SystemFonts.MessageBoxFont, new Rectangle(x - 20, plot.Bottom + 5, 40, 16), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                        }
                    }
                }
                var legendX = 4; for (var s = 0; s < series.Count; s++) { using (var brush = new SolidBrush(colors[s])) graphics.FillRectangle(brush, legendX, 6, 8, 8); var name = series[s].Key; TextRenderer.DrawText(graphics, name, SystemFonts.MessageBoxFont, new Rectangle(legendX + 11, 2, 115, 16), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding); legendX += 125; }
            }
        }

        private void PaintCategories(Graphics graphics, Rectangle rect)
        {
            var rows = (analytics.CategoryRevenue ?? new List<SuperAdminAnalyticsRowDto>()).Where(row => row.Value > 0).Take(5).ToList(); if (rows.Count == 0) { DrawEmpty(graphics, rect); return; }
            var total = rows.Sum(row => row.Value); var colors = new[] { Orange, Navy, Color.FromArgb(13, 148, 136), Color.FromArgb(100, 116, 139), Color.FromArgb(203, 213, 225) };
            var size = Math.Min(142, Math.Min(rect.Height - 12, rect.Width / 2)); var circle = new Rectangle(8, Math.Max(4, (rect.Height - size) / 2), size, size); float start = -90;
            for (var i = 0; i < rows.Count; i++) { var sweep = (float)(360m * rows[i].Value / total); using (var brush = new SolidBrush(colors[i])) graphics.FillPie(brush, circle, start, sweep); start += sweep; }
            var inner = Rectangle.Inflate(circle, -26, -26); using (var brush = new SolidBrush(Color.White)) graphics.FillEllipse(brush, inner);
            TextRenderer.DrawText(graphics, "Total revenue", SystemFonts.MessageBoxFont, new Rectangle(inner.X, inner.Y + 12, inner.Width, 18), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(graphics, "PHP " + total.ToString("N0"), new Font("Segoe UI", 8F, FontStyle.Bold), new Rectangle(inner.X - 5, inner.Y + 32, inner.Width + 10, 20), Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            var x = circle.Right + 16; var width = Math.Max(90, rect.Width - x - 6);
            for (var i = 0; i < rows.Count; i++) { var y = 12 + i * 25; using (var brush = new SolidBrush(colors[i])) graphics.FillRectangle(brush, x, y + 4, 9, 9); var share = total == 0 ? 0m : rows[i].Value / total * 100m; TextRenderer.DrawText(graphics, rows[i].Label + "  " + share.ToString("0.0") + "%", SystemFonts.MessageBoxFont, new Rectangle(x + 15, y, width - 18, 19), Navy, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); }
        }

        private void PaintBranches(Graphics graphics, Rectangle rect)
        {
            var rows = (analytics.BranchRevenue ?? new List<SuperAdminAnalyticsRowDto>()).Where(row => row.Value > 0m || row.Orders > 0).Take(7).ToList(); if (rows.Count == 0) { DrawEmpty(graphics, rect); return; }
            var max = Math.Max(1m, rows.Max(row => row.Value)); var rowHeight = Math.Max(23, (rect.Height - 8) / rows.Count); var barLeft = Math.Min(150, rect.Width / 3); var barWidth = Math.Max(20, rect.Width - barLeft - 110);
            for (var i = 0; i < rows.Count; i++)
            {
                var y = 6 + i * rowHeight; TextRenderer.DrawText(graphics, rows[i].Label, SystemFonts.MessageBoxFont, new Rectangle(0, y, barLeft - 8, 20), Navy, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                using (var back = new SolidBrush(Color.FromArgb(241, 245, 249))) using (var fill = new SolidBrush(i == 0 ? Orange : Blue)) { graphics.FillRectangle(back, barLeft, y + 4, barWidth, 12); var width = Math.Max(1, (int)(barWidth * rows[i].Value / max)); graphics.FillRectangle(fill, barLeft, y + 4, width, 12); }
                TextRenderer.DrawText(graphics, rows[i].Value.ToString("N0"), SystemFonts.MessageBoxFont, new Rectangle(barLeft + barWidth + 7, y, 96, 20), Navy, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        private void PaintPipeline(Graphics graphics, Rectangle rect)
        {
            var rows = analytics.OrderPipeline ?? new List<SuperAdminAnalyticsRowDto>(); if (rows.Count == 0 || rows.Sum(row => row.Orders) == 0) { DrawEmpty(graphics, rect); return; }
            var total = Math.Max(1, rows.Sum(row => row.Orders)); var colors = new[] { Orange, Blue, Color.FromArgb(13, 148, 136), Color.FromArgb(100, 116, 139) }; var x = 4; var barY = 10; var barWidth = Math.Max(20, rect.Width - 10);
            using (var back = new SolidBrush(Color.FromArgb(241, 245, 249))) graphics.FillRectangle(back, x, barY, barWidth, 18);
            var current = x;
            for (var i = 0; i < rows.Count; i++) { var width = (int)(barWidth * rows[i].Orders / (float)total); if (i == rows.Count - 1) width = x + barWidth - current; using (var brush = new SolidBrush(colors[i % colors.Length])) graphics.FillRectangle(brush, current, barY, Math.Max(0, width), 18); current += width; }
            var rowHeight = Math.Max(25, (rect.Height - 42) / rows.Count);
            for (var i = 0; i < rows.Count; i++) { var y = 38 + i * rowHeight; using (var brush = new SolidBrush(colors[i % colors.Length])) graphics.FillRectangle(brush, 5, y + 5, 9, 9); TextRenderer.DrawText(graphics, rows[i].Label, SystemFonts.MessageBoxFont, new Rectangle(22, y, rect.Width - 75, 20), Navy, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); TextRenderer.DrawText(graphics, rows[i].Orders.ToString("N0"), new Font("Segoe UI", 8F, FontStyle.Bold), new Rectangle(rect.Width - 50, y, 44, 20), Navy, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); }
        }

        private static void DrawEmpty(Graphics graphics, Rectangle rect) { TextRenderer.DrawText(graphics, "No data for this selection", SystemFonts.MessageBoxFont, rect, Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix); }

        private void ShowAnalysisModal(string kind)
        {
            if (analytics == null) return;
            var modal = new Form { StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, Size = new Size(800, 520), MinimumSize = new Size(720, 460), BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Padding = new Padding(18), AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            var title = AnalysisTitle(kind); layout.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 14F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            layout.Controls.Add(new Label { Text = AnalysisNarrative(kind), Dock = DockStyle.Fill, ForeColor = Muted, BackColor = Color.FromArgb(248, 250, 252), Font = new Font("Segoe UI", 8.5F), Padding = new Padding(10), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            var grid = CreateGrid(); grid.AutoGenerateColumns = false; grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Label", HeaderText = "CATEGORY / PERIOD", FillWeight = 25 }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Branch", HeaderText = "BRANCH", FillWeight = 18 }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Revenue", HeaderText = "REVENUE (PHP)", FillWeight = 18, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Orders", HeaderText = "ORDERS", FillWeight = 10 }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Clients", HeaderText = "CLIENTS", FillWeight = 9 }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Share", HeaderText = "SHARE", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "0.0'%'" } });
            if (kind == "branches" || kind == "kpi3") { grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MaterialCost", HeaderText = "MATERIAL COST (PHP)", FillWeight = 17, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "GrossMarginPercent", HeaderText = "MARGIN", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "0.0'%'" } }); }
            grid.DataSource = CreateAnalysisRows(kind); layout.Controls.Add(grid, 0, 2);
            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White };
            var close = ActionButton("Close", false); close.Width = 90; close.Click += delegate { modal.Close(); };
            var export = ActionButton("Export CSV", false); export.Width = 108; export.Click += delegate { ExportCsv(grid, title); };
            footer.Controls.Add(close); footer.Controls.Add(export); layout.Controls.Add(footer, 0, 3); modal.Controls.Add(layout); ConfigureBorderlessModal(modal, close); modal.ShowDialog(this);
        }

        private string AnalysisTitle(string kind)
        {
            if (kind == "monthly") return "Monthly Revenue by Branch"; if (kind == "categories") return "Top Print Categories"; if (kind == "branches") return "Branch Revenue Analysis"; if (kind == "pipeline") return "Order Pipeline Analysis";
            if (kind == "kpi0") return "Total Revenue Breakdown"; if (kind == "kpi1") return "Order Volume Breakdown"; if (kind == "kpi2") return "Active Client Breakdown"; return "Gross Margin Breakdown";
        }

        private string AnalysisNarrative(string kind)
        {
            if (kind == "pipeline" || kind == "kpi1")
            {
                var stage = (analytics.OrderPipeline ?? new List<SuperAdminAnalyticsRowDto>()).OrderByDescending(row => row.Orders).FirstOrDefault();
                return stage == null ? "No orders are recorded in this period." : "The largest current order stage is " + stage.Label + " (" + stage.Orders.ToString("N0") + " orders). " + OrderTrend() + " Review capacity and handoffs at this stage to reduce fulfillment delays.";
            }
            if (kind == "categories")
            {
                var category = (analytics.CategoryRevenue ?? new List<SuperAdminAnalyticsRowDto>()).OrderByDescending(row => row.Value).FirstOrDefault();
                return category == null ? "No category revenue is recorded in this period." : category.Label + " is the highest-revenue category at PHP " + category.Value.ToString("N2") + ". " + RevenueTrend() + " Protect its material availability and prioritize repeat-order retention.";
            }
            var branch = (analytics.BranchRevenue ?? new List<SuperAdminAnalyticsRowDto>()).OrderByDescending(row => row.Value).FirstOrDefault();
            if (branch == null) return "No branch-level activity is recorded for the selected range.";
            if (kind == "kpi2") return branch.Label + " has the most active ordering clients in this range (" + branch.Clients.ToString("N0") + "). " + RevenueTrend() + " Use its client retention practices as a comparison point for lower-activity locations.";
            var total = (analytics.BranchRevenue ?? new List<SuperAdminAnalyticsRowDto>()).Sum(row => row.Value);
            return branch.Label + " leads selected-period revenue at PHP " + branch.Value.ToString("N2") + " (" + (total == 0 ? 0m : branch.Value / total * 100m).ToString("0.0") + "% share). " + RevenueTrend() + " Compare its material cost and fulfillment mix before scaling its sales approach.";
        }

        private string RevenueTrend()
        {
            var summary = analytics.Summary;
            if (summary.PreviousRevenue == 0m) return summary.Revenue == 0m ? "Paid revenue is unchanged from a zero baseline." : "Paid revenue is new compared with the prior period.";
            var change = (summary.Revenue - summary.PreviousRevenue) / Math.Abs(summary.PreviousRevenue) * 100m;
            return "Paid revenue " + (change > 0m ? "increased " : change < 0m ? "declined " : "was unchanged ") + Math.Abs(change).ToString("0.0") + "% versus the previous period.";
        }

        private string OrderTrend()
        {
            var summary = analytics.Summary;
            if (summary.PreviousOrders == 0) return summary.Orders == 0 ? "Order volume is unchanged from a zero baseline." : "Order activity is new compared with the prior period.";
            var change = (summary.Orders - summary.PreviousOrders) * 100m / summary.PreviousOrders;
            return "Order volume " + (change > 0m ? "increased " : change < 0m ? "declined " : "was unchanged ") + Math.Abs(change).ToString("0.0") + "% versus the previous period.";
        }

        private List<AnalysisDisplayRow> CreateAnalysisRows(string kind)
        {
            IEnumerable<SuperAdminAnalyticsRowDto> source;
            if (kind == "monthly") source = analytics.MonthlyRevenue ?? new List<SuperAdminAnalyticsRowDto>();
            else if (kind == "categories") source = analytics.CategoryRevenue ?? new List<SuperAdminAnalyticsRowDto>();
            else if (kind == "pipeline" || kind == "kpi1") source = analytics.OrderPipeline ?? new List<SuperAdminAnalyticsRowDto>();
            else source = analytics.BranchRevenue ?? new List<SuperAdminAnalyticsRowDto>();
            var rows = source.ToList();
            Func<SuperAdminAnalyticsRowDto, decimal> weight = row => kind == "pipeline" || kind == "kpi1" ? row.Orders : kind == "kpi2" ? row.Clients : row.Value;
            var total = rows.Sum(weight);
            return rows.Select(row => new AnalysisDisplayRow { Label = row.Label, Branch = row.Branch, Revenue = row.Value, Orders = row.Orders, Clients = row.Clients, Share = total == 0 ? 0m : weight(row) / total * 100m, MaterialCost = row.MaterialCost, GrossMarginPercent = row.Value == 0m ? 0m : (row.Value - row.MaterialCost) / row.Value * 100m }).ToList();
        }

        private void ShowReportModal()
        {
            if (analytics == null) return;
            var modal = new Form { StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, Size = new Size(780, 520), MinimumSize = new Size(700, 450), BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(18), BackColor = Color.White, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 47F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Navy };
            heading.Controls.Add(new Label { Text = "PRINTCRAFT  |  BOARD SALES REPORT", Dock = DockStyle.Top, Height = 24, ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Padding = new Padding(10, 4, 0, 0) });
            heading.Controls.Add(new Label { Text = selectedBranchName + " · " + fromDate.Value.ToString("dd MMM yyyy") + " – " + toDate.Value.ToString("dd MMM yyyy"), Dock = DockStyle.Bottom, Height = 20, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 7.5F), Padding = new Padding(10, 0, 0, 0) });
            layout.Controls.Add(heading, 0, 0);
            var summary = analytics.Summary;
            layout.Controls.Add(new Label { Text = "Revenue was PHP " + summary.Revenue.ToString("N2") + " across " + summary.Orders.ToString("N0") + " orders. Gross margin was " + summary.GrossMarginPercent.ToString("0.0") + "%, with " + summary.ActiveClients.ToString("N0") + " active ordering clients. Prioritize the leading revenue branch while reviewing the highest-volume production stage for capacity risks.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), ForeColor = Navy, Font = new Font("Segoe UI", 8.5F), Padding = new Padding(12), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            var grid = CreateGrid(); grid.AutoGenerateColumns = false; grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Label", HeaderText = "BRANCH", FillWeight = 32 }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Revenue", HeaderText = "REVENUE (PHP)", FillWeight = 23, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Orders", HeaderText = "ORDERS", FillWeight = 15 }); grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MaterialCost", HeaderText = "MATERIAL COST (PHP)", FillWeight = 22, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
            var reportRows = (analytics.BranchRevenue ?? new List<SuperAdminAnalyticsRowDto>()).Select(row => new ReportDisplayRow { Label = row.Label, Revenue = row.Value, Orders = row.Orders, MaterialCost = row.MaterialCost }).ToList();
            reportRows.Add(new ReportDisplayRow { Label = "TOTAL", Revenue = reportRows.Sum(row => row.Revenue), Orders = reportRows.Sum(row => row.Orders), MaterialCost = reportRows.Sum(row => row.MaterialCost) }); grid.DataSource = reportRows; layout.Controls.Add(grid, 0, 2);
            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White };
            var close = ActionButton("Close", false); close.Width = 85; close.Click += delegate { modal.Close(); };
            var pdf = new Button { Text = "Download PDF", Width = 124, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand }; pdf.FlatAppearance.BorderColor = Orange; pdf.Click += delegate { DownloadPdf(modal); };
            var print = ActionButton("Print", false); print.Width = 86; print.Click += delegate { PrintReport(modal); };
            footer.Controls.Add(close); footer.Controls.Add(pdf); footer.Controls.Add(print); layout.Controls.Add(footer, 0, 3); modal.Controls.Add(layout); ConfigureBorderlessModal(modal, close); modal.ShowDialog(this);
        }

        private void PrintReport(IWin32Window owner)
        {
            try { using (var document = CreateReportDocument()) using (var preview = new PrintPreviewDialog { Document = document, Width = 900, Height = 700, StartPosition = FormStartPosition.CenterParent }) preview.ShowDialog(owner); }
            catch (Exception exception) { ShowPageError("The report print preview could not be opened.", exception); }
        }

        private void DownloadPdf(IWin32Window owner)
        {
            var printer = PrinterSettings.InstalledPrinters.Cast<string>().FirstOrDefault(name => string.Equals(name, "Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase));
            if (printer == null) { MessageBox.Show(owner, "The Microsoft Print to PDF printer is not installed. Install or enable it in Windows to download this report as PDF.", "PDF export unavailable", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
            using (var dialog = new SaveFileDialog { Filter = "PDF document (*.pdf)|*.pdf", DefaultExt = "pdf", AddExtension = true, FileName = "PrintCraft-Sales-Report-" + DateTime.Today.ToString("yyyyMMdd") + ".pdf" })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return;
                try { using (var document = CreateReportDocument()) { document.PrinterSettings.PrinterName = printer; document.PrinterSettings.PrintToFile = true; document.PrinterSettings.PrintFileName = dialog.FileName; document.Print(); } }
                catch (Exception exception) { ShowPageError("The PDF report could not be saved.", exception); }
            }
        }

        private PrintDocument CreateReportDocument()
        {
            var document = new PrintDocument(); document.DocumentName = "PrintCraft Sales Analytics Board Report"; var branchIndex = 0; var summaryPrinted = false;
            document.BeginPrint += delegate { branchIndex = 0; summaryPrinted = false; };
            document.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                var graphics = e.Graphics; var left = e.MarginBounds.Left; var y = e.MarginBounds.Top;
                using (var titleFont = new Font("Segoe UI", 17F, FontStyle.Bold)) using (var headerFont = new Font("Segoe UI", 10F, FontStyle.Bold)) using (var bodyFont = new Font("Segoe UI", 9F)) using (var brush = new SolidBrush(Navy)) using (var mutedBrush = new SolidBrush(Muted))
                {
                    graphics.DrawString("PRINTCRAFT | BOARD SALES REPORT", titleFont, brush, left, y); y += 38;
                    graphics.DrawString(selectedBranchName + " | " + fromDate.Value.ToString("dd MMM yyyy") + " - " + toDate.Value.ToString("dd MMM yyyy"), bodyFont, mutedBrush, left, y); y += 32;
                    graphics.DrawString("Revenue: PHP " + analytics.Summary.Revenue.ToString("N2") + "     Orders: " + analytics.Summary.Orders.ToString("N0") + "     Active clients: " + analytics.Summary.ActiveClients.ToString("N0") + "     Gross margin: " + analytics.Summary.GrossMarginPercent.ToString("0.0") + "%", headerFont, brush, left, y); y += 38;
                    graphics.DrawString("Revenue by branch", headerFont, brush, left, y); y += 25;
                    var rows = analytics.BranchRevenue ?? new List<SuperAdminAnalyticsRowDto>();
                    while (branchIndex < rows.Count && y + 24 < e.MarginBounds.Bottom) { var row = rows[branchIndex++]; graphics.DrawString(row.Label, bodyFont, brush, left, y); graphics.DrawString("PHP " + row.Value.ToString("N2") + "     " + row.Orders.ToString("N0") + " orders", bodyFont, brush, left + 280, y); y += 21; }
                    if (branchIndex >= rows.Count && y + 70 < e.MarginBounds.Bottom)
                    {
                        graphics.DrawString("Executive summary: Revenue and margin are based on paid invoice transactions and the estimated material costs available for the selected period. Review branch mix and production-stage capacity before setting the next operating targets.", bodyFont, brush, new RectangleF(left, y + 8, e.MarginBounds.Width, 70));
                        summaryPrinted = true;
                    }
                    e.HasMorePages = branchIndex < rows.Count || !summaryPrinted;
                }
            };
            return document;
        }

        private void ExportCsv(DataGridView grid, string title)
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV file (*.csv)|*.csv", DefaultExt = "csv", AddExtension = true, FileName = title.Replace(' ', '-') + ".csv" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try
                {
                    using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine(string.Join(",", grid.Columns.Cast<DataGridViewColumn>().Select(column => EscapeCsv(column.HeaderText))));
                        foreach (DataGridViewRow row in grid.Rows) if (!row.IsNewRow) writer.WriteLine(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(cell => EscapeCsv(Convert.ToString(cell.FormattedValue)))));
                    }
                }
                catch (Exception exception) { ShowPageError("The analysis CSV could not be exported.", exception); }
            }
        }

        private static void AttachClick(Control control, Action action)
        {
            control.Cursor = Cursors.Hand;
            control.Click += delegate { action(); };
            foreach (Control child in control.Controls) AttachClick(child, action);
        }

        private static string EscapeCsv(string value) { value = value ?? string.Empty; return "\"" + value.Replace("\"", "\"\"") + "\""; }

        private sealed class BranchOption { public int BranchId { get; set; } public string BranchName { get; set; } }
        private sealed class AnalysisDisplayRow { public string Label { get; set; } public string Branch { get; set; } public decimal Revenue { get; set; } public int Orders { get; set; } public int Clients { get; set; } public decimal Share { get; set; } public decimal MaterialCost { get; set; } public decimal GrossMarginPercent { get; set; } }
        private sealed class ReportDisplayRow { public string Label { get; set; } public decimal Revenue { get; set; } public int Orders { get; set; } public decimal MaterialCost { get; set; } }
    }
}
