using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerReportsForm : BranchManagerPageForm
    {
        private static readonly Color Inset = Color.FromArgb(248, 250, 252);
        private static readonly Color Hairline = Color.FromArgb(226, 232, 240);
        private ComboBox reportType, range, compare, exportFormat, includeSections;
        private DataGridView weeklyGrid, detailsGrid, recentGrid;
        private Label reportTitle, reportSubtitle, insight;
        private Label metricsTab, detailsTab, readyPill;
        private Panel reportContent;
        private Button exportButton, previewButton;
        private BranchReportsResponse data;
        private List<BranchReportExportDto> recentExports = new List<BranchReportExportDto>();
        private string branchName = "Branch";
        private readonly PrintDocument printDocument = new PrintDocument();
        private int printIndex, printDetailIndex;
        private bool showDetails;

        public BranchManagerReportsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Branch Reports")
        {
            if (!SubscriptionFeatureGate.CanUseBusinessIntelligence) { PageHostPanel.Visible = false; return; }
            BuildPage();
            ApplyFilters();
            StartAutoRefresh(ApplyFilters, "The branch report could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Branch Reports", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Review live branch performance and export an official report.", Location = new Point(0, 51), Size = new Size(640, 19), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false });
            layout.Controls.Add(header, 0, 0);

            var filtersCard = Surface();
            filtersCard.Dock = DockStyle.Fill;
            filtersCard.Margin = new Padding(0, 0, 0, 8);
            filtersCard.Padding = new Padding(16, 8, 16, 8);
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            filters.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            filters.Controls.Add(FilterLabel("REPORT TYPE"), 0, 0);
            filters.Controls.Add(FilterLabel("DATE RANGE"), 1, 0);
            filters.Controls.Add(FilterLabel("COMPARE WITH"), 2, 0);
            reportType = FilterCombo(new object[] { "Branch performance", "Sales & Collections", "Material Movement", "Staff Throughput" });
            range = FilterCombo(new object[] { "This Week", "Today", "This Month", "Last Month" });
            compare = FilterCombo(new object[] { "Previous week", "Previous month", "Same period last year" });
            reportType.SelectedIndex = 0;
            range.SelectedIndex = 0;
            compare.SelectedIndex = 0;
            reportType.SelectedIndexChanged += delegate { ApplyFilters(); };
            range.SelectedIndexChanged += delegate { ApplyFilters(); };
            compare.SelectedIndexChanged += delegate { ApplyFilters(); };
            filters.Controls.Add(reportType, 0, 1);
            filters.Controls.Add(range, 1, 1);
            filters.Controls.Add(compare, 2, 1);
            var apply = ActionButton("Apply Filters", true);
            apply.Dock = DockStyle.Fill;
            apply.Height = 36;
            apply.Margin = new Padding(4, 0, 0, 0);
            apply.Click += delegate { ApplyFilters(); };
            filters.Controls.Add(apply, 3, 1);
            filtersCard.Controls.Add(filters);
            layout.Controls.Add(filtersCard, 0, 1);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            body.Controls.Add(BuildReportCard(), 0, 0);
            body.Controls.Add(BuildExportCard(), 1, 0);
            layout.Controls.Add(body, 0, 2);
            PageHostPanel.Controls.Add(layout);
            printDocument.PrintPage += PrintDocument_PrintPage;
        }

        private Control BuildReportCard()
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);
            var report = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Padding = new Padding(14), Margin = Padding.Empty };
            report.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            report.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            report.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            report.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            reportTitle = new Label { Text = "Weekly branch performance", AutoSize = true, Location = new Point(0, 1), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false };
            reportSubtitle = new Label { Text = "", Location = new Point(0, 27), Size = new Size(290, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false };
            readyPill = new Label { Text = "Ready to export", Size = new Size(104, 24), TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 5), BackColor = Color.FromArgb(220, 252, 231), ForeColor = Color.FromArgb(21, 128, 61), Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false };
            heading.Controls.Add(reportTitle);
            heading.Controls.Add(reportSubtitle);
            heading.Controls.Add(readyPill);
            heading.Resize += delegate { readyPill.Left = heading.ClientSize.Width - readyPill.Width; reportSubtitle.Width = Math.Max(0, readyPill.Left - reportSubtitle.Left - 8); };
            report.Controls.Add(heading, 0, 0);
            var tabs = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            metricsTab = CreateTab("Weekly metrics", false);
            detailsTab = CreateTab("Report details", true);
            tabs.Controls.Add(metricsTab, 0, 0);
            tabs.Controls.Add(detailsTab, 1, 0);
            report.Controls.Add(tabs, 0, 1);
            reportContent = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            weeklyGrid = CreateGrid();
            weeklyGrid.AutoGenerateColumns = false;
            weeklyGrid.ColumnHeadersHeight = 38;
            weeklyGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            weeklyGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Metric", HeaderText = "METRIC", FillWeight = 122, MinimumWidth = 115 });
            weeklyGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ThisWeek", HeaderText = "THIS PERIOD", FillWeight = 100, MinimumWidth = 86 });
            weeklyGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "LastWeek", HeaderText = "PREVIOUS PERIOD", FillWeight = 100, MinimumWidth = 90 });
            weeklyGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Change", HeaderText = "CHANGE", FillWeight = 82, MinimumWidth = 68 });
            weeklyGrid.CellFormatting += FormatMetricChange;
            detailsGrid = CreateGrid();
            detailsGrid.AutoGenerateColumns = false;
            detailsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RecordType", HeaderText = "TYPE", FillWeight = 75 });
            detailsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Reference", HeaderText = "REFERENCE", FillWeight = 90 });
            detailsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ClientOrStaff", HeaderText = "CLIENT / STAFF", FillWeight = 105 });
            detailsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Detail", HeaderText = "DETAIL", FillWeight = 135 });
            detailsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Amount", HeaderText = "AMOUNT", FillWeight = 78, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
            detailsGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 74 });
            reportContent.Controls.Add(weeklyGrid);
            reportContent.Controls.Add(detailsGrid);
            detailsGrid.Visible = false;
            report.Controls.Add(reportContent, 0, 2);
            var insightCard = new Panel { Dock = DockStyle.Fill, BackColor = Inset, Padding = new Padding(10, 7, 10, 6), Margin = new Padding(0, 8, 0, 0) };
            insight = new Label { Text = "Executive insight will update with the report.", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false };
            insightCard.Controls.Add(insight);
            BorderPanel(insightCard);
            report.Controls.Add(insightCard, 0, 3);
            card.Controls.Add(report);
            return card;
        }

        private Control BuildExportCard()
        {
            var card = Surface();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 0);
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(14) };
            var content = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 9, BackColor = Color.White, Margin = Padding.Empty };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            heading.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            heading.Controls.Add(new Label { Text = "Export & scheduled reports", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false }, 0, 0);
            heading.Controls.Add(new Label { Text = "Share a consistent view of branch performance.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false }, 0, 1);
            content.Controls.Add(heading, 0, 0);
            content.Controls.Add(FilterLabel("EXPORT FORMAT"), 0, 1);
            exportFormat = FilterCombo(new object[] { "PDF document", "Excel spreadsheet (.xlsx)", "CSV data" });
            exportFormat.SelectedIndex = 0;
            content.Controls.Add(exportFormat, 0, 2);
            content.Controls.Add(FilterLabel("INCLUDE SECTIONS"), 0, 3);
            includeSections = FilterCombo(new object[] { "Sales, staff, stock, downtime", "Summary metrics only", "Full audit details" });
            includeSections.SelectedIndex = 0;
            content.Controls.Add(includeSections, 0, 4);
            exportButton = ActionButton("Export report", true);
            exportButton.Dock = DockStyle.Fill;
            exportButton.Margin = new Padding(0, 4, 0, 4);
            exportButton.Click += delegate { ExportReport(); };
            content.Controls.Add(exportButton, 0, 5);
            previewButton = ActionButton("Print preview", false);
            previewButton.Dock = DockStyle.Fill;
            previewButton.Margin = new Padding(0, 0, 0, 4);
            previewButton.Click += delegate { PreviewReport(); };
            content.Controls.Add(previewButton, 0, 6);
            var recentLabel = new Label { Text = "RECENT EXPORTS", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            content.Controls.Add(recentLabel, 0, 7);
            recentGrid = CreateGrid();
            recentGrid.AutoGenerateColumns = false;
            recentGrid.ColumnHeadersVisible = false;
            recentGrid.RowTemplate.Height = 54;
            recentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Title", HeaderText = "REPORT", FillWeight = 56, SortMode = DataGridViewColumnSortMode.NotSortable });
            recentGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Format", HeaderText = "FORMAT", FillWeight = 38, SortMode = DataGridViewColumnSortMode.NotSortable });
            recentGrid.Columns.Add(new DataGridViewButtonColumn { Text = "↗", HeaderText = "", UseColumnTextForButtonValue = true, FillWeight = 10, SortMode = DataGridViewColumnSortMode.NotSortable });
            recentGrid.Columns.Add(new DataGridViewButtonColumn { Text = "↓", HeaderText = "", UseColumnTextForButtonValue = true, FillWeight = 10, SortMode = DataGridViewColumnSortMode.NotSortable });
            recentGrid.CellFormatting += FormatRecentExport;
            recentGrid.CellContentClick += RecentExportClicked;
            content.Controls.Add(recentGrid, 0, 8);
            scroll.Controls.Add(content);
            card.Controls.Add(scroll);
            return card;
        }

        private static ComboBox FilterCombo(object[] options)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 1, 8, 1) };
            combo.Items.AddRange(options);
            return combo;
        }

        private static Label FilterLabel(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false };
        }

        private Label CreateTab(string text, bool details)
        {
            var tab = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, ForeColor = details ? Muted : Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), BackColor = Color.White, UseMnemonic = false };
            tab.Click += delegate
            {
                showDetails = details;
                weeklyGrid.Visible = !details;
                detailsGrid.Visible = details;
                StyleTab(metricsTab, !details);
                StyleTab(detailsTab, details);
            };
            tab.Paint += delegate(object sender, PaintEventArgs e)
            {
                var active = showDetails == details;
                using (var pen = new Pen(active ? Navy : Hairline, active ? 3F : 1F)) e.Graphics.DrawLine(pen, 0, tab.Height - (active ? 2 : 1), tab.Width, tab.Height - (active ? 2 : 1));
            };
            return tab;
        }

        private static void StyleTab(Label tab, bool active)
        {
            tab.ForeColor = active ? Navy : Muted;
            tab.Invalidate();
        }

        private void ApplyFilters()
        {
            try
            {
                DateTime from, to;
                GetPeriod(out from, out to);
                data = FetchReport(Convert.ToString(reportType.SelectedItem, CultureInfo.InvariantCulture), from, to, Convert.ToString(compare.SelectedItem, CultureInfo.InvariantCulture));
                branchName = string.IsNullOrWhiteSpace(data.BranchName) ? "Branch" : data.BranchName;
                weeklyGrid.DataSource = data.WeeklyMetrics ?? new List<BranchWeeklyMetricDto>();
                detailsGrid.DataSource = data.Details ?? new List<BranchReportDto>();
                reportTitle.Text = ReportHeading(Convert.ToString(reportType.SelectedItem, CultureInfo.InvariantCulture));
                reportSubtitle.Text = from.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + " - " + to.AddDays(-1).ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + " · " + branchName + " · PHP";
                insight.Text = BuildInsight(data.WeeklyMetrics);
                LoadRecentExports();
            }
            catch (Exception exception) { ShowPageError("The branch report could not be loaded.", exception); }
        }

        private BranchReportsResponse FetchReport(string type, DateTime from, DateTime toExclusive, string comparison)
        {
            var path = "api/branchmanager/reports?type=" + Uri.EscapeDataString(type) + "&fromDate=" + from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "&toDate=" + toExclusive.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "&compare=" + Uri.EscapeDataString(comparison);
            var result = ApiGet<BranchReportsResponse>(path);
            if (result == null) throw new InvalidOperationException("The report service returned no response.");
            return result;
        }

        private void LoadRecentExports()
        {
            try
            {
                recentExports = ApiGet<List<BranchReportExportDto>>("api/branchmanager/reports/exports") ?? new List<BranchReportExportDto>();
                recentGrid.DataSource = recentExports;
            }
            catch (Exception exception) { ShowPageError("Recent report exports could not be loaded.", exception); }
        }

        private void GetPeriod(out DateTime from, out DateTime to)
        {
            var today = DateTime.Today;
            var selection = Convert.ToString(range.SelectedItem, CultureInfo.InvariantCulture);
            if (selection == "Today") { from = today; to = from.AddDays(1); }
            else if (selection == "This Month") { from = new DateTime(today.Year, today.Month, 1); to = from.AddMonths(1); }
            else if (selection == "Last Month") { to = new DateTime(today.Year, today.Month, 1); from = to.AddMonths(-1); }
            else { from = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)); to = from.AddDays(7); }
        }

        private static string ReportHeading(string type)
        {
            if (type == "Sales & Collections") return "Sales & collections performance";
            if (type == "Material Movement") return "Material movement performance";
            if (type == "Staff Throughput") return "Staff throughput performance";
            return "Weekly branch performance";
        }

        private string BuildInsight(List<BranchWeeklyMetricDto> metrics)
        {
            if (metrics == null || metrics.Count == 0) return "No report metrics are available for this period.";
            var revenue = metrics.FirstOrDefault(item => item.Metric == "Branch revenue");
            var movement = metrics.Where(item => item.HasComparison && item.Difference != 0m).OrderByDescending(item => Math.Abs(item.Difference)).FirstOrDefault();
            if (movement == null) return "Branch performance is steady against " + Convert.ToString(compare.SelectedItem, CultureInfo.InvariantCulture) + ".";
            var direction = movement.IsImprovement ? "improved" : "needs attention";
            var revenueSummary = revenue == null || !revenue.HasComparison ? string.Empty : " Revenue " + (revenue.Difference > 0 ? "rose " : revenue.Difference < 0 ? "fell " : "was unchanged ") + revenue.Change + ".";
            return movement.Metric + " " + direction + " by " + movement.Change + " compared with " + Convert.ToString(compare.SelectedItem, CultureInfo.InvariantCulture) + "." + revenueSummary;
        }

        private void FormatMetricChange(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 3) return;
            var metric = weeklyGrid.Rows[e.RowIndex].DataBoundItem as BranchWeeklyMetricDto;
            if (metric == null || !metric.HasComparison || metric.Difference == 0m) { e.CellStyle.ForeColor = Muted; return; }
            e.CellStyle.ForeColor = metric.IsImprovement ? Color.FromArgb(21, 128, 61) : Color.FromArgb(194, 65, 12);
            e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        }

        private void FormatRecentExport(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var item = recentGrid.Rows[e.RowIndex].DataBoundItem as BranchReportExportDto;
            if (item == null) return;
            if (e.ColumnIndex == 0) e.Value = item.Title + Environment.NewLine + item.CreatedAt.ToString("dd MMM yyyy · HH:mm", CultureInfo.InvariantCulture);
            else if (e.ColumnIndex == 1) e.Value = item.Format + " · " + FormatFileSize(item.SizeBytes);
            e.FormattingApplied = true;
        }

        private void ExportReport()
        {
            if (data == null) { ApplyFilters(); if (data == null) return; }
            var format = Convert.ToString(exportFormat.SelectedItem, CultureInfo.InvariantCulture);
            var extension = ExtensionFor(format);
            var reference = "PC-BR-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            var title = Convert.ToString(reportType.SelectedItem, CultureInfo.InvariantCulture);
            var fileName = SafeFileName(title) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture) + extension;
            using (var dialog = new SaveFileDialog { Filter = FilterFor(format), FileName = fileName, AddExtension = true, DefaultExt = extension.TrimStart('.') })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    DateTime from, to;
                    GetPeriod(out from, out to);
                    var sections = Convert.ToString(includeSections.SelectedItem, CultureInfo.InvariantCulture);
                    var rows = BuildExportRows(data, title, sections, sections == "Full audit details", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), to.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Convert.ToString(compare.SelectedItem, CultureInfo.InvariantCulture));
                    WriteExport(dialog.FileName, format, rows, title, branchName);
                    var cachedFile = ExportPath(reference, format);
                    Directory.CreateDirectory(Path.GetDirectoryName(cachedFile));
                    if (!string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(cachedFile), StringComparison.OrdinalIgnoreCase)) File.Copy(dialog.FileName, cachedFile, true);
                    var size = new FileInfo(dialog.FileName).Length;
                    var request = new
                    {
                        Reference = reference, Title = title, Format = format, SizeBytes = size,
                        FromDate = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ToDate = to.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        CompareWith = Convert.ToString(compare.SelectedItem, CultureInfo.InvariantCulture), IncludeSections = Convert.ToString(includeSections.SelectedItem, CultureInfo.InvariantCulture)
                    };
                    try { ApiPost<BranchMutationDto>("api/branchmanager/reports/exported", request); }
                    catch (Exception exception) { MessageBox.Show(this, "The report file was saved, but its export history could not be recorded. " + exception.Message, "Export history error", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                    LoadRecentExports();
                    MessageBox.Show(this, "Report exported to:\r\n" + dialog.FileName, "Export complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception exception) { ShowPageError("The report file could not be exported.", exception); }
            }
        }

        private void PreviewReport()
        {
            if (data == null) return;
            if (MessageBox.Show(this, "Open Print Preview for " + branchName + "?", "Print preview", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPost<BranchMutationDto>("api/branchmanager/reports/printed", new { Reference = "PC-BR-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant(), Title = Convert.ToString(reportType.SelectedItem, CultureInfo.InvariantCulture) });
                printIndex = 0;
                printDetailIndex = 0;
                using (var dialog = new PrintPreviewDialog { Document = printDocument, ClientSize = new Size(740, 500), StartPosition = FormStartPosition.CenterParent }) dialog.ShowDialog(this);
            }
            catch (Exception exception) { ShowPageError("The report print preview could not be opened.", exception); }
        }

        private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            var y = 44;
            using (var title = new Font("Segoe UI", 16F, FontStyle.Bold))
            using (var body = new Font("Segoe UI", 9F))
            using (var bold = new Font("Segoe UI", 9F, FontStyle.Bold))
            {
                e.Graphics.DrawString("PrintCraft CRM · " + branchName, title, Brushes.Black, 44, y); y += 34;
                e.Graphics.DrawString(Convert.ToString(reportType.SelectedItem) + " · " + reportSubtitle.Text, body, Brushes.Black, 44, y); y += 28;
                e.Graphics.DrawString("Metric | This period | Previous period | Change", bold, Brushes.Black, 44, y); y += 20;
                var metrics = data.WeeklyMetrics ?? new List<BranchWeeklyMetricDto>();
                while (printIndex < metrics.Count && y < e.MarginBounds.Bottom - 30)
                {
                    var row = metrics[printIndex++];
                    e.Graphics.DrawString(row.Metric + " | " + row.ThisWeek + " | " + row.LastWeek + " | " + row.Change, body, Brushes.Black, new RectangleF(44, y, e.MarginBounds.Width - 55, 24));
                    y += 24;
                }
                if (printIndex < metrics.Count) { e.HasMorePages = true; return; }
                var details = data.Details ?? new List<BranchReportDto>();
                if (printDetailIndex == 0 && details.Count > 0) { if (y >= e.MarginBounds.Bottom - 40) { e.HasMorePages = true; return; } e.Graphics.DrawString("Report details", bold, Brushes.Black, 44, y); y += 22; }
                while (printDetailIndex < details.Count && y < e.MarginBounds.Bottom - 30)
                {
                    var row = details[printDetailIndex++];
                    e.Graphics.DrawString(row.RecordType + " | " + row.Reference + " | " + row.ClientOrStaff + " | " + row.Detail + " | PHP " + row.Amount.ToString("N2", CultureInfo.InvariantCulture) + " | " + row.Status, body, Brushes.Black, new RectangleF(44, y, e.MarginBounds.Width - 55, 36));
                    y += 38;
                }
                e.HasMorePages = printDetailIndex < details.Count;
            }
        }

        private void RecentExportClicked(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != 2 && e.ColumnIndex != 3)) return;
            var item = recentGrid.Rows[e.RowIndex].DataBoundItem as BranchReportExportDto;
            if (item == null) return;
            if (e.ColumnIndex == 2) OpenExport(item);
            else DownloadExport(item);
        }

        private void OpenExport(BranchReportExportDto item)
        {
            try
            {
                var path = EnsureExportFile(item);
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            catch (Exception exception) { ShowPageError("The selected report could not be opened.", exception); }
        }

        private void DownloadExport(BranchReportExportDto item)
        {
            try
            {
                var source = EnsureExportFile(item);
                using (var dialog = new SaveFileDialog { Filter = FilterFor(item.Format), FileName = SafeFileName(item.Title) + ExtensionFor(item.Format), AddExtension = true, DefaultExt = ExtensionFor(item.Format).TrimStart('.') })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK) File.Copy(source, dialog.FileName, true);
                }
            }
            catch (Exception exception) { ShowPageError("The selected report could not be downloaded.", exception); }
        }

        private string EnsureExportFile(BranchReportExportDto item)
        {
            var path = ExportPath(item.Reference, item.Format);
            if (File.Exists(path)) return path;
            DateTime from, inclusiveTo;
            if (!DateTime.TryParseExact(item.FromDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out from) || !DateTime.TryParseExact(item.ToDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out inclusiveTo))
                throw new InvalidOperationException("This older export has no saved date range and is not stored on this device. Export it again from the current filters.");
            var recovered = FetchReport(item.Title, from, inclusiveTo.AddDays(1), item.CompareWith);
            var rows = BuildExportRows(recovered, item.Title, item.IncludeSections, item.IncludeSections == "Full audit details", item.FromDate, item.ToDate, item.CompareWith);
            WriteExport(path, item.Format, rows, item.Title, recovered.BranchName);
            return path;
        }

        private static List<string[]> BuildExportRows(BranchReportsResponse response, string title, string sections, bool addTimestamp, string fromDate, string toDate, string comparison)
        {
            var rows = new List<string[]>();
            rows.Add(new[] { "PrintCraft CRM - " + (title ?? "Branch report"), response.BranchName ?? string.Empty });
            rows.Add(new[] { "Period", (fromDate ?? string.Empty) + " to " + (toDate ?? string.Empty) });
            rows.Add(new[] { "Compare with", comparison ?? string.Empty });
            rows.Add(new[] { "Generated", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) });
            rows.Add(new[] { "" });
            rows.Add(new[] { "Metric", "This period", "Previous period", "Change" });
            foreach (var metric in response.WeeklyMetrics ?? new List<BranchWeeklyMetricDto>()) rows.Add(new[] { metric.Metric ?? string.Empty, metric.ThisWeek ?? string.Empty, metric.LastWeek ?? string.Empty, metric.Change ?? string.Empty });
            if (sections != "Summary metrics only")
            {
                rows.Add(new[] { "" });
                rows.Add(addTimestamp ? new[] { "Type", "Reference", "Client / staff", "Detail", "Amount PHP", "Status", "Created at" } : new[] { "Type", "Reference", "Client / staff", "Detail", "Amount PHP", "Status" });
                foreach (var item in response.Details ?? new List<BranchReportDto>())
                {
                    var line = new List<string> { item.RecordType ?? string.Empty, item.Reference ?? string.Empty, item.ClientOrStaff ?? string.Empty, item.Detail ?? string.Empty, item.Amount.ToString("N2", CultureInfo.InvariantCulture), item.Status ?? string.Empty };
                    if (addTimestamp) line.Add(item.CreatedAt.HasValue ? item.CreatedAt.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : string.Empty);
                    rows.Add(line.ToArray());
                }
            }
            return rows;
        }

        private static void WriteExport(string path, string format, List<string[]> rows, string title, string branch)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            if (format == "CSV data") File.WriteAllText(path, ToCsv(rows), new UTF8Encoding(true));
            else if (format == "Excel spreadsheet (.xlsx)") WriteXlsx(path, rows, title);
            else WritePdf(path, rows, title, branch);
        }

        private static string ToCsv(List<string[]> rows)
        {
            var text = new StringBuilder();
            foreach (var row in rows) text.AppendLine(string.Join(",", row.Select(Csv)));
            return text.ToString();
        }

        private static string Csv(string value) { return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\""; }

        private static void WriteXlsx(string path, List<string[]> rows, string title)
        {
            var entries = new Dictionary<string, byte[]>();
            WriteZipEntry(entries, "[Content_Types].xml", writer =>
                {
                    writer.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
                    writer.WriteStartElement("Default", "http://schemas.openxmlformats.org/package/2006/content-types"); writer.WriteAttributeString("Extension", "rels"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-package.relationships+xml"); writer.WriteEndElement();
                    writer.WriteStartElement("Default", "http://schemas.openxmlformats.org/package/2006/content-types"); writer.WriteAttributeString("Extension", "xml"); writer.WriteAttributeString("ContentType", "application/xml"); writer.WriteEndElement();
                    writer.WriteStartElement("Override", "http://schemas.openxmlformats.org/package/2006/content-types"); writer.WriteAttributeString("PartName", "/xl/workbook.xml"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"); writer.WriteEndElement();
                    writer.WriteStartElement("Override", "http://schemas.openxmlformats.org/package/2006/content-types"); writer.WriteAttributeString("PartName", "/xl/worksheets/sheet1.xml"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"); writer.WriteEndElement();
                    writer.WriteEndElement();
                });
            WriteZipEntry(entries, "_rels/.rels", writer =>
                {
                    writer.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
                    writer.WriteStartElement("Relationship", "http://schemas.openxmlformats.org/package/2006/relationships"); writer.WriteAttributeString("Id", "rId1"); writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"); writer.WriteAttributeString("Target", "xl/workbook.xml"); writer.WriteEndElement();
                    writer.WriteEndElement();
                });
            WriteZipEntry(entries, "xl/workbook.xml", writer =>
                {
                    writer.WriteStartElement("workbook", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    writer.WriteAttributeString("xmlns", "r", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                    writer.WriteStartElement("sheets", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteStartElement("sheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteAttributeString("name", SafeSheetName(title)); writer.WriteAttributeString("sheetId", "1"); writer.WriteAttributeString("r", "id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships", "rId1"); writer.WriteEndElement(); writer.WriteEndElement();
                    writer.WriteEndElement();
                });
            WriteZipEntry(entries, "xl/_rels/workbook.xml.rels", writer =>
                {
                    writer.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships");
                    writer.WriteStartElement("Relationship", "http://schemas.openxmlformats.org/package/2006/relationships"); writer.WriteAttributeString("Id", "rId1"); writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"); writer.WriteAttributeString("Target", "worksheets/sheet1.xml"); writer.WriteEndElement();
                    writer.WriteEndElement();
                });
            WriteZipEntry(entries, "xl/worksheets/sheet1.xml", writer =>
                {
                    writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    writer.WriteStartElement("sheetData", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                    {
                        writer.WriteStartElement("row", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteAttributeString("r", (rowIndex + 1).ToString(CultureInfo.InvariantCulture));
                        var values = rows[rowIndex] ?? new string[0];
                        for (var columnIndex = 0; columnIndex < values.Length; columnIndex++)
                        {
                            writer.WriteStartElement("c", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteAttributeString("r", ColumnName(columnIndex) + (rowIndex + 1).ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("t", "inlineStr");
                            writer.WriteStartElement("is", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteStartElement("t", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve"); writer.WriteString(values[columnIndex] ?? string.Empty); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
                        }
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement(); writer.WriteEndElement();
                });
            WriteStoredZip(path, entries);
        }

        private static void WriteZipEntry(IDictionary<string, byte[]> entries, string name, Action<XmlWriter> write)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false })) write(writer);
                entries.Add(name, stream.ToArray());
            }
        }

        private static void WriteStoredZip(string path, IDictionary<string, byte[]> entries)
        {
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                var centralDirectory = new List<ZipDirectoryEntry>();
                foreach (var entry in entries)
                {
                    var name = Encoding.UTF8.GetBytes(entry.Key);
                    var data = entry.Value;
                    var crc = Crc32(data);
                    var offset = checked((uint)stream.Position);
                    writer.Write(0x04034b50u); writer.Write((ushort)20); writer.Write((ushort)0x0800); writer.Write((ushort)0);
                    writer.Write((ushort)0); writer.Write((ushort)0x0021); writer.Write(crc); writer.Write((uint)data.Length); writer.Write((uint)data.Length);
                    writer.Write((ushort)name.Length); writer.Write((ushort)0); writer.Write(name); writer.Write(data);
                    centralDirectory.Add(new ZipDirectoryEntry { Name = name, Crc = crc, Size = (uint)data.Length, Offset = offset });
                }
                var directoryOffset = checked((uint)stream.Position);
                foreach (var entry in centralDirectory)
                {
                    writer.Write(0x02014b50u); writer.Write((ushort)20); writer.Write((ushort)20); writer.Write((ushort)0x0800); writer.Write((ushort)0);
                    writer.Write((ushort)0); writer.Write((ushort)0x0021); writer.Write(entry.Crc); writer.Write(entry.Size); writer.Write(entry.Size);
                    writer.Write((ushort)entry.Name.Length); writer.Write((ushort)0); writer.Write((ushort)0); writer.Write((ushort)0); writer.Write((ushort)0);
                    writer.Write(0u); writer.Write(entry.Offset); writer.Write(entry.Name);
                }
                var directorySize = checked((uint)stream.Position - directoryOffset);
                writer.Write(0x06054b50u); writer.Write((ushort)0); writer.Write((ushort)0);
                writer.Write((ushort)centralDirectory.Count); writer.Write((ushort)centralDirectory.Count);
                writer.Write(directorySize); writer.Write(directoryOffset); writer.Write((ushort)0);
            }
        }

        private static uint Crc32(byte[] data)
        {
            var crc = 0xffffffffu;
            foreach (var value in data)
            {
                crc ^= value;
                for (var bit = 0; bit < 8; bit++) crc = (crc & 1) == 1 ? (crc >> 1) ^ 0xedb88320u : crc >> 1;
            }
            return ~crc;
        }

        private sealed class ZipDirectoryEntry
        {
            public byte[] Name { get; set; }
            public uint Crc { get; set; }
            public uint Size { get; set; }
            public uint Offset { get; set; }
        }
        private static string ColumnName(int zeroBased)
        {
            var name = string.Empty;
            var value = zeroBased + 1;
            while (value > 0) { var remainder = (value - 1) % 26; name = (char)('A' + remainder) + name; value = (value - 1) / 26; }
            return name;
        }

        private static string SafeSheetName(string value)
        {
            var name = new string((value ?? "Branch report").Where(character => !"[]:*?/\\".Contains(character)).ToArray());
            return string.IsNullOrWhiteSpace(name) ? "Branch report" : name.Substring(0, Math.Min(31, name.Length));
        }

        private static void WritePdf(string path, List<string[]> rows, string title, string branch)
        {
            var lines = new List<string> { "PrintCraft CRM - " + branch, title, "Generated " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), string.Empty };
            foreach (var row in rows) lines.Add(string.Join(" | ", row ?? new string[0]));
            var wrapped = new List<string>();
            foreach (var line in lines)
            {
                var value = PdfSafe(line);
                while (value.Length > 104) { wrapped.Add(value.Substring(0, 104)); value = value.Substring(104); }
                wrapped.Add(value);
            }
            const int linesPerPage = 48;
            var pageCount = Math.Max(1, (wrapped.Count + linesPerPage - 1) / linesPerPage);
            var fontObject = 3 + pageCount * 2;
            var objects = new List<byte[]>();
            objects.Add(Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
            var kids = string.Join(" ", Enumerable.Range(0, pageCount).Select(index => (3 + index * 2).ToString(CultureInfo.InvariantCulture) + " 0 R"));
            objects.Add(Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [" + kids + "] /Count " + pageCount.ToString(CultureInfo.InvariantCulture) + " >>"));
            for (var page = 0; page < pageCount; page++)
            {
                var pageObject = 3 + page * 2;
                var contentObject = pageObject + 1;
                objects.Add(Encoding.ASCII.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 " + fontObject.ToString(CultureInfo.InvariantCulture) + " 0 R >> >> /Contents " + contentObject.ToString(CultureInfo.InvariantCulture) + " 0 R >>"));
                var content = new StringBuilder("BT /F1 9 Tf 48 748 Td 12 TL\n");
                var end = Math.Min(wrapped.Count, (page + 1) * linesPerPage);
                for (var index = page * linesPerPage; index < end; index++) content.Append("(").Append(PdfEscape(wrapped[index])).Append(") Tj T*\n");
                content.Append("ET");
                var bytes = Encoding.ASCII.GetBytes(content.ToString());
                using (var stream = new MemoryStream())
                {
                    var prefix = Encoding.ASCII.GetBytes("<< /Length " + bytes.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
                    stream.Write(prefix, 0, prefix.Length); stream.Write(bytes, 0, bytes.Length);
                    var suffix = Encoding.ASCII.GetBytes("\nendstream"); stream.Write(suffix, 0, suffix.Length);
                    objects.Add(stream.ToArray());
                }
            }
            objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));
            using (var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                WriteAscii(output, "%PDF-1.4\n");
                var offsets = new List<long> { 0 };
                for (var index = 0; index < objects.Count; index++)
                {
                    offsets.Add(output.Position);
                    WriteAscii(output, (index + 1).ToString(CultureInfo.InvariantCulture) + " 0 obj\n");
                    output.Write(objects[index], 0, objects[index].Length);
                    WriteAscii(output, "\nendobj\n");
                }
                var xref = output.Position;
                WriteAscii(output, "xref\n0 " + (objects.Count + 1).ToString(CultureInfo.InvariantCulture) + "\n0000000000 65535 f \n");
                for (var index = 1; index < offsets.Count; index++) WriteAscii(output, offsets[index].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                WriteAscii(output, "trailer\n<< /Size " + (objects.Count + 1).ToString(CultureInfo.InvariantCulture) + " /Root 1 0 R >>\nstartxref\n" + xref.ToString(CultureInfo.InvariantCulture) + "\n%%EOF");
            }
        }

        private static string PdfSafe(string value)
        {
            var ascii = new StringBuilder(value.Length);
            foreach (var character in value) ascii.Append(character >= 32 && character <= 126 ? character : ' ');
            return ascii.ToString();
        }

        private static string PdfEscape(string value) { return (value ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)"); }
        private static void WriteAscii(Stream stream, string value) { var bytes = Encoding.ASCII.GetBytes(value); stream.Write(bytes, 0, bytes.Length); }

        private static string ExtensionFor(string format)
        {
            if (format == "Excel spreadsheet (.xlsx)") return ".xlsx";
            if (format == "CSV data") return ".csv";
            return ".pdf";
        }

        private static string FilterFor(string format)
        {
            if (format == "Excel spreadsheet (.xlsx)") return "Excel workbook (*.xlsx)|*.xlsx";
            if (format == "CSV data") return "CSV data (*.csv)|*.csv";
            return "PDF document (*.pdf)|*.pdf";
        }

        private static string ExportPath(string reference, string format)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintCraftCrm", "BranchReports", SafeFileName(reference) + ExtensionFor(format));
        }

        private static string SafeFileName(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            return new string((value ?? "Branch_Report").Select(character => invalid.Contains(character) ? '_' : character).ToArray());
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes >= 1024 * 1024) return (bytes / (1024d * 1024d)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            if (bytes >= 1024) return (bytes / 1024d).ToString("0", CultureInfo.InvariantCulture) + " KB";
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }

        private static void BorderPanel(Control panel)
        {
            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(203, 213, 225))) e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
        }
    }
}
