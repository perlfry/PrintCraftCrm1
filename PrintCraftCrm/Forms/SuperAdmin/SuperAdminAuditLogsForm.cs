using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminAuditLogsForm : SuperAdminPageForm
    {
        private ComboBox role;
        private ComboBox module;
        private ComboBox period;
        private ComboBox outcome;
        private TextBox search;
        private DataGridView grid;
        private Label pageSummary;
        private Button previous;
        private Button next;
        private readonly Timer searchTimer = new Timer { Interval = 350 };
        private readonly Timer refreshTimer = new Timer { Interval = 10000 };
        private int currentPage = 1;
        private const int PageSize = 7;
        private int totalCount;
        private readonly FrontDeskRepository repository = new FrontDeskRepository();

        public SuperAdminAuditLogsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "View Audit Logs")
        {
            BuildPage(); LoadAudit();
            refreshTimer.Tick += delegate { if (Visible && !IsDisposed && !searchTimer.Enabled) LoadAudit(false); };
            Shown += delegate { refreshTimer.Start(); };
            FormClosed += delegate { refreshTimer.Stop(); searchTimer.Stop(); };
        }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            header.Controls.Add(PageHeading("Audit Logs", "Investigate security events and track changes across the platform."));
            var export = ActionButton("Export CSV", false); export.Size = new Size(100, 36); export.Location = new Point(0, 3); export.Anchor = AnchorStyles.Top | AnchorStyles.Right; export.Click += delegate { ExportCsv(); };
            header.Controls.Add(export); header.Resize += delegate { export.Left = header.ClientSize.Width - export.Width; };
            layout.Controls.Add(header, 0, 0);

            var card = Surface(); card.Padding = new Padding(13); card.Margin = Padding.Empty;
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            var trailHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            trailHeader.Controls.Add(new Label { Text = "Security & activity trail", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            trailHeader.Controls.Add(new Label { Text = "An immutable record of platform events. Timestamps use PHT (UTC+08).", AutoSize = true, Location = new Point(1, 25), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            var live = CreateStatusPill("Live log", "Healthy"); live.Location = new Point(0, 5);
            trailHeader.Controls.Add(live); trailHeader.Resize += delegate { live.Left = trailHeader.ClientSize.Width - live.Width; }; live.SizeChanged += delegate { live.Left = trailHeader.ClientSize.Width - live.Width; };

            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 2, 0, 4), Padding = Padding.Empty };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14F));
            search = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 2, 6, 2), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(search, "Search actor, action, or event ID...");
            period = FilterCombo("Last 7 days", "Today", "Last 30 days", "All time");
            module = FilterCombo("All modules", "Authentication", "Credentials", "Subscriptions", "Policies", "Cloud & DB", "Admin Catalog", "Voids & Refunds");
            role = FilterCombo("All roles", "SuperAdmin", "Admin", "Branch Manager", "Production", "Front Desk", "System");
            outcome = FilterCombo("All outcomes", "Success", "Blocked", "Warning", "Recorded");
            filters.Controls.Add(search, 0, 0); filters.Controls.Add(period, 1, 0); filters.Controls.Add(module, 2, 0); filters.Controls.Add(role, 3, 0); filters.Controls.Add(outcome, 4, 0);
            grid = CreateGrid(); grid.AutoGenerateColumns = false; grid.RowTemplate.Height = 46; grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Timestamp", HeaderText = "TIMESTAMP (PHT)", DataPropertyName = "Timestamp", FillWeight = 18, MinimumWidth = 115, DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True } });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Actor", HeaderText = "ACTOR", DataPropertyName = "Actor", FillWeight = 16, MinimumWidth = 90 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Role", HeaderText = "ROLE", DataPropertyName = "Role", FillWeight = 8, MinimumWidth = 70 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Module", HeaderText = "MODULE", DataPropertyName = "Module", FillWeight = 14, MinimumWidth = 90 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Action", HeaderText = "ACTION", DataPropertyName = "Action", FillWeight = 34, MinimumWidth = 180 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Outcome", HeaderText = "OUTCOME", DataPropertyName = "Outcome", FillWeight = 10, MinimumWidth = 78 });
            ConfigureGovernanceGrid(grid, "Outcome");
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            pageSummary = new Label { Text = "Showing 0 events", AutoSize = true, Location = new Point(0, 10), ForeColor = Muted, Font = new Font("Segoe UI", 8F) };
            previous = ActionButton("Previous", false); previous.Size = new Size(72, 28); previous.Location = new Point(0, 3); previous.Anchor = AnchorStyles.Top | AnchorStyles.Right; previous.Click += delegate { if (currentPage > 1) { currentPage--; LoadAudit(); } };
            var pageNumber = new Label { Name = "pageNumber", Text = "1", AutoSize = false, Size = new Size(26, 28), Location = new Point(0, 3), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Navy, BackColor = Color.FromArgb(241, 245, 249), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            next = ActionButton("Next", false); next.Size = new Size(62, 28); next.Location = new Point(0, 3); next.Anchor = AnchorStyles.Top | AnchorStyles.Right; next.Click += delegate { if (currentPage * PageSize < totalCount) { currentPage++; LoadAudit(); } };
            footer.Controls.Add(pageSummary); footer.Controls.Add(previous); footer.Controls.Add(pageNumber); footer.Controls.Add(next);
            footer.Resize += delegate { next.Left = footer.ClientSize.Width - next.Width; pageNumber.Left = next.Left - pageNumber.Width - 5; previous.Left = pageNumber.Left - previous.Width - 5; };
            content.Controls.Add(trailHeader, 0, 0); content.Controls.Add(filters, 0, 1); content.Controls.Add(grid, 0, 2); content.Controls.Add(footer, 0, 3); card.Controls.Add(content);
            layout.Controls.Add(card, 0, 1); PageHost.Controls.Add(layout);
            searchTimer.Tick += delegate { searchTimer.Stop(); currentPage = 1; LoadAudit(); };
            search.TextChanged += delegate { searchTimer.Stop(); searchTimer.Start(); };
            period.SelectedIndexChanged += delegate { currentPage = 1; LoadAudit(); };
            module.SelectedIndexChanged += delegate { currentPage = 1; LoadAudit(); };
            role.SelectedIndexChanged += delegate { currentPage = 1; LoadAudit(); };
            outcome.SelectedIndexChanged += delegate { currentPage = 1; LoadAudit(); };
        }

        private ComboBox FilterCombo(string first, params string[] values)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(0, 2, 6, 2) };
            combo.Items.Add(first); if (values != null) combo.Items.AddRange(values); combo.SelectedIndex = 0; return combo;
        }

        private void LoadAudit(bool showErrors = true)
        {
            try
            {
                DateTime? fromDate; DateTime? toDate; GetPeriodRange(out fromDate, out toDate);
                var selectedRole = role.SelectedIndex <= 0 ? string.Empty : Convert.ToString(role.SelectedItem);
                var selectedModule = module.SelectedIndex <= 0 ? string.Empty : Convert.ToString(module.SelectedItem);
                var selectedOutcome = outcome.SelectedIndex <= 0 ? string.Empty : Convert.ToString(outcome.SelectedItem);
                var rows = repository.GetSuperAdminAuditLogsPaged(selectedRole, selectedModule, fromDate, toDate, selectedOutcome, InputValue(search, "Search actor, action, or event ID..."), currentPage, PageSize, out totalCount);
                var table = new DataTable(); table.Columns.Add("Timestamp", typeof(string)); table.Columns.Add("Actor", typeof(string)); table.Columns.Add("Role", typeof(string)); table.Columns.Add("Module", typeof(string)); table.Columns.Add("Action", typeof(string)); table.Columns.Add("Outcome", typeof(string));
                foreach (DataRow item in rows.Rows)
                {
                    var details = item.IsNull("Details") ? string.Empty : Convert.ToString(item["Details"]);
                    var createdAt = item.IsNull("CreatedAt") ? (DateTime?)null : (DateTime)item["CreatedAt"];
                    table.Rows.Add(PhtDateTime(createdAt, "dd MMM yyyy\nhh:mm:ss tt"), Convert.ToString(item["Username"]), Convert.ToString(item["UserRole"]), Convert.ToString(item["Module"]), Convert.ToString(item["Action"]) + (string.IsNullOrWhiteSpace(details) ? string.Empty : " · " + details), item.IsNull("Outcome") ? "Recorded" : Convert.ToString(item["Outcome"]));
                }
                grid.DataSource = table;
                var first = totalCount == 0 ? 0 : (currentPage - 1) * PageSize + 1; var last = Math.Min(currentPage * PageSize, totalCount);
                pageSummary.Text = "Showing " + first.ToString("N0", CultureInfo.InvariantCulture) + "-" + last.ToString("N0", CultureInfo.InvariantCulture) + " of " + totalCount.ToString("N0", CultureInfo.InvariantCulture) + " events";
                previous.Enabled = currentPage > 1; next.Enabled = currentPage * PageSize < totalCount;
                var pageNumber = FindControl<Label>(this, "pageNumber"); if (pageNumber != null) pageNumber.Text = currentPage.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception exception) { pageSummary.Text = "Live refresh failed: " + exception.Message; if (showErrors) ShowPageError("Audit logs could not be loaded.", exception); }
        }

        private void GetPeriodRange(out DateTime? fromDate, out DateTime? toDate)
        {
            fromDate = null; toDate = null;
            var selected = Convert.ToString(period.SelectedItem);
            if (selected == "All time") return;
            var phtToday = ToPht(DateTime.UtcNow).Date;
            var days = selected == "Today" ? 0 : selected == "Last 30 days" ? 29 : 6;
            fromDate = DateTime.SpecifyKind(phtToday.AddDays(-days).AddHours(-8), DateTimeKind.Utc);
            toDate = DateTime.SpecifyKind(phtToday.AddDays(1).AddHours(-8), DateTimeKind.Utc);
        }

        private void ExportCsv()
        {
            try
            {
                const int exportPageSize = 1000;
                DateTime? fromDate; DateTime? toDate; GetPeriodRange(out fromDate, out toDate);
                var selectedRole = role.SelectedIndex <= 0 ? string.Empty : Convert.ToString(role.SelectedItem);
                var selectedModule = module.SelectedIndex <= 0 ? string.Empty : Convert.ToString(module.SelectedItem);
                var selectedOutcome = outcome.SelectedIndex <= 0 ? string.Empty : Convert.ToString(outcome.SelectedItem);
                var query = InputValue(search, "Search actor, action, or event ID...");
                int exportTotal;
                var rows = new List<AuditExportRow>();
                var page = 1;
                do
                {
                    var pageRows = repository.GetSuperAdminAuditLogsPaged(selectedRole, selectedModule, fromDate, toDate, selectedOutcome, query, page, exportPageSize, out exportTotal);
                    foreach (DataRow item in pageRows.Rows) rows.Add(new AuditExportRow
                    {
                        LogId = Convert.ToInt32(item["LogId"]),
                        Username = Convert.ToString(item["Username"]),
                        UserRole = Convert.ToString(item["UserRole"]),
                        Module = Convert.ToString(item["Module"]),
                        Action = Convert.ToString(item["Action"]),
                        Details = item.IsNull("Details") ? string.Empty : Convert.ToString(item["Details"]),
                        Outcome = item.IsNull("Outcome") ? "Recorded" : Convert.ToString(item["Outcome"]),
                        CreatedAt = item.IsNull("CreatedAt") ? (DateTime?)null : (DateTime)item["CreatedAt"]
                    });
                    if (pageRows.Rows.Count == 0 && rows.Count < exportTotal) throw new InvalidOperationException("The audit export stopped before all matching events were retrieved.");
                    page++;
                }
                while ((long)(page - 1) * exportPageSize < exportTotal);
                using (var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = "PrintCraft-Audit-Logs-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv", Title = "Export audit logs" })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    var lines = new List<string> { "Event ID,Timestamp (PHT),Actor,Role,Module,Action,Details,Outcome" };
                    foreach (var row in rows) lines.Add(string.Join(",", row.LogId.ToString(CultureInfo.InvariantCulture), Csv(PhtDateTime(row.CreatedAt)), Csv(row.Username), Csv(row.UserRole), Csv(row.Module), Csv(row.Action), Csv(row.Details), Csv(row.Outcome)));
                    File.WriteAllLines(dialog.FileName, lines);
                    MessageBox.Show(this, "Exported " + rows.Count.ToString("N0", CultureInfo.InvariantCulture) + " audit events.", "Export complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception exception) { ShowPageError("Audit logs could not be exported.", exception); }
        }

        private static string Csv(string value) { return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\""; }

        private sealed class AuditExportRow { public int LogId { get; set; } public string Username { get; set; } public string UserRole { get; set; } public string Module { get; set; } public string Action { get; set; } public string Details { get; set; } public string Outcome { get; set; } public DateTime? CreatedAt { get; set; } }

        private static T FindControl<T>(Control parent, string name) where T : Control
        {
            foreach (Control control in parent.Controls)
            {
                if (control.Name == name && control is T) return (T)control;
                var nested = FindControl<T>(control, name); if (nested != null) return nested;
            }
            return null;
        }
    }
}
