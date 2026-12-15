using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml.Linq;

namespace PrintCraftCrm.Forms.Production
{
    public abstract class ProductionFormBase : Form
    {
        protected static readonly Color Navy = Color.FromArgb(15, 23, 42);
        protected static readonly Color Blue = Color.FromArgb(30, 41, 59);
        protected static readonly Color Orange = Color.FromArgb(249, 115, 22);
        protected static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        protected static readonly Color Border = Color.FromArgb(226, 232, 240);
        protected static readonly Color Muted = Color.FromArgb(100, 116, 139);
        protected static readonly Color GridSelection = Color.FromArgb(248, 250, 252);
        protected static readonly Color GridDivider = Color.FromArgb(226, 232, 240);
        protected readonly DataRow User;
        protected readonly LoginForm LoginForm;
        protected readonly int CompanyId;
        protected readonly int StaffUserId;
        protected readonly string Username;
        protected readonly string StaffName;
        protected readonly Panel PageHost;
        private readonly List<Button> navigationButtons = new List<Button>();
        private Button activeNavigation;
        private System.Windows.Forms.Timer autoRefreshTimer;
        private bool autoRefreshInProgress;
        private bool autoRefreshErrorDisplayed;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        protected ProductionFormBase(DataRow user, LoginForm loginForm, string currentPage)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            User = user;
            LoginForm = loginForm;
            CompanyId = ReadInt(user, "CompanyId", 1);
            StaffUserId = ReadInt(user, "StaffUserId", 0);
            Username = ReadText(user, "Username");
            StaffName = ReadText(user, "FullName");
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Production";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            PageHost = BuildShell(currentPage);
        }

        protected abstract void BuildPage();

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            PrintCraftCrm.UI.SaaSThemeHelper.ApplyUnifiedGridStyles(this);
        }

        private Panel BuildShell(string currentPage)
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = Padding.Empty };
            var sidebarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            var brand = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            brand.Controls.Add(new PrintCraftCrm.UI.BrandLogoMark { Location = new Point(16, 20), Size = new Size(40, 40) });
            brand.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(140, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            brand.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(140, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            var workspace = new Label { Text = "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            AddNavButton(nav, "Dashboard", currentPage);
            AddNavButton(nav, "Job Queue & Tickets", currentPage);
            AddNavButton(nav, "Equipment & File Holds", currentPage);
            AddNavButton(nav, "Customer Notifications", currentPage);
            nav.Resize += delegate { foreach (Control control in nav.Controls) control.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            var footer = new Label { Text = "PRINTCRAFT / PRODUCTION\nProduction workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            sidebarLayout.Controls.Add(brand, 0, 0); sidebarLayout.Controls.Add(workspace, 0, 1); sidebarLayout.Controls.Add(nav, 0, 2); sidebarLayout.Controls.Add(footer, 0, 3); sidebar.Controls.Add(sidebarLayout);

            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var top = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            var displayName = string.IsNullOrWhiteSpace(StaffName) || string.Equals(StaffName.Trim(), "Production Staff", StringComparison.OrdinalIgnoreCase) || string.Equals(StaffName.Trim(), "Production", StringComparison.OrdinalIgnoreCase) ? (string.IsNullOrWhiteSpace(Username) ? "Staff" : Username) : StaffName;
            var operatorName = Regex.Replace(displayName, @"\s+", " ").Trim() + " · Production";
            var badge = new PrintCraftCrm.UI.RoundedPanel { Size = new Size(258, 34), Radius = 18, BackColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 15) };
            badge.Controls.Add(new Label { Text = operatorName, Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, BackColor = Color.Transparent });
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Padding = Padding.Empty };
            signOut.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225); signOut.FlatAppearance.BorderSize = 1; signOut.Click += delegate { SignOut(); };
            var dateLabel = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy", CultureInfo.CurrentCulture).ToUpperInvariant() + "  |  PrintCraft - Main Branch", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            top.Controls.Add(badge); top.Controls.Add(signOut); top.Controls.Add(dateLabel);
            top.Resize += delegate { signOut.Left = top.ClientSize.Width - signOut.Width - 20; badge.Left = signOut.Left - badge.Width - 10; dateLabel.Left = Math.Max(20, badge.Left - dateLabel.Width - 24); };
            var host = new Panel { Name = "pageHostPanel", Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            right.Controls.Add(top, 0, 0); right.Controls.Add(host, 0, 1); root.Controls.Add(sidebar, 0, 0); root.Controls.Add(right, 1, 0); Controls.Add(root);
            return host;
        }

        private void AddNavButton(Control parent, string page, string currentPage)
        {
            var button = new Button { Text = page, Tag = page, Width = 196, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0;
            button.Paint += delegate(object sender, PaintEventArgs e)
            {
                var target = (Button)sender; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(2, 2, target.Width - 5, target.Height - 5);
                using (var path = PrintCraftCrm.UI.SaaSThemeHelper.RoundedPath(rect, 9))
                using (var brush = new SolidBrush(target == activeNavigation ? Blue : Navy)) e.Graphics.FillPath(brush, path);
                if (target == activeNavigation) using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
                TextRenderer.DrawText(e.Graphics, target.Text, target.Font, new Rectangle(14, 0, target.Width - 22, target.Height), target.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            button.Click += delegate { OpenPage(page); };
            parent.Controls.Add(button); navigationButtons.Add(button);
            if (page == currentPage) { activeNavigation = button; button.Invalidate(); }
        }

        private void OpenPage(string page)
        {
            if (activeNavigation != null) activeNavigation.Invalidate();
            activeNavigation = navigationButtons.FirstOrDefault(b => Convert.ToString(b.Tag) == page);
            if (activeNavigation != null) activeNavigation.Invalidate();
            Form target = null;
            if (page == "Dashboard") target = new ProductionDashboardForm(User, LoginForm);
            else if (page == "Job Queue & Tickets") target = new ProductionTicketsForm(User, LoginForm);
            else if (page == "Equipment & File Holds") target = new ProductionEquipmentForm(User, LoginForm);
            else if (page == "Customer Notifications") target = new ProductionNotificationsForm(User, LoginForm);
            if (target == null) return;
            target.Show(); target.WindowState = FormWindowState.Maximized; target.BringToFront(); target.Activate(); Hide();
        }

        protected void SignOut()
        {
            var forms = Application.OpenForms.Cast<Form>().Where(f => f != null && f != LoginForm && f.GetType().Namespace != null && f.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.Production", StringComparison.Ordinal)).ToArray();
            foreach (var form in forms) if (!form.IsDisposed) form.Close();
            if (LoginForm != null && !LoginForm.IsDisposed) { if (LoginForm.WindowState == FormWindowState.Minimized) LoginForm.WindowState = FormWindowState.Normal; LoginForm.Show(); LoginForm.BringToFront(); LoginForm.Activate(); }
        }

        protected T ApiGet<T>(string path) { return Request<T>("GET", path, null); }
        protected T ApiPost<T>(string path, object payload) { return Request<T>("POST", path, payload); }
        protected T ApiPut<T>(string path, object payload) { return Request<T>("PUT", path, payload); }

        private T Request<T>(string method, string path, object payload)
        {
            var baseUri = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, path.TrimStart('/')));
            request.Method = method; request.Accept = "application/json"; request.ContentType = "application/json; charset=utf-8"; request.Headers["X-Company-Id"] = CompanyId.ToString(CultureInfo.InvariantCulture); request.Timeout = 20000; request.ReadWriteTimeout = 20000;
            if (payload != null)
            {
                var body = Json.Serialize(payload); var bytes = Encoding.UTF8.GetBytes(body); request.ContentLength = bytes.Length;
                using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream())) return Json.Deserialize<T>(reader.ReadToEnd());
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null) throw;
                using (response)
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    var body = reader.ReadToEnd();
                    try { var error = Json.Deserialize<ApiError>(body); throw new InvalidOperationException(error == null || string.IsNullOrWhiteSpace(error.Error) ? "Production API request failed (" + (int)response.StatusCode + ")." : error.Error, exception); }
                    catch (InvalidOperationException) { throw; }
                    catch { throw new InvalidOperationException("Production API request failed (" + (int)response.StatusCode + "). " + body, exception); }
                }
            }
        }

        protected Panel PageHeading(string breadcrumb, string title, Control action)
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = breadcrumb, AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 20), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            if (action != null) { action.Anchor = AnchorStyles.Top | AnchorStyles.Right; action.Location = new Point(heading.ClientSize.Width - action.Width, 8); heading.Controls.Add(action); heading.Resize += delegate { if (!action.IsDisposed) action.Left = heading.ClientSize.Width - action.Width; }; }
            return heading;
        }

        protected PrintCraftCrm.UI.RoundedPanel Card(string title, out Panel body)
        {
            var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 0), BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(16, 0, 16, 14) };
            layout.Controls.Add(header, 0, 0); layout.Controls.Add(body, 0, 1); card.Controls.Add(layout); return card;
        }

        protected DataGridView CreateGrid(int height)
        {
            var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = height }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = GridDivider, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas; grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted; grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas; grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted; grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold); grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85); grid.DefaultCellStyle.SelectionBackColor = GridSelection; grid.DefaultCellStyle.SelectionForeColor = Navy; grid.DefaultCellStyle.Padding = new Padding(7, 0, 4, 0); grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True; grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252); return grid;
        }

        protected static DataGridViewTextBoxColumn TextColumn(string name, string property, string header, float weight, int minimum)
        { return new DataGridViewTextBoxColumn { Name = name, DataPropertyName = property, HeaderText = header, FillWeight = weight, MinimumWidth = minimum, SortMode = DataGridViewColumnSortMode.NotSortable }; }

        protected static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Blue, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : Border; button.FlatAppearance.BorderSize = 1; button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(234, 88, 12) : Canvas; return button;
        }

        protected static void SetPlaceholder(TextBox box, string text) { PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(box, text); }

        protected void StartAutoRefresh(Func<Task> refreshAction, string failureMessage)
        {
            if (refreshAction == null) throw new ArgumentNullException("refreshAction");
            if (autoRefreshTimer != null) throw new InvalidOperationException("Automatic refresh is already running for this form.");
            autoRefreshTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            autoRefreshTimer.Tick += async delegate
            {
                if (autoRefreshInProgress || !Visible || IsDisposed) return;
                autoRefreshInProgress = true;
                try
                {
                    await refreshAction();
                    autoRefreshErrorDisplayed = false;
                }
                catch (Exception exception)
                {
                    if (!autoRefreshErrorDisplayed && !IsDisposed && Visible)
                    {
                        ShowError(this, failureMessage, exception);
                        autoRefreshErrorDisplayed = true;
                    }
                }
                finally
                {
                    autoRefreshInProgress = false;
                }
            };
            FormClosed += delegate
            {
                autoRefreshTimer.Stop();
                autoRefreshTimer.Dispose();
                autoRefreshTimer = null;
            };
            autoRefreshTimer.Start();
        }

        protected static void BindGridPreservingState(DataGridView grid, DataTable updated, string keyColumn)
        {
            if (grid == null || grid.IsDisposed || updated == null) return;
            var current = grid.DataSource as DataTable;
            if (current == null || !HasSameSchema(current, updated))
            {
                grid.DataSource = updated;
                return;
            }

            object selectedKey = null;
            if (grid.SelectedRows.Count > 0)
            {
                var selected = grid.SelectedRows[0].DataBoundItem as DataRowView;
                if (selected != null && selected.Row.Table.Columns.Contains(keyColumn)) selectedKey = selected[keyColumn];
            }
            var firstVisible = grid.Rows.GetFirstRow(DataGridViewElementStates.Displayed);
            grid.SuspendLayout();
            current.BeginLoadData();
            try
            {
                current.Clear();
                foreach (DataRow row in updated.Rows) current.ImportRow(row);
            }
            finally
            {
                try { current.EndLoadData(); }
                finally { grid.ResumeLayout(); }
            }
            if (firstVisible >= 0 && firstVisible < grid.Rows.Count && grid.Rows[firstVisible].Visible)
                grid.FirstDisplayedScrollingRowIndex = firstVisible;
            if (selectedKey != null)
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    var item = row.DataBoundItem as DataRowView;
                    if (item == null || !item.Row.Table.Columns.Contains(keyColumn) || !Equals(item[keyColumn], selectedKey)) continue;
                    row.Selected = true;
                    break;
                }
            }
        }

        protected static bool EquipmentListsEqual(IList<ProductionEquipmentDto> first, IList<ProductionEquipmentDto> second)
        {
            if (ReferenceEquals(first, second)) return true;
            if (first == null || second == null || first.Count != second.Count) return false;
            for (var index = 0; index < first.Count; index++)
            {
                var left = first[index];
                var right = second[index];
                if (left.EquipmentId != right.EquipmentId || left.MachineName != right.MachineName || left.MachineType != right.MachineType || left.Status != right.Status || left.DowntimeReason != right.DowntimeReason || left.ActiveJobs != right.ActiveJobs) return false;
            }
            return true;
        }

        protected static void UpdateEquipmentWorkload(IEnumerable<ProductionEquipmentDto> machines, IEnumerable<ProductionTicketDto> currentTickets)
        {
            var activeTickets = (currentTickets ?? Enumerable.Empty<ProductionTicketDto>())
                .Where(ticket => string.Equals(ticket.ProductionStatus, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(ticket.ProductionStatus, "Printing", StringComparison.OrdinalIgnoreCase))
                .ToList();
            foreach (var machine in machines ?? Enumerable.Empty<ProductionEquipmentDto>())
                machine.ActiveJobs = activeTickets.Count(ticket => string.Equals(ticket.EquipmentName, machine.MachineName, StringComparison.OrdinalIgnoreCase));
        }

        protected static string EquipmentDisplayStatus(ProductionEquipmentDto machine)
        {
            if (string.Equals(machine.Status, "Maintenance", StringComparison.OrdinalIgnoreCase)) return "Maintenance";
            if (!string.Equals(machine.Status, "Operational", StringComparison.OrdinalIgnoreCase)) return string.IsNullOrWhiteSpace(machine.Status) ? "Unknown" : machine.Status;
            if (machine.ActiveJobs >= 8) return "At Capacity";
            return machine.ActiveJobs > 0 ? "Busy" : "Operational";
        }

        protected bool ShowMachineAnalytics(ProductionEquipmentDto selectedMachine, IList<ProductionTicketDto> currentTickets, Action<string, string> saveStatus, Func<Task<Tuple<List<ProductionTicketDto>, List<ProductionEquipmentDto>>>> refreshSnapshot)
        {
            if (selectedMachine == null) throw new ArgumentNullException("selectedMachine");
            using (var dialog = new Form { Text = "Machine Utilization & Print Analysis", ClientSize = new Size(740, 520), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Padding = new Padding(20), Margin = Padding.Empty };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 98F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 148F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));

                var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
                header.Controls.Add(new Label { Text = "Machine Utilization & Print Analysis", Location = new Point(0, 0), AutoSize = true, ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
                header.Controls.Add(new Label { Text = "Live machine workload, job history, and status", Location = new Point(0, 34), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 9.5F) });

                var overview = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(14), Margin = new Padding(0, 0, 0, 8) };
                var machineName = new Label { Location = new Point(12, 8), Size = new Size(300, 24), AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
                var model = new Label { Location = new Point(12, 36), Size = new Size(330, 18), AutoEllipsis = true, ForeColor = Muted, Font = new Font("Segoe UI", 9F) };
                var machineStatus = new PrintCraftCrm.UI.StatusPill(string.Empty, Color.FromArgb(220, 252, 231), Color.FromArgb(22, 163, 74)) { Location = new Point(0, 8), Size = new Size(104, 24), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
                var loadLabel = new Label { Location = new Point(12, 64), Size = new Size(194, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
                var loadTrack = new Panel { BackColor = Border, Location = new Point(218, 68), Size = new Size(462, 10), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
                var loadBar = new Panel { BackColor = Orange, Dock = DockStyle.Left };
                loadTrack.Controls.Add(loadBar);
                overview.Controls.Add(machineName); overview.Controls.Add(model); overview.Controls.Add(machineStatus); overview.Controls.Add(loadLabel); overview.Controls.Add(loadTrack);
                overview.Resize += delegate { machineStatus.Left = overview.ClientSize.Width - machineStatus.Width - 12; loadTrack.Width = Math.Max(40, overview.ClientSize.Width - loadTrack.Left - 16); };

                var jobsCard = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 10, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(10) };
                var jobsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                jobsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F)); jobsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                jobsLayout.Controls.Add(new Label { Text = "LIVE ACTIVE JOBS", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                var jobsGrid = CreateGrid(38);
                jobsGrid.Columns.Add(TextColumn("Ticket", "Ticket", "TICKET #", 80, 72));
                jobsGrid.Columns.Add(TextColumn("Client", "Client", "CLIENT", 110, 82));
                jobsGrid.Columns.Add(TextColumn("Specs", "Specs", "SPECS", 160, 110));
                jobsGrid.Columns.Add(TextColumn("Quantity", "Quantity", "QTY", 48, 42));
                jobsGrid.Columns.Add(TextColumn("Due", "Due", "DUE TIME", 80, 70));
                jobsLayout.Controls.Add(jobsGrid, 0, 1); jobsCard.Controls.Add(jobsLayout);

                var analysis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(12), Margin = new Padding(0, 0, 0, 8) };
                analysis.Controls.Add(new Label { Text = "MACHINE PERFORMANCE & USAGE", Location = new Point(12, 8), AutoSize = true, ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
                var completedToday = new Label { Location = new Point(12, 38), Size = new Size(190, 22), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
                var completedWeek = new Label { Location = new Point(208, 38), Size = new Size(190, 22), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
                var materialLabel = new Label { Location = new Point(12, 64), Size = new Size(350, 28), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true };
                var maintenanceLabel = new Label { Text = "MAINTENANCE NOTES", Location = new Point(12, 98), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
                var maintenanceNotes = new TextBox { Location = new Point(160, 94), Size = new Size(530, 34), MaxLength = 250, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
                SetPlaceholder(maintenanceNotes, "Add a maintenance note when setting the machine to Maintenance...");
                analysis.Controls.Add(completedToday); analysis.Controls.Add(completedWeek); analysis.Controls.Add(materialLabel); analysis.Controls.Add(maintenanceLabel); analysis.Controls.Add(maintenanceNotes);
                analysis.Resize += delegate { maintenanceNotes.Width = Math.Max(100, analysis.ClientSize.Width - maintenanceNotes.Left - 12); };

                var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
                var statusChoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 8, 8, 0) };
                statusChoice.Items.AddRange(new object[] { "Operational", "Maintenance" });
                var statusHelp = new Label { Text = selectedMachine.CanUpdateStatus ? string.Empty : "Only branch-assigned machines can be updated.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
                var save = ActionButton("Save status", true); save.Dock = DockStyle.Fill; save.Margin = new Padding(0, 5, 8, 0);
                var close = ActionButton("Close", false); close.Dock = DockStyle.Fill; close.Margin = new Padding(0, 5, 0, 0); close.DialogResult = DialogResult.Cancel;
                footer.Controls.Add(statusChoice, 0, 0); footer.Controls.Add(statusHelp, 1, 0); footer.Controls.Add(save, 2, 0); footer.Controls.Add(close, 3, 0);
                layout.Controls.Add(header, 0, 0); layout.Controls.Add(overview, 0, 1); layout.Controls.Add(jobsCard, 0, 2); layout.Controls.Add(analysis, 0, 3); layout.Controls.Add(footer, 0, 4); dialog.Controls.Add(layout);

                Action<ProductionEquipmentDto, IList<ProductionTicketDto>> applyMachine = (machine, machineTickets) =>
                {
                    selectedMachine = machine;
                    machineName.Text = machine.MachineName;
                    model.Text = "Model / category: " + (string.IsNullOrWhiteSpace(machine.MachineType) ? "Not specified" : machine.MachineType);
                    var displayedStatus = EquipmentDisplayStatus(machine);
                    machineStatus.Text = displayedStatus;
                    var statusFill = displayedStatus == "Operational" ? Color.FromArgb(220, 252, 231) : displayedStatus == "Maintenance" || displayedStatus == "At Capacity" ? Color.FromArgb(254, 243, 199) : displayedStatus == "Busy" ? Color.FromArgb(226, 232, 240) : Color.FromArgb(254, 226, 226);
                    var statusFore = displayedStatus == "Operational" ? Color.FromArgb(22, 163, 74) : displayedStatus == "Maintenance" || displayedStatus == "At Capacity" ? Color.FromArgb(217, 119, 6) : displayedStatus == "Busy" ? Blue : Color.FromArgb(220, 38, 38);
                    machineStatus.SetColors(statusFill, statusFore);
                    var loadPercent = Math.Min(100, Math.Max(0, (int)Math.Round(machine.ActiveJobs * 100d / 8d)));
                    loadLabel.Text = "Utilization · " + loadPercent + "% (8-job load scale)";
                    loadBar.Width = (int)Math.Round(loadTrack.ClientSize.Width * loadPercent / 100d);
                    completedToday.Text = "Completed today: " + machine.CompletedToday.ToString("N0");
                    completedWeek.Text = "Completed this week: " + machine.CompletedThisWeek.ToString("N0");
                    materialLabel.Text = "Recorded materials: " + (string.IsNullOrWhiteSpace(machine.RecordedMaterials) ? "No completed material history" : machine.RecordedMaterials);
                    if (!maintenanceNotes.Focused) maintenanceNotes.Text = machine.DowntimeReason;
                    if (statusChoice.SelectedItem == null || !string.Equals(Convert.ToString(statusChoice.SelectedItem), machine.Status, StringComparison.OrdinalIgnoreCase))
                        statusChoice.SelectedItem = string.Equals(machine.Status, "Maintenance", StringComparison.OrdinalIgnoreCase) ? "Maintenance" : "Operational";
                    statusChoice.Enabled = machine.CanUpdateStatus;
                    save.Enabled = machine.CanUpdateStatus;
                    var table = new DataTable(); table.Columns.Add("PrintOrderId", typeof(int)); table.Columns.Add("Ticket", typeof(string)); table.Columns.Add("Client", typeof(string)); table.Columns.Add("Specs", typeof(string)); table.Columns.Add("Quantity", typeof(string)); table.Columns.Add("Due", typeof(string));
                    foreach (var ticket in machineTickets.Where(t => string.Equals(t.EquipmentName, machine.MachineName, StringComparison.OrdinalIgnoreCase) && (string.Equals(t.ProductionStatus, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(t.ProductionStatus, "Printing", StringComparison.OrdinalIgnoreCase))).OrderBy(t => t.DueDate))
                        table.Rows.Add(ticket.PrintOrderId, ticket.TicketNumber, ticket.ClientName, ticket.ProductCategory + " · " + ticket.Specifications, ticket.Quantity.ToString("N0"), ticket.DueDate.HasValue ? ticket.DueDate.Value.ToLocalTime().ToString("dd MMM  h:mm tt") : "Not set");
                    BindGridPreservingState(jobsGrid, table, "PrintOrderId");
                };
                applyMachine(selectedMachine, currentTickets ?? new List<ProductionTicketDto>());

                save.Click += delegate
                {
                    var status = Convert.ToString(statusChoice.SelectedItem);
                    if (status != "Operational" && status != "Maintenance") { MessageBox.Show(dialog, "Choose Operational or Maintenance.", "Machine status", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (status == "Maintenance" && string.IsNullOrWhiteSpace(maintenanceNotes.Text)) { MessageBox.Show(dialog, "Enter a maintenance note before changing the machine status.", "Machine status", MessageBoxButtons.OK, MessageBoxIcon.Warning); maintenanceNotes.Focus(); return; }
                    try { saveStatus(status, status == "Maintenance" ? maintenanceNotes.Text.Trim() : string.Empty); dialog.DialogResult = DialogResult.OK; dialog.Close(); }
                    catch (Exception exception) { ShowError(dialog, "The machine status could not be updated.", exception); }
                };
                dialog.CancelButton = close;

                var refreshTimer = new System.Windows.Forms.Timer { Interval = 5000 };
                var refreshing = false;
                refreshTimer.Tick += async delegate
                {
                    if (refreshing || refreshSnapshot == null || dialog.IsDisposed) return;
                    refreshing = true;
                    try
                    {
                        var snapshot = await refreshSnapshot();
                        if (dialog.IsDisposed || snapshot == null) return;
                        var refreshedMachine = snapshot.Item2.FirstOrDefault(e => e.EquipmentId == selectedMachine.EquipmentId);
                        if (refreshedMachine != null) applyMachine(refreshedMachine, snapshot.Item1 ?? new List<ProductionTicketDto>());
                    }
                    catch (Exception exception)
                    {
                        refreshTimer.Stop();
                        if (!dialog.IsDisposed) ShowError(dialog, "Live machine analytics could not be refreshed.", exception);
                    }
                    finally { refreshing = false; }
                };
                dialog.FormClosed += delegate { refreshTimer.Stop(); refreshTimer.Dispose(); };
                if (refreshSnapshot != null) refreshTimer.Start();
                return dialog.ShowDialog(this) == DialogResult.OK;
            }
        }

        private static bool HasSameSchema(DataTable first, DataTable second)
        {
            if (first.Columns.Count != second.Columns.Count) return false;
            for (var index = 0; index < first.Columns.Count; index++)
                if (first.Columns[index].ColumnName != second.Columns[index].ColumnName || first.Columns[index].DataType != second.Columns[index].DataType) return false;
            return true;
        }
        protected static string ReadText(DataRow row, string name) { return row != null && row.Table != null && row.Table.Columns.Contains(name) && !row.IsNull(name) ? Convert.ToString(row[name]) ?? string.Empty : string.Empty; }
        protected static int ReadInt(DataRow row, string name, int fallback) { int value; return int.TryParse(ReadText(row, name), out value) && value > 0 ? value : fallback; }
        protected static int Int(DataRow row, string name) { int value; return int.TryParse(ReadText(row, name), out value) ? value : 0; }

        protected static DataTable ToTable<T>(IEnumerable<T> rows)
        {
            var table = new DataTable();
            if (rows == null) return table;
            foreach (var row in rows)
            {
                var values = row.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(row, null) ?? DBNull.Value);
                foreach (var item in values) if (!table.Columns.Contains(item.Key)) table.Columns.Add(item.Key, Nullable.GetUnderlyingType(row.GetType().GetProperty(item.Key).PropertyType) ?? row.GetType().GetProperty(item.Key).PropertyType);
                var dataRow = table.NewRow(); foreach (var item in values) dataRow[item.Key] = item.Value; table.Rows.Add(dataRow);
            }
            return table;
        }

        protected static void ShowError(IWin32Window owner, string title, Exception exception)
        { MessageBox.Show(owner, exception.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error); }

        private sealed class ApiError { public string Error { get; set; } }
    }
}