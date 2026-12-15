using System;
using System.Collections.Generic;
using System.Collections;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Xml.Linq;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;

namespace PrintCraftCrm.Forms.Admin
{
    public abstract class AdminFormBase : Form
    {
        protected static readonly Color Navy = Color.FromArgb(15, 23, 42);
        protected static readonly Color Blue = Color.FromArgb(30, 58, 138);
        protected static readonly Color Orange = Color.FromArgb(249, 115, 22);
        protected static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        protected static readonly Color Border = Color.FromArgb(203, 213, 225);
        protected static readonly Color Muted = Color.FromArgb(100, 116, 139);
        protected readonly DataRow User;
        protected readonly LoginForm LoginForm;
        protected readonly int AdminUserId;
        protected readonly int CompanyId;
        protected readonly string Username;
        protected readonly string StaffName;
        protected readonly Panel PageHost;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private static readonly string[] Modules = { "BI & Sales Analytics", "Executive Reports", "Service Catalog", "Suppliers & Costs", "Client Tiers", "Promos & Discounts", "Loyalty Program", "Manage Branches" };

        protected AdminFormBase(DataRow user, LoginForm loginForm, string currentPage)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            User = user; LoginForm = loginForm;
            AdminUserId = ReadInt(user, "UserId", 0); CompanyId = ReadInt(user, "CompanyId", 1);
            Username = ReadText(user, "Username"); StaffName = ReadText(user, "FullName");
            Text = "PrintCraft CRM | Admin"; AutoScaleMode = AutoScaleMode.Dpi; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; WindowState = FormWindowState.Maximized; MinimumSize = new Size(900, 560); BackColor = Canvas; Font = new Font("Segoe UI", 9.5F);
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
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy };
            var side = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); side.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); side.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            var brand = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(16, 20, 12, 10) };
            brand.Controls.Add(new PrintCraftCrm.UI.BrandLogoMark { Location = new Point(16, 20), Size = new Size(40, 40) });
            brand.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            brand.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false });
            var workspace = new Label { Text = "ADMINISTRATION", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, BackColor = Navy, Margin = Padding.Empty, UseMnemonic = false };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0) };
            foreach (var module in Modules)
            {
                if (!CanOpenModule(module)) continue;
                AddNavigation(nav, module, currentPage);
            }
            nav.Resize += delegate { foreach (Control item in nav.Controls) item.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            var footer = new Label { Text = "PRINTCRAFT / ALL BRANCHES\r\nAdministrator workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), BackColor = Navy, UseMnemonic = false, Margin = Padding.Empty };
            side.Controls.Add(brand, 0, 0); side.Controls.Add(workspace, 0, 1); side.Controls.Add(nav, 0, 2); side.Controls.Add(footer, 0, 3); sidebar.Controls.Add(side);
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var top = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0) };
            var badge = new PrintCraftCrm.UI.RoundedPanel { Size = new Size(258, 38), BackColor = Navy, BorderColor = Border, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 13) };
            badge.Controls.Add(new Label { Text = (string.IsNullOrWhiteSpace(StaffName) ? "Administrator" : StaffName) + " · Admin", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false });
            var signOut = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Navy, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Padding = Padding.Empty };
            signOut.FlatAppearance.BorderColor = Border; signOut.FlatAppearance.BorderSize = 1; signOut.Click += delegate { SignOut(); };
            var date = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy").ToUpperInvariant() + "  |  PrintCraft - Main Branch", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            top.Controls.Add(badge); top.Controls.Add(signOut); top.Controls.Add(date);
            top.Resize += delegate { signOut.Left = top.ClientSize.Width - signOut.Width - 20; badge.Left = signOut.Left - badge.Width - 10; date.Left = Math.Max(20, badge.Left - date.Width - 24); };
            var pageHost = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), AutoScroll = true };
            right.Controls.Add(top, 0, 0); right.Controls.Add(pageHost, 0, 1); root.Controls.Add(sidebar, 0, 0); root.Controls.Add(right, 1, 0); Controls.Add(root); return pageHost;
        }

        private void AddNavigation(Control parent, string title, string current)
        {
            var selected = string.Equals(title, current, StringComparison.OrdinalIgnoreCase);
            var button = new Button { Text = title, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = selected ? Color.White : Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, Tag = selected, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0; button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += delegate(object sender, PaintEventArgs e) { var item = (Button)sender; var rect = new Rectangle(2, 2, item.Width - 5, item.Height - 5); using (var path = PrintCraftCrm.UI.SaaSThemeHelper.RoundedPath(rect, 9)) using (var brush = new SolidBrush(Convert.ToBoolean(item.Tag) ? Blue : item.BackColor)) e.Graphics.FillPath(brush, path); if (Convert.ToBoolean(item.Tag)) using (var brush = new SolidBrush(Orange)) e.Graphics.FillRectangle(brush, rect.X, rect.Y + 7, 4, rect.Height - 14); TextRenderer.DrawText(e.Graphics, item.Text, item.Font, new Rectangle(14, 0, item.Width - 22, item.Height), item.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); };
            button.Click += delegate { OpenModule(title); }; parent.Controls.Add(button);
        }

        protected void OpenModule(string title)
        {
            if (!CanOpenModule(title)) return;
            Form next = null;
            if (title == "BI & Sales Analytics") next = new BiSalesAnalyticsForm(User, LoginForm);
            else if (title == "Executive Reports") next = new ExecutiveReportsForm(User, LoginForm);
            else if (title == "Service Catalog") next = new ServiceCatalogForm(User, LoginForm);
            else if (title == "Suppliers & Costs") next = new SuppliersCostsForm(User, LoginForm);
            else if (title == "Client Tiers") next = new ClientTiersForm(User, LoginForm);
            else if (title == "Promos & Discounts") next = new PromosDiscountsForm(User, LoginForm);
            else if (title == "Loyalty Program") next = new LoyaltyProgramForm(User, LoginForm);
            else if (title == "Manage Branches") next = new ManageBranchesForm(User, LoginForm);
            if (next != null) { next.Show(); Hide(); }
        }

        private static bool CanOpenModule(string title)
        {
            if (title == "Manage Branches") return SubscriptionFeatureGate.CanUseBranching;
            if (title == "Promos & Discounts" || title == "Loyalty Program") return SubscriptionFeatureGate.CanUseActions;
            if (title == "Executive Reports") return SubscriptionFeatureGate.CanUseBusinessIntelligence;
            return true;
        }

        protected void SignOut()
        {
            var forms = Application.OpenForms.Cast<Form>().Where(f => f != null && f != LoginForm && f.GetType().Namespace == "PrintCraftCrm.Forms.Admin").ToArray();
            foreach (var form in forms) if (!form.IsDisposed) form.Close();
            if (LoginForm != null && !LoginForm.IsDisposed) { LoginForm.Show(); LoginForm.BringToFront(); LoginForm.Activate(); }
        }

        protected List<Dictionary<string, object>> ApiGetRows(string path)
        {
            return ApiRequest<List<Dictionary<string, object>>>("GET", path, null) ?? new List<Dictionary<string, object>>();
        }

        protected T ApiGet<T>(string path) { return ApiRequest<T>("GET", path, null); }
        protected T ApiPut<T>(string path, object payload) { return ApiRequest<T>("PUT", path, payload); }
        protected T ApiPost<T>(string path, object payload) { return ApiRequest<T>("POST", path, payload); }

        private T ApiRequest<T>(string method, string path, object payload)
        {
            var baseUri = LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, path.TrimStart('/'))); request.Method = method; request.Accept = "application/json"; request.ContentType = "application/json; charset=utf-8"; request.Headers["X-Company-Id"] = CompanyId.ToString(System.Globalization.CultureInfo.InvariantCulture); request.Timeout = 20000; request.ReadWriteTimeout = 20000;
            if (payload != null) { var bytes = Encoding.UTF8.GetBytes(Json.Serialize(payload)); request.ContentLength = bytes.Length; using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length); }
            try { using (var response = (HttpWebResponse)request.GetResponse()) using (var reader = new StreamReader(response.GetResponseStream())) return Json.Deserialize<T>(reader.ReadToEnd()); }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse; if (response == null) throw;
                using (response) using (var reader = new StreamReader(response.GetResponseStream())) { var body = reader.ReadToEnd(); try { var error = Json.Deserialize<Dictionary<string, object>>(body); throw new InvalidOperationException(error != null && error.ContainsKey("error") ? Convert.ToString(error["error"]) : "Admin API request failed (" + (int)response.StatusCode + ").", exception); } catch (InvalidOperationException) { throw; } catch { throw new InvalidOperationException("Admin API request failed (" + (int)response.StatusCode + "). " + body, exception); } }
            }
        }

        protected static DataTable ToDataTable(IEnumerable<Dictionary<string, object>> records)
        {
            var rows = records == null ? new List<Dictionary<string, object>>() : records.ToList(); var table = new DataTable();
            foreach (var key in rows.SelectMany(r => r.Keys).Distinct(StringComparer.OrdinalIgnoreCase)) table.Columns.Add(key, typeof(object));
            foreach (var record in rows) { var row = table.NewRow(); foreach (var pair in record) if (table.Columns.Contains(pair.Key)) row[pair.Key] = pair.Value ?? DBNull.Value; table.Rows.Add(row); }
            return table;
        }

        protected static DataTable ToDataTable(object records)
        {
            var rows = new List<Dictionary<string, object>>();
            var items = records as IEnumerable;
            if (items == null) return new DataTable();
            foreach (var item in items)
            {
                var row = item as Dictionary<string, object>;
                if (row != null) rows.Add(row);
            }
            return ToDataTable(rows);
        }

        protected static int ReadInt(DataRow row, string name, int fallback) { int value; return int.TryParse(ReadText(row, name), out value) && value > 0 ? value : fallback; }
        protected static string ReadText(DataRow row, string name) { return row != null && row.Table != null && row.Table.Columns.Contains(name) && !row.IsNull(name) ? Convert.ToString(row[name]) ?? string.Empty : string.Empty; }
        protected static string Q(string value) { return Uri.EscapeDataString(value ?? string.Empty); }
        protected static Button ActionButton(string text, bool primary) { var button = new Button { Text = text, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Blue, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand }; button.FlatAppearance.BorderColor = primary ? Orange : Border; button.FlatAppearance.BorderSize = 1; return button; }
        protected static PrintCraftCrm.UI.RoundedPanel Card(string title) { var card = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = new Padding(0, 0, 10, 10) }; card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 28, ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) }); return card; }

        protected static void ApplyAdminGridStyle(DataGridView grid)
        {
            if (grid == null) throw new ArgumentNullException("grid");
            PrintCraftCrm.UI.SaaSThemeHelper.ApplyUnifiedGridStyle(grid);
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(226, 232, 240);
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersHeight = 40;
            grid.RowTemplate.Height = 46;
            grid.BackgroundColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), SelectionBackColor = Color.FromArgb(248, 250, 252), SelectionForeColor = Muted, Alignment = DataGridViewContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 4, 0) };
            grid.DefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.White, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F), SelectionBackColor = Color.FromArgb(239, 246, 255), SelectionForeColor = Navy, Padding = new Padding(8, 0, 4, 0) };
            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.White, ForeColor = Navy, SelectionBackColor = Color.FromArgb(239, 246, 255), SelectionForeColor = Navy };
            Action configureColumns = delegate
            {
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    column.HeaderText = HumanizeColumnName(column.Name);
                    if (column.ValueType == typeof(DateTime) || column.Name.EndsWith("Date", StringComparison.OrdinalIgnoreCase) || column.Name.EndsWith("At", StringComparison.OrdinalIgnoreCase)) column.DefaultCellStyle.Format = "dd MMM yyyy";
                }
            };
            configureColumns();
            grid.DataBindingComplete += delegate { configureColumns(); };
        }

        private static string HumanizeColumnName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return name;
            var result = new StringBuilder();
            for (var index = 0; index < name.Length; index++)
            {
                var current = name[index];
                if (current == '_') { result.Append(' '); continue; }
                if (index > 0 && char.IsUpper(current) && (char.IsLower(name[index - 1]) || index + 1 < name.Length && char.IsLower(name[index + 1]))) result.Append(' ');
                result.Append(current);
            }
            return result.ToString().ToUpperInvariant();
        }

        private static GraphicsPath RoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var diameter = Math.Max(1, radius * 2);
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
