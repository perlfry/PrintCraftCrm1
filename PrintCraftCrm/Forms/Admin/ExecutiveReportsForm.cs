using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.Admin
{
    public sealed class ExecutiveReportsForm : AdminFormBase
    {
        private readonly string[] reportNames = { "Executive sales summary", "Customer retention & loyalty audit", "Branch profitability & material cost", "Order fulfillment & pipeline" };
        private ComboBox reportType;
        private ComboBox branch;
        private DateTimePicker from;
        private DateTimePicker to;
        private Panel previewCanvas;
        private Panel sheet;
        private Label reportHeading;
        private Label sectionHeading;
        private Label selectionLabel;
        private Label reportIdLabel;
        private Label generatedLabel;
        private Label[] metricValues;
        private DataGridView previewGrid;
        private DataTable currentRows;
        private int reportSequence;

        public ExecutiveReportsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Executive Reports")
        {
            if (!SubscriptionFeatureGate.CanUseBusinessIntelligence) { PageHost.Visible = false; return; }
            BuildPage();
            LoadBranches();
            LoadReport();
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 126F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE / ADMINISTRATION / REPORTING", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = "Executive Reports", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = "Turn business performance into board-ready reports.", AutoSize = true, Location = new Point(1, 49), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F) });
            layout.Controls.Add(heading, 0, 0);

            var filterCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(12, 8, 12, 8), Margin = new Padding(0, 0, 0, 8) };
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, AutoScroll = true, BackColor = Color.White, Padding = Padding.Empty, Margin = Padding.Empty };
            reportType = new ComboBox { Width = 206, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 10, 0) };
            reportType.Items.AddRange(reportNames); reportType.SelectedIndex = 0;
            branch = new ComboBox { Width = 166, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 10, 0) };
            from = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 8, 0) };
            to = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 10, 0) };
            filters.Controls.Add(FilterGroup("Report type", reportType, 216));
            filters.Controls.Add(FilterGroup("Branch", branch, 176));
            filters.Controls.Add(FilterGroup("From", from, 128));
            filters.Controls.Add(FilterGroup("To", to, 130));
            var generate = ActionButton("Generate & Print Report", true); generate.Width = 158; generate.Margin = new Padding(0, 17, 8, 0); generate.Click += delegate { if (LoadReport()) PrintReport(); };
            var export = ActionButton("Export CSV", false); export.Width = 104; export.Margin = new Padding(0, 17, 0, 0); export.Click += delegate { ExportReport(); };
            filters.Controls.Add(generate); filters.Controls.Add(export);
            filterCard.Controls.Add(filters);
            layout.Controls.Add(filterCard, 0, 1);

            var strip = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            strip.Controls.Add(new Label { Text = "PRINT PREVIEW", AutoSize = true, Location = new Point(0, 7), ForeColor = Navy, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            var fit = new Label { Text = "A4 landscape · 1 page · Fit to page", AutoSize = true, Location = new Point(0, 7), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) };
            strip.Controls.Add(fit); strip.Resize += delegate { fit.Left = Math.Max(0, strip.ClientSize.Width - fit.Width); };
            layout.Controls.Add(strip, 0, 2);

            previewCanvas = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, AutoScroll = true, Padding = new Padding(8, 4, 8, 12) };
            BuildReportSheet();
            previewCanvas.Controls.Add(sheet);
            previewCanvas.Resize += delegate { ResizeSheet(); };
            layout.Controls.Add(previewCanvas, 0, 3);
            PageHost.Controls.Add(layout);
        }

        private void BuildReportSheet()
        {
            sheet = new Panel { Width = 920, Height = 590, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Top };
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Padding = new Padding(22, 14, 22, 12) };
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));

            var docHeader = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            docHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F)); docHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            var left = new Panel { Dock = DockStyle.Fill };
            left.Controls.Add(new Label { Text = "PrintCraft", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 17F, FontStyle.Bold) });
            reportHeading = new Label { Text = "EXECUTIVE SALES SUMMARY", AutoSize = false, Location = new Point(0, 28), Size = new Size(520, 17), ForeColor = Orange, Font = new Font("Segoe UI", 8F, FontStyle.Bold), AutoEllipsis = true };
            selectionLabel = new Label { Text = string.Empty, AutoSize = false, Location = new Point(0, 49), Size = new Size(520, 20), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true };
            left.Controls.Add(reportHeading); left.Controls.Add(selectionLabel);
            var right = new Panel { Dock = DockStyle.Fill };
            reportIdLabel = new Label { Text = "REPORT ID", Dock = DockStyle.Top, Height = 18, ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold), TextAlign = ContentAlignment.TopRight };
            generatedLabel = new Label { Text = string.Empty, Dock = DockStyle.Top, Height = 22, ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.TopRight };
            right.Controls.Add(generatedLabel); right.Controls.Add(reportIdLabel);
            docHeader.Controls.Add(left, 0, 0); docHeader.Controls.Add(right, 1, 0);
            body.Controls.Add(docHeader, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            var metricTitles = new[] { "Gross revenue", "Gross margin", "Completed orders", "Active clients" };
            metricValues = new Label[4];
            for (var i = 0; i < 4; i++)
            {
                metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
                var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 8, 0), Padding = new Padding(8, 5, 6, 4) };
                card.Controls.Add(new Label { Text = metricTitles[i], Dock = DockStyle.Top, Height = 16, ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold), AutoEllipsis = true });
                metricValues[i] = new Label { Text = "PHP 0.00", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
                card.Controls.Add(metricValues[i]); metrics.Controls.Add(card, i, 0);
            }
            body.Controls.Add(metrics, 0, 1);
            sectionHeading = new Label { Text = "BRANCH PERFORMANCE BREAKDOWN", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            body.Controls.Add(sectionHeading, 0, 2);

            previewGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Both,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 28,
                RowTemplate = { Height = 27 },
                Font = new Font("Segoe UI", 7.5F),
                GridColor = Border,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252), ForeColor = Navy, Font = new Font("Segoe UI", 7F, FontStyle.Bold) },
                DefaultCellStyle = new DataGridViewCellStyle { ForeColor = Navy, Font = new Font("Segoe UI", 7.5F), SelectionBackColor = Color.FromArgb(255, 237, 213), SelectionForeColor = Navy }
            };
            ApplyAdminGridStyle(previewGrid);
            body.Controls.Add(previewGrid, 0, 3);

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 50F)); footer.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            footer.Controls.Add(new Label { Text = "Currency: PHP · Gross margin = revenue less material cost", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            footer.Controls.Add(new Label { Text = "Prepared By: " + (string.IsNullOrWhiteSpace(StaffName) ? "Administrator" : StaffName) + " · Admin", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 7F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            footer.Controls.Add(new Label { Text = "Approved By: _______________", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 7F), TextAlign = ContentAlignment.MiddleRight }, 1, 0);
            footer.Controls.Add(new Label { Text = "PrintCraft / Confidential - Internal use only", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), TextAlign = ContentAlignment.MiddleRight }, 1, 1);
            body.Controls.Add(footer, 0, 4);
            sheet.Controls.Add(body);
            sheet.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 3, BackColor = Orange });
            ResizeSheet();
        }

        private void ResizeSheet()
        {
            if (sheet == null || previewCanvas == null) return;
            sheet.Width = Math.Max(720, previewCanvas.ClientSize.Width - 34);
            sheet.Left = Math.Max(8, (previewCanvas.ClientSize.Width - sheet.Width) / 2);
        }

        private static Control FilterGroup(string label, Control control, int width)
        {
            var group = new Panel { Width = width, Height = 54, Margin = new Padding(0, 0, 8, 0) };
            group.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            control.Location = new Point(0, 19); control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; control.Width = width;
            group.Controls.Add(control);
            return group;
        }

        private void LoadBranches()
        {
            try
            {
                var rows = ApiGetRows("api/admin/lookups?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                branch.Items.Clear(); branch.Items.Add("All branches");
                foreach (var row in rows) if (row.ContainsKey("BranchName")) branch.Items.Add(Convert.ToString(row["BranchName"]));
                if (branch.Items.Count > 0) branch.SelectedIndex = 0;
            }
            catch (Exception exception) { MessageBox.Show(this, "The branch list could not be loaded. " + exception.Message, "Admin data error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private bool LoadReport()
        {
            if (to.Value.Date < from.Value.Date) { MessageBox.Show(this, "The end date must be on or after the start date.", "Invalid report range", MessageBoxButtons.OK, MessageBoxIcon.Information); return false; }
            try
            {
                var branchName = branch.SelectedIndex > 0 ? Convert.ToString(branch.SelectedItem) : string.Empty;
                var path = "api/admin/reports?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture) + "&reportType=" + Q(Convert.ToString(reportType.SelectedItem)) + "&branchName=" + Q(branchName) + "&fromDate=" + Q(from.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)) + "&toDate=" + Q(to.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
                var response = ApiGet<Dictionary<string, object>>(path);
                if (response == null || !response.ContainsKey("rows")) throw new InvalidOperationException("The reporting service returned an incomplete response.");
                currentRows = ToDataTable(response["rows"]);
                var summary = response.ContainsKey("summary") ? response["summary"] as Dictionary<string, object> : null;
                if (summary == null) throw new InvalidOperationException("The reporting service did not return summary metrics.");
                var grossRevenue = SummaryValue(summary, "grossRevenue");
                var grossMargin = SummaryValue(summary, "grossMargin");
                var completedOrders = SummaryValue(summary, "completedOrders");
                var activeClients = SummaryValue(summary, "activeClients");
                metricValues[0].Text = "PHP " + grossRevenue.ToString("N2", System.Globalization.CultureInfo.CurrentCulture);
                metricValues[1].Text = "PHP " + grossMargin.ToString("N2", System.Globalization.CultureInfo.CurrentCulture);
                metricValues[2].Text = completedOrders.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);
                metricValues[3].Text = activeClients.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);
                var selectedBranch = branch.SelectedIndex > 0 ? Convert.ToString(branch.SelectedItem) : "All branches";
                selectionLabel.Text = from.Value.ToString("dd MMM yyyy") + " - " + to.Value.ToString("dd MMM yyyy") + "  |  " + selectedBranch;
                reportHeading.Text = Convert.ToString(reportType.SelectedItem).ToUpperInvariant();
                sectionHeading.Text = reportType.SelectedIndex == 1 ? "CUSTOMER RETENTION BREAKDOWN" : reportType.SelectedIndex == 3 ? "ORDER FULFILLMENT PIPELINE" : "BRANCH PERFORMANCE BREAKDOWN";
                reportIdLabel.Text = "REPORT ID  ER-" + DateTime.Today.ToString("yyyy-MM") + "-" + (++reportSequence).ToString("D3", System.Globalization.CultureInfo.InvariantCulture);
                generatedLabel.Text = "Generated " + DateTime.Now.ToString("dd MMM yyyy  HH:mm");
                previewGrid.DataSource = BuildReportTable();
                ApplyGridFormatting();
                return true;
            }
            catch (Exception exception) { MessageBox.Show(this, "The report could not be previewed. " + exception.Message, "Report error", MessageBoxButtons.OK, MessageBoxIcon.Error); return false; }
        }

        private static decimal SummaryValue(Dictionary<string, object> summary, string name)
        {
            object value;
            return summary.TryGetValue(name, out value) && value != null ? Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture) : 0m;
        }

        private DataTable BuildReportTable()
        {
            if (currentRows == null) return new DataTable();
            var table = currentRows.Copy();
            if (table.Rows.Count == 0 || table.Columns.Count == 0) return table;
            var firstText = table.Columns.Cast<DataColumn>().FirstOrDefault(column => table.Rows.Cast<DataRow>().Any(row => row[column] is string));
            var total = table.NewRow();
            if (firstText != null) total[firstText] = "TOTAL";
            foreach (DataColumn column in table.Columns)
            {
                if (string.Equals(column.ColumnName, "ActiveClients", StringComparison.OrdinalIgnoreCase)) continue;
                var sample = table.Rows.Cast<DataRow>().Select(row => row[column]).FirstOrDefault(value => value != null && value != DBNull.Value);
                if (sample == null || sample is string || sample is DateTime || sample is bool) continue;
                decimal sum = 0m;
                foreach (DataRow row in table.Rows) if (!row.IsNull(column)) sum += Convert.ToDecimal(row[column], System.Globalization.CultureInfo.InvariantCulture);
                total[column] = sum;
            }
            table.Rows.Add(total);
            return table;
        }

        private void ApplyGridFormatting()
        {
            foreach (DataGridViewColumn column in previewGrid.Columns)
            {
                var sample = previewGrid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).Select(row => row.Cells[column.Index].Value).FirstOrDefault(value => value != null && value != DBNull.Value);
                if (sample is decimal || sample is double || sample is float || sample is int || sample is long || sample is short)
                {
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    if (column.Name.IndexOf("Revenue", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.IndexOf("Margin", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.IndexOf("Cost", StringComparison.OrdinalIgnoreCase) >= 0) column.DefaultCellStyle.Format = "N2";
                }
            }
            if (previewGrid.Rows.Count > 0 && previewGrid.Columns.Count > 0)
            {
                var total = previewGrid.Rows[previewGrid.Rows.Count - 1];
                if (Convert.ToString(total.Cells[0].Value) == "TOTAL")
                {
                    total.DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);
                    total.DefaultCellStyle.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
                    total.DividerHeight = 1;
                }
            }
        }

        private void ExportReport()
        {
            if (currentRows == null || currentRows.Rows.Count == 0) { MessageBox.Show(this, "Generate a report with data before exporting.", "No report data", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = "PrintCraft_ExecutiveReport_" + DateTime.Today.ToString("yyyyMMdd") + ".csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var table = BuildReportTable();
                var builder = new StringBuilder(); builder.AppendLine(string.Join(",", table.Columns.Cast<DataColumn>().Select(column => Csv(column.ColumnName))));
                foreach (DataRow row in table.Rows) builder.AppendLine(string.Join(",", table.Columns.Cast<DataColumn>().Select(column => Csv(Convert.ToString(row[column])))));
                System.IO.File.WriteAllText(dialog.FileName, builder.ToString(), Encoding.UTF8);
            }
        }

        private void PrintReport()
        {
            if (currentRows == null || currentRows.Rows.Count == 0) { MessageBox.Show(this, "Generate a report with data before printing.", "No report data", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var table = BuildReportTable();
            using (var document = new PrintDocument())
            {
                document.DocumentName = Convert.ToString(reportType.SelectedItem);
                document.DefaultPageSettings.Landscape = true;
                document.DefaultPageSettings.Margins = new Margins(35, 35, 35, 35);
                document.DefaultPageSettings.PaperSize = new PaperSize("A4", 1169, 827);
                var rowIndex = 0;
                document.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    var y = e.MarginBounds.Top;
                    using (var titleFont = new Font("Segoe UI", 15F, FontStyle.Bold)) using (var headerFont = new Font("Segoe UI", 8F, FontStyle.Bold)) using (var bodyFont = new Font("Segoe UI", 7F)) using (var brush = new SolidBrush(Color.FromArgb(15, 23, 42)))
                    {
                        e.Graphics.DrawString("PrintCraft  |  " + document.DocumentName.ToUpperInvariant(), titleFont, brush, e.MarginBounds.Left, y); y += 30;
                        e.Graphics.DrawString(selectionLabel.Text + "  |  " + reportIdLabel.Text, bodyFont, brush, e.MarginBounds.Left, y); y += 18;
                        e.Graphics.DrawString("Gross revenue: " + metricValues[0].Text + "     Gross margin: " + metricValues[1].Text + "     Completed orders: " + metricValues[2].Text + "     Active clients: " + metricValues[3].Text, bodyFont, brush, e.MarginBounds.Left, y); y += 26;
                        var columnWidth = e.MarginBounds.Width / Math.Max(1, table.Columns.Count);
                        for (var i = 0; i < table.Columns.Count; i++) e.Graphics.DrawString(table.Columns[i].ColumnName.ToUpperInvariant(), headerFont, brush, new RectangleF(e.MarginBounds.Left + i * columnWidth, y, columnWidth, 24));
                        y += 23;
                        while (rowIndex < table.Rows.Count && y + 22 < e.MarginBounds.Bottom - 34)
                        {
                            for (var i = 0; i < table.Columns.Count; i++) e.Graphics.DrawString(Convert.ToString(table.Rows[rowIndex][i]), bodyFont, brush, new RectangleF(e.MarginBounds.Left + i * columnWidth, y, columnWidth - 4, 22));
                            y += 22; rowIndex++;
                        }
                        e.Graphics.DrawString("Prepared By: " + (string.IsNullOrWhiteSpace(StaffName) ? "Administrator" : StaffName) + " · Admin     Approved By: _______________", bodyFont, brush, e.MarginBounds.Left, e.MarginBounds.Bottom - 28);
                        e.Graphics.DrawString("PrintCraft / Confidential - Internal use only", bodyFont, brush, e.MarginBounds.Right - 190, e.MarginBounds.Bottom - 14);
                    }
                    e.HasMorePages = rowIndex < table.Rows.Count;
                };
                using (var dialog = new PrintDialog { Document = document, UseEXDialog = true }) if (dialog.ShowDialog(this) == DialogResult.OK) document.Print();
            }
        }

        private static string Csv(string value) { return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\""; }
    }
}
