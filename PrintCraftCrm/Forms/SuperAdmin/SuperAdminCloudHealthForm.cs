using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminCloudHealthForm : SuperAdminPageForm
    {
        private readonly List<Label> metricValues = new List<Label>();
        private readonly List<Label> metricNotes = new List<Label>();
        private readonly List<StatusPillLabel> metricStatuses = new List<StatusPillLabel>();
        private readonly List<Panel> metricCards = new List<Panel>();
        private readonly Timer healthRefreshTimer = new Timer { Interval = 15000 };
        private readonly ToolTip cloudStatusToolTip = new ToolTip();
        private DataGridView nodesGrid;
        private StatusPillLabel nodeCount;
        private Label lastChecked;
        private Label recoveryText;
        private StatusPillLabel recoveryBadge;
        private SuperAdminHealthDto health;
        private bool cloudProbeInProgress;
        private bool hasCloudProbeResult;
        private DateTime lastCloudProbeUtc = DateTime.MinValue;
        private readonly System.Threading.CancellationTokenSource cloudProbeLifetime = new System.Threading.CancellationTokenSource();
        private readonly FrontDeskRepository repository = new FrontDeskRepository();
        private readonly CloudSyncService cloudSync = new CloudSyncService();

        public SuperAdminCloudHealthForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Manage Cloud Sync & DB Health")
        {
            BuildPage(); LoadHealth();
            healthRefreshTimer.Tick += delegate { if (Visible && !IsDisposed) LoadHealth(false); };
            Shown += delegate { healthRefreshTimer.Start(); };
            FormClosed += delegate { healthRefreshTimer.Stop(); cloudProbeLifetime.Cancel(); };
        }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            var heading = PageHeading("Cloud Sync & DB Health", "Monitor replication, database nodes, and backup recovery points.");
            var title = heading.Controls.OfType<Label>().FirstOrDefault(label => label.Text == "Cloud Sync & DB Health");
            header.Controls.Add(heading);
            var export = ActionButton("Export Backup", false); export.Size = new Size(120, 36); export.Location = new Point(0, 3); export.Anchor = AnchorStyles.Top | AnchorStyles.Right; export.Click += delegate { ExportBackup(); };
            var sync = ActionButton("Sync Now (Push to Cloud)", true); sync.Size = new Size(196, 36); sync.Location = new Point(0, 3); sync.Anchor = AnchorStyles.Top | AnchorStyles.Right; sync.Click += delegate { Sync(); };
            var pull = ActionButton("Pull from Cloud -> Local", false); pull.Size = new Size(184, 36); pull.Location = new Point(0, 3); pull.Anchor = AnchorStyles.Top | AnchorStyles.Right; pull.Click += delegate { Pull(); };
            header.Controls.Add(export); header.Controls.Add(sync); header.Controls.Add(pull);
            Action layoutHeader = delegate
            {
                sync.Left = header.ClientSize.Width - sync.Width;
                pull.Left = sync.Left - pull.Width - 8;
                export.Left = pull.Left - export.Width - 8;
                if (title != null) title.Width = Math.Max(220, export.Left - title.Left - 12);
            };
            header.Resize += delegate { layoutHeader(); };
            layoutHeader();
            layout.Controls.Add(header, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = new Padding(0, 0, 0, 10), Padding = Padding.Empty };
            for (var index = 0; index < 4; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.Controls.Add(BuildMetric("Sync latency (p50)", "— ms", "Measured SQL response", 0), 0, 0);
            metrics.Controls.Add(BuildMetric("Peak branch latency", "— ms", "Waiting for branch probes", 1), 1, 0);
            metrics.Controls.Add(BuildMetric("Database nodes", "0 / 0", "No branch endpoints checked", 2), 2, 0);
            metrics.Controls.Add(BuildMetric("Last backup", "Never", "No verified snapshot exported", 3), 3, 0);
            layout.Controls.Add(metrics, 0, 1);

            var nodesCard = Surface(); nodesCard.Padding = new Padding(14); nodesCard.Margin = new Padding(0, 0, 0, 8);
            var nodeLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            nodeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); nodeLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); nodeLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            var nodeHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            nodeHeader.Controls.Add(new Label { Text = "Node health", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            nodeHeader.Controls.Add(new Label { Text = "Local branch nodes and verified remote cloud SQL targets.", AutoSize = true, Location = new Point(0, 23), ForeColor = Muted, Font = new Font("Segoe UI", 8F), UseMnemonic = false });
            nodeCount = CreateStatusPill("0 online", "Healthy");
            nodeHeader.Controls.Add(nodeCount); nodeHeader.Resize += delegate { nodeCount.Left = nodeHeader.ClientSize.Width - nodeCount.Width; }; nodeCount.SizeChanged += delegate { nodeCount.Left = nodeHeader.ClientSize.Width - nodeCount.Width; };
            nodesGrid = CreateGrid(); nodesGrid.AutoGenerateColumns = true; ConfigureGovernanceGrid(nodesGrid, "Health");
            var nodeFooter = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            nodeFooter.Controls.Add(new Label { Text = "Live heartbeat monitor", AutoSize = true, Location = new Point(0, 4), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            lastChecked = new Label { Text = "Last checked —", AutoSize = true, Location = new Point(0, 4), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            nodeFooter.Controls.Add(lastChecked); nodeFooter.Resize += delegate { lastChecked.Left = nodeFooter.ClientSize.Width - lastChecked.Width; };
            nodeLayout.Controls.Add(nodeHeader, 0, 0); nodeLayout.Controls.Add(nodesGrid, 0, 1); nodeLayout.Controls.Add(nodeFooter, 0, 2); nodesCard.Controls.Add(nodeLayout);
            layout.Controls.Add(nodesCard, 0, 2);

            var recovery = Surface(); recovery.Padding = new Padding(13, 9, 13, 9); recovery.Margin = Padding.Empty;
            var recoveryHeader = new Label { Text = "Latest recovery point", AutoSize = true, Location = new Point(13, 9), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            recoveryText = new Label { Text = "No exported JSON snapshot yet.", AutoSize = false, Size = new Size(700, 18), Location = new Point(13, 33), ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            recoveryBadge = CreateStatusPill("Awaiting backup", "Warning"); recoveryBadge.Location = new Point(0, 12);
            recovery.Controls.Add(recoveryHeader); recovery.Controls.Add(recoveryText); recovery.Controls.Add(recoveryBadge); recovery.Resize += delegate { recoveryBadge.Left = recovery.ClientSize.Width - recoveryBadge.Width - 4; recoveryText.Width = Math.Max(100, recoveryBadge.Left - recoveryText.Left - 12); };
            layout.Controls.Add(recovery, 0, 3); PageHost.Controls.Add(layout);
        }

        private Control BuildMetric(string title, string initialValue, string note, int index)
        {
            var card = Surface(); card.Padding = new Padding(12, 10, 12, 8); card.Margin = new Padding(index == 0 ? 0 : 5, 0, index == 3 ? 0 : 5, 0); card.Cursor = Cursors.Hand; card.Tag = index;
            var titleLabel = new Label { Text = title, AutoSize = false, Location = new Point(12, 8), Size = new Size(150, 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, Cursor = Cursors.Hand };
            var pill = CreateStatusPill("Checking", "Warning"); pill.Location = new Point(0, 7); pill.Cursor = Cursors.Hand; card.Controls.Add(titleLabel); card.Controls.Add(pill); metricStatuses.Add(pill);
            var value = new Label { Text = initialValue, AutoSize = true, Location = new Point(12, 29), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), Cursor = Cursors.Hand }; card.Controls.Add(value); metricValues.Add(value);
            var subtext = new Label { Text = note, AutoSize = false, Location = new Point(12, 66), Size = new Size(220, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true, Cursor = Cursors.Hand }; card.Controls.Add(subtext); metricNotes.Add(subtext);
            Action layoutMetric = delegate { pill.Left = card.ClientSize.Width - pill.Width - 10; titleLabel.Width = Math.Max(70, pill.Left - titleLabel.Left - 6); subtext.Width = Math.Max(100, card.ClientSize.Width - 24); };
            card.Resize += delegate { layoutMetric(); }; pill.SizeChanged += delegate { layoutMetric(); };
            EventHandler openReport = delegate { ShowStrategicReport(index); };
            card.Click += openReport; foreach (Control child in card.Controls) child.Click += openReport;
            metricCards.Add(card);
            return card;
        }

        private void LoadHealth(bool showErrors = true)
        {
            try
            {
                var previousCloudNodes = health == null || health.Nodes == null ? new List<SuperAdminDatabaseNodeDto>() : health.Nodes.Where(node => node.Role == "Cloud Backup").ToList();
                health = LoadLocalHealth();
                health.Nodes.AddRange(previousCloudNodes);
                var nodes = health == null || health.Nodes == null ? new List<SuperAdminDatabaseNodeDto>() : health.Nodes;
                var branchNodes = nodes.Where(item => item.Role == "Branch Endpoint").ToList();
                var online = branchNodes.Count(item => item.LastHeartbeat.HasValue); var activeBranches = branchNodes.Count(item => item.IsActive);
                metricValues[0].Text = health == null ? "— ms" : health.MedianLatencyMs.ToString(CultureInfo.InvariantCulture) + " ms";
                metricStatuses[0].SetStatus(health == null ? "Needs review" : "Healthy", health == null ? "Warning" : "Healthy");
                metricValues[1].Text = health == null || health.PeakBranchLatencyMs <= 0 ? "— ms" : health.PeakBranchLatencyMs.ToString(CultureInfo.InvariantCulture) + " ms";
                metricNotes[1].Text = health == null || string.IsNullOrWhiteSpace(health.PeakBranchName) ? "No branch latency data" : health.PeakBranchLatencyMs <= 100 ? "All branches within SLA" : "Elevated at " + health.PeakBranchName;
                metricValues[2].Text = activeBranches.ToString(CultureInfo.InvariantCulture) + " / " + branchNodes.Count.ToString(CultureInfo.InvariantCulture);
                metricNotes[2].Text = online == branchNodes.Count && branchNodes.Count > 0 ? "Active branches of registered branches · all online" : (branchNodes.Count - online).ToString(CultureInfo.InvariantCulture) + " branch endpoints unreachable";
                metricStatuses[1].SetStatus(health != null && health.PeakBranchLatencyMs > 0 && health.PeakBranchLatencyMs <= 100 ? "Within SLA" : "Needs review", health != null && health.PeakBranchLatencyMs > 0 && health.PeakBranchLatencyMs <= 100 ? "Healthy" : "Warning");
                var backup = health?.Backup;
                metricValues[3].Text = backup?.CreatedAt.HasValue == true ? ToPht(backup.CreatedAt.Value).ToString("hh:mm tt", CultureInfo.InvariantCulture) : "Never";
                metricNotes[3].Text = backup?.CreatedAt.HasValue == true ? PhtDateTime(backup.CreatedAt, "dd MMM yyyy") + " · Checksum verified" : "No verified snapshot exported";
                metricStatuses[3].SetStatus(backup == null ? "No backup" : "Verified", backup == null ? "Warning" : "Healthy");
                BindNodesGrid(nodes);
                lastChecked.Text = "Last checked " + PhtDateTime(DateTime.UtcNow, "hh:mm:ss tt");
                recoveryText.Text = backup == null
                    ? "No exported JSON snapshot yet. Select Export Backup to create and verify one."
                    : "Full JSON snapshot · " + PhtDateTime(backup.CreatedAt) + " · " + (backup.SizeBytes / (1024d * 1024d)).ToString("N2", CultureInfo.InvariantCulture) + " MB · " + backup.RowCount.ToString("N0", CultureInfo.InvariantCulture) + " rows · Operator-managed 30-day retention";
                recoveryBadge.SetStatus(backup == null ? "Awaiting backup" : "Checksum verified", backup == null ? "Warning" : "Healthy");
                RequestCloudProbe();
            }
            catch (Exception exception) { lastChecked.Text = "Health check failed · " + exception.Message; if (showErrors) ShowPageError("Database health could not be loaded.", exception); }
        }

        private void BindNodesGrid(IEnumerable<SuperAdminDatabaseNodeDto> nodes)
        {
            var table = new DataTable();
            table.Columns.Add("Database / branch node", typeof(string)); table.Columns.Add("Location", typeof(string)); table.Columns.Add("Role", typeof(string)); table.Columns.Add("Response lag", typeof(string)); table.Columns.Add("Replica lag", typeof(string)); table.Columns.Add("Last heartbeat", typeof(string)); table.Columns.Add("Health", typeof(string)); table.Columns.Add("Local rows", typeof(string)); table.Columns.Add("Cloud rows", typeof(string)); table.Columns.Add("Diagnostic", typeof(string));
            foreach (var node in nodes) table.Rows.Add(node.Node, node.Region, node.Role, node.LatencyMs.HasValue ? node.LatencyMs.Value.ToString("N0", CultureInfo.InvariantCulture) + " ms" : "—", node.ReplicaLagMs.HasValue ? node.ReplicaLagMs.Value.ToString("N0", CultureInfo.InvariantCulture) + " ms" : "—", PhtDateTime(node.LastHeartbeat, "hh:mm:ss tt"), node.Health, node.LocalRows.HasValue ? node.LocalRows.Value.ToString("N0", CultureInfo.InvariantCulture) : "Unavailable", node.CloudRows.HasValue ? node.CloudRows.Value.ToString("N0", CultureInfo.InvariantCulture) : "Unavailable", node.Diagnostic ?? string.Empty);
            nodesGrid.DataSource = table;
            if (nodesGrid.Columns.Contains("Response lag")) nodesGrid.Columns["Response lag"].FillWeight = 78;
            if (nodesGrid.Columns.Contains("Replica lag")) nodesGrid.Columns["Replica lag"].FillWeight = 78;
            if (nodesGrid.Columns.Contains("Last heartbeat")) nodesGrid.Columns["Last heartbeat"].FillWeight = 105;
            if (nodesGrid.Columns.Contains("Diagnostic")) nodesGrid.Columns["Diagnostic"].Visible = false;
            foreach (DataGridViewRow row in nodesGrid.Rows)
                if (row.Cells["Diagnostic"].Value != null) row.Cells["Health"].ToolTipText = Convert.ToString(row.Cells["Diagnostic"].Value);
        }

        private async void RequestCloudProbe(bool force = false)
        {
            var now = DateTime.UtcNow;
            if (cloudProbeInProgress || (!force && now - lastCloudProbeUtc < TimeSpan.FromSeconds(15))) return;
            cloudProbeInProgress = true;
            lastCloudProbeUtc = now;
            if (!hasCloudProbeResult)
            {
                metricStatuses[2].SetStatus("Checking cloud", "Warning");
                metricNotes[2].Text = "Checking remote cloud SQL targets...";
                nodeCount.SetStatus("Checking cloud", "Warning");
            }
            try
            {
                var probes = await cloudSync.ProbeCloudTargetsAsync(CompanyId, StaffUserId, cloudProbeLifetime.Token);
                if (IsDisposed || health == null) return;
                health.Nodes.RemoveAll(node => node.Role == "Cloud Backup");
                foreach (var probe in probes)
                {
                    health.Nodes.Add(new SuperAdminDatabaseNodeDto
                    {
                        Node = probe.Target,
                        Region = "Remote cloud",
                        Role = "Cloud Backup",
                        LastHeartbeat = probe.LastChecked,
                        Health = probe.Health,
                        LatencyMs = probe.LatencyMs,
                        IsActive = probe.IsReachable,
                        LocalRows = probe.LocalRows,
                        CloudRows = probe.CloudRows,
                        Diagnostic = probe.Diagnostic
                    });
                }
                BindNodesGrid(health.Nodes);
                var branchNodes = health.Nodes.Where(node => node.Role == "Branch Endpoint").ToList();
                var reachableCloud = probes.Count(probe => probe.IsReachable);
                hasCloudProbeResult = true;
                var cloudStatus = reachableCloud.ToString(CultureInfo.InvariantCulture) + " / 4 Cloud Connected";
                var errors = probes.Where(probe => !probe.IsReachable).Select(probe => probe.Target + ": " + (string.IsNullOrWhiteSpace(probe.Diagnostic) ? probe.Health : probe.Diagnostic)).ToArray();
                var tooltip = errors.Length == 0 && probes.Count == 4 ? "All four configured cloud database pairs are connected." : string.Join(Environment.NewLine, errors.Length == 0 ? new[] { "Expected four cloud pairs; API returned " + probes.Count.ToString(CultureInfo.InvariantCulture) + "." } : errors);
                nodeCount.SetStatus(cloudStatus, reachableCloud == 4 && probes.Count == 4 ? "Healthy" : "Warning");
                metricStatuses[2].SetStatus(cloudStatus, reachableCloud == 4 && probes.Count == 4 ? "Healthy" : "Warning");
                metricNotes[2].Text = reachableCloud == 4 && probes.Count == 4 ? "All four cloud database pairs connected" : string.Join(" · ", errors);
                cloudStatusToolTip.SetToolTip(nodeCount, tooltip);
                cloudStatusToolTip.SetToolTip(metricStatuses[2], tooltip);
                cloudStatusToolTip.SetToolTip(metricNotes[2], tooltip);
                lastChecked.Text = cloudStatus + " · " + PhtDateTime(DateTime.UtcNow, "hh:mm:ss tt");
            }
            catch (TaskCanceledException exception)
            {
                if (!cloudProbeLifetime.IsCancellationRequested) SetCloudProbeFailure("Cloud check timed out — retrying in background", exception.Message);
            }
            catch (WebException exception)
            {
                SetCloudProbeFailure("Local API unavailable — retrying in background", exception.Message);
            }
            catch (HttpRequestException exception)
            {
                SetCloudProbeFailure("Cloud check unavailable — retrying in background", exception.Message);
            }
            catch (Exception exception)
            {
                SetCloudProbeFailure("Cloud check failed — retrying in background", exception.Message);
            }
            finally { cloudProbeInProgress = false; }
        }

        private void SetCloudProbeFailure(string message, string diagnostic)
        {
            if (IsDisposed) return;
            hasCloudProbeResult = true;
            if (health != null && health.Nodes != null)
            {
                foreach (var node in health.Nodes.Where(item => item.Role == "Cloud Backup"))
                {
                    node.Health = "Offline / Timeout";
                    node.IsActive = false;
                    node.CloudRows = null;
                    node.LastHeartbeat = null;
                    node.Diagnostic = diagnostic;
                }
                BindNodesGrid(health.Nodes);
            }
            nodeCount.SetStatus("Retrying cloud", "Warning");
            metricStatuses[2].SetStatus("Retrying cloud", "Warning");
            metricNotes[2].Text = message;
            cloudStatusToolTip.SetToolTip(nodeCount, diagnostic);
            cloudStatusToolTip.SetToolTip(metricStatuses[2], diagnostic);
            cloudStatusToolTip.SetToolTip(metricNotes[2], diagnostic);
            lastChecked.Text = message;
        }

        private SuperAdminHealthDto LoadLocalHealth()
        {
            var nodesTable = repository.GetSuperAdminDatabaseNodeHealth();
            var latencies = nodesTable.Rows.Cast<DataRow>().Where(row => !row.IsNull("LatencyMs")).Select(row => Convert.ToInt32(row["LatencyMs"])).OrderBy(value => value).ToArray();
            var nodes = nodesTable.Rows.Cast<DataRow>().Select(row => new SuperAdminDatabaseNodeDto
            {
                Node = Convert.ToString(row["Node"]),
                Region = Convert.ToString(row["Region"]),
                Role = Convert.ToString(row["Role"]),
                IsActive = row.Table.Columns.Contains("IsActive") && !row.IsNull("IsActive") && Convert.ToBoolean(row["IsActive"]),
                ReplicaLagMs = row.IsNull("ReplicaLagMs") ? (int?)null : Convert.ToInt32(row["ReplicaLagMs"]),
                LastHeartbeat = row.IsNull("LastHeartbeat") ? (DateTime?)null : Convert.ToDateTime(row["LastHeartbeat"], CultureInfo.InvariantCulture),
                Health = Convert.ToString(row["Health"]),
                LatencyMs = row.IsNull("LatencyMs") ? (int?)null : Convert.ToInt32(row["LatencyMs"])
            }).ToList();
            var files = repository.GetSuperAdminLocalDatabaseHealth().Rows.Cast<DataRow>().Select(row => new SuperAdminDatabaseFileDto { DatabaseName = Convert.ToString(row["DatabaseName"]), DatabaseFile = Convert.ToString(row["DatabaseFile"]), SizeMb = Convert.ToDecimal(row["SizeMb"]) }).ToList();
            var counts = repository.GetSuperAdminTableRowCounts().Rows.Cast<DataRow>().Select(row => new SuperAdminTableCountDto { TableName = Convert.ToString(row["TableName"]), RowCount = Convert.ToInt64(row["RowCount"]) }).ToList();
            var backupRows = repository.GetSuperAdminLatestBackup();
            SuperAdminBackupRecordDto backup = null;
            if (backupRows.Rows.Count > 0)
            {
                var audit = backupRows.Rows[0];
                var values = (Convert.ToString(audit["Details"]) ?? string.Empty).Split(';').Select(part => part.Split(new[] { '=' }, 2)).Where(part => part.Length == 2).ToDictionary(part => part[0].Trim(), part => part[1].Trim(), StringComparer.OrdinalIgnoreCase);
                long size; long rows;
                if (values.ContainsKey("File") && values.ContainsKey("SHA256") && values.ContainsKey("SizeBytes") && values.ContainsKey("Rows") && long.TryParse(values["SizeBytes"], NumberStyles.None, CultureInfo.InvariantCulture, out size) && long.TryParse(values["Rows"], NumberStyles.None, CultureInfo.InvariantCulture, out rows))
                    backup = new SuperAdminBackupRecordDto { FileName = values["File"], Sha256 = values["SHA256"], SizeBytes = size, RowCount = rows, CreatedAt = audit.IsNull("CreatedAt") ? (DateTime?)null : Convert.ToDateTime(audit["CreatedAt"], CultureInfo.InvariantCulture) };
            }
            return new SuperAdminHealthDto
            {
                Overview = new SuperAdminOverviewDto(),
                Nodes = nodes,
                Files = files,
                TableCounts = counts,
                MedianLatencyMs = Percentile(latencies, 0.5),
                P95LatencyMs = Percentile(latencies, 0.95),
                PeakBranchName = nodes.Where(node => node.Role == "Branch Endpoint" && node.LatencyMs.HasValue).OrderByDescending(node => node.LatencyMs.Value).Select(node => node.Node).FirstOrDefault(),
                PeakBranchLatencyMs = nodes.Where(node => node.Role == "Branch Endpoint" && node.LatencyMs.HasValue).Select(node => node.LatencyMs.Value).DefaultIfEmpty(0).Max(),
                DatabaseSizeMb = (long)files.Sum(file => file.SizeMb),
                Backup = backup
            };
        }

        private static int Percentile(int[] sortedValues, double percentile)
        {
            if (sortedValues.Length == 0) return 0;
            var index = Math.Max(0, Math.Min(sortedValues.Length - 1, (int)Math.Ceiling(sortedValues.Length * percentile) - 1));
            return sortedValues[index];
        }

        private void ExportBackup()
        {
            using (var dialog = new SaveFileDialog { Filter = "JSON database snapshot (*.json)|*.json", FileName = "PrintCraft-Snapshot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json", Title = "Export database snapshot", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    long rowCount;
                    var snapshot = repository.ExportSuperAdminDatabaseSnapshot(out rowCount);
                    if (snapshot == null || snapshot.Length == 0) throw new InvalidOperationException("The local database returned an empty snapshot.");
                    var checksum = Sha256(snapshot);
                    File.WriteAllBytes(dialog.FileName, snapshot);
                    var writtenChecksum = Sha256(File.ReadAllBytes(dialog.FileName));
                    if (!string.Equals(checksum, writtenChecksum, StringComparison.OrdinalIgnoreCase)) throw new IOException("The saved snapshot checksum does not match the downloaded content.");
                    repository.RecordSuperAdminBackup(Path.GetFileName(dialog.FileName), snapshot.LongLength, rowCount, checksum, Username);
                    LoadHealth();
                    MessageBox.Show(this, "The JSON database snapshot was exported and verified. " + rowCount.ToString("N0", CultureInfo.InvariantCulture) + " rows · " + (snapshot.LongLength / (1024d * 1024d)).ToString("N2", CultureInfo.InvariantCulture) + " MB.", "Backup exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception exception) { ShowPageError("The database snapshot could not be exported.", exception); }
            }
        }

        private void Sync()
        {
            if (MessageBox.Show(this, "Push local data from all four database pairs to their configured cloud databases? Existing cloud-only rows will be preserved.", "Confirm cloud synchronization", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var rowsProcessed = cloudSync.SyncFromLocal(Username, CompanyId, StaffUserId);
                MessageBox.Show(this, "Cloud push completed. Rows processed: " + rowsProcessed.ToString("N0", CultureInfo.InvariantCulture), "Cloud synchronization", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowPageError("Cloud push did not complete.", exception); }
            finally { LoadHealth(false); RequestCloudProbe(true); }
        }

        private void Pull()
        {
            if (MessageBox.Show(this, "Pull rows from all four cloud databases into local databases? This only inserts or updates rows; it never deletes local rows, even if a cloud database is empty.", "Confirm cloud restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                var rowsProcessed = cloudSync.PullFromCloud(CompanyId, StaffUserId);
                MessageBox.Show(this, "Cloud pull completed. Rows processed: " + rowsProcessed.ToString("N0", CultureInfo.InvariantCulture), "Cloud restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowPageError("Cloud pull did not complete.", exception); }
            finally { LoadHealth(false); RequestCloudProbe(true); }
        }

        private void ShowStrategicReport(int index)
        {
            var titles = new[] { "Median Latency & Query Performance", "Regional Branch Latency & Bottleneck Analysis", "Branch Database Topology & Multi-Tenant Isolation", "Disaster Recovery, Backup Integrity & RPO/RTO" };
            var descriptions = new[]
            {
                "Median measured SQL query and endpoint probe response across the local database, cloud targets, and registered branch endpoints.",
                "The maximum live response time measured for registered branch endpoints, including heartbeat and replication-lag context.",
                "A reachability view of active branch endpoints within the shared tenant database, alongside configured primary and cloud SQL nodes.",
                "The most recent JSON snapshot recorded after its saved file passed a local SHA-256 verification."
            };
            var nodes = health == null || health.Nodes == null ? new List<SuperAdminDatabaseNodeDto>() : health.Nodes;
            var branchNodes = nodes.Where(node => node.Role == "Branch Endpoint").ToList();
            var reachable = branchNodes.Count(node => node.LastHeartbeat.HasValue);
            var delayed = branchNodes.Count(node => node.Health != "Healthy");
            var highest = branchNodes.Where(node => node.LatencyMs.HasValue).OrderByDescending(node => node.LatencyMs).FirstOrDefault();
            var backup = health == null ? null : health.Backup;
            var analysis = index == 0
                ? (health != null && health.MedianLatencyMs <= 100 ? "Median response is within the 100 ms target. Continue monitoring the measured SQL path." : "Median response is above the 100 ms target or no node samples are available. Review database load and query plans before increasing infrastructure capacity.")
                : index == 1
                    ? (highest == null ? "No branch endpoint samples are available. Run Sync Now to probe every registered branch." : highest.Node + " has the highest measured branch latency at " + (highest.LatencyMs ?? 0).ToString(CultureInfo.InvariantCulture) + " ms. " + ((highest.LatencyMs ?? 0) > 100 ? "Prioritize its network and SQL workload for investigation." : "Branch response remains within the 100 ms target."))
                    : index == 2
                        ? (branchNodes.Count == 0 ? "No active branch endpoints were returned from the tenant database. Verify branch registration and connectivity." : reachable + " of " + branchNodes.Count + " active branch endpoints responded. " + (reachable == branchNodes.Count && delayed == 0 ? "All registered branches are reachable and within the replication threshold." : (branchNodes.Count - reachable) + " endpoints are unreachable and " + delayed + " have delayed replication; investigate before the next recovery point."))
                        : (backup == null ? "No verified snapshot record exists. Export a JSON snapshot and retain the saved file according to the recovery policy." : "Latest verified snapshot: " + backup.FileName + " · " + (backup.SizeBytes / (1024d * 1024d)).ToString("N2", CultureInfo.InvariantCulture) + " MB · " + backup.RowCount.ToString("N0", CultureInfo.InvariantCulture) + " rows · SHA-256 " + backup.Sha256 + ". Keep the exported file in an approved backup location.");

            using (var dialog = new Form { ClientSize = new Size(780, 500), MinimumSize = new Size(680, 420), MaximumSize = new Size(780, 500), StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Dpi, MaximizeBox = false })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12), BackColor = Canvas, AutoScroll = true };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
                var header = new Panel { Dock = DockStyle.Fill, BackColor = Navy };
                header.Controls.Add(new Label { Text = titles[index], AutoSize = false, Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0) });
                var description = new Label { Text = descriptions[index], Dock = DockStyle.Fill, BackColor = Color.White, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F), Padding = new Padding(12, 9, 12, 4) };
                var analysisCard = Surface(); analysisCard.Dock = DockStyle.Fill; analysisCard.Padding = new Padding(12); analysisCard.Margin = new Padding(0, 4, 0, 6);
                analysisCard.Controls.Add(new Label { Text = "STRATEGIC ANALYSIS & RECOMMENDATION", AutoSize = true, Location = new Point(10, 8), ForeColor = Orange, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
                analysisCard.Controls.Add(new Label { Text = analysis, AutoSize = false, Dock = DockStyle.Bottom, Height = 40, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F), Padding = new Padding(0, 0, 0, 2) });
                var table = CreateGrid(); table.AutoGenerateColumns = false;
                table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "DATABASE / BRANCH NODE", DataPropertyName = "Node", FillWeight = 120 });
                table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "LOCATION", DataPropertyName = "Location", FillWeight = 85 });
                table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ROLE", DataPropertyName = "Role", FillWeight = 82 });
                table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "RESPONSE LAG", DataPropertyName = "Latency", FillWeight = 75 });
                table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "REPLICA LAG", DataPropertyName = "ReplicaLag", FillWeight = 75 });
                table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "LAST HEARTBEAT (PHT)", DataPropertyName = "Heartbeat", FillWeight = 105 });
                table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Health", HeaderText = "HEALTH", DataPropertyName = "Health", FillWeight = 70 });
                ConfigureGovernanceGrid(table, "Health");
                var details = new DataTable(); details.Columns.Add("Node", typeof(string)); details.Columns.Add("Location", typeof(string)); details.Columns.Add("Role", typeof(string)); details.Columns.Add("Latency", typeof(string)); details.Columns.Add("ReplicaLag", typeof(string)); details.Columns.Add("Heartbeat", typeof(string)); details.Columns.Add("Health", typeof(string));
                foreach (var node in nodes) details.Rows.Add(node.Node, node.Region, node.Role, node.LatencyMs.HasValue ? node.LatencyMs.Value.ToString(CultureInfo.InvariantCulture) + " ms" : "—", node.ReplicaLagMs.HasValue ? node.ReplicaLagMs.Value.ToString(CultureInfo.InvariantCulture) + " ms" : "—", PhtDateTime(node.LastHeartbeat, "dd MMM hh:mm:ss tt"), node.Health);
                if (backup != null) details.Rows.Add(backup.FileName, "Local export", "JSON snapshot", "—", (backup.SizeBytes / (1024d * 1024d)).ToString("N2", CultureInfo.InvariantCulture) + " MB", PhtDateTime(backup.CreatedAt, "dd MMM hh:mm:ss tt"), "Healthy");
                table.DataSource = details;
                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
                footer.Controls.Add(new Label { Text = "Health p50 " + (health == null ? "—" : health.MedianLatencyMs.ToString(CultureInfo.InvariantCulture) + " ms") + " · p95 " + (health == null ? "—" : health.P95LatencyMs.ToString(CultureInfo.InvariantCulture) + " ms"), AutoSize = true, Location = new Point(0, 9), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
                var close = ActionButton("Close", false); close.Size = new Size(72, 30); close.Location = new Point(0, 2); close.Anchor = AnchorStyles.Top | AnchorStyles.Right; close.Click += delegate { dialog.Close(); }; footer.Controls.Add(close); footer.Resize += delegate { close.Left = footer.ClientSize.Width - close.Width; };
                layout.Controls.Add(header, 0, 0); layout.Controls.Add(description, 0, 1); layout.Controls.Add(analysisCard, 0, 2); layout.Controls.Add(table, 0, 3); layout.Controls.Add(footer, 0, 4); dialog.Controls.Add(layout); ConfigureBorderlessModal(dialog, close); dialog.ShowDialog(this);
            }
        }

        private static string Sha256(byte[] content)
        {
            using (var algorithm = SHA256.Create()) return BitConverter.ToString(algorithm.ComputeHash(content)).Replace("-", string.Empty);
        }
    }
}
