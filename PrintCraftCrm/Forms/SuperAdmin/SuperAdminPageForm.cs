using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public abstract class SuperAdminPageForm : Form
    {
        protected static readonly Color Navy = Color.FromArgb(15, 23, 42);
        protected static readonly Color Blue = Color.FromArgb(30, 58, 138);
        protected static readonly Color Orange = Color.FromArgb(249, 115, 22);
        protected static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        protected static readonly Color Border = Color.FromArgb(203, 213, 225);
        protected static readonly Color Muted = Color.FromArgb(100, 116, 139);
        protected readonly DataRow User;
        protected readonly LoginForm LoginForm;
        protected readonly int CompanyId;
        protected readonly int StaffUserId;
        protected readonly string Username;
        protected readonly string StaffName;
        protected readonly Panel PageHost;
        private readonly List<Button> navigationButtons = new List<Button>();
        private Button activeNavigation;
        protected static readonly string[] Navigation = { "Dashboard", "View Sales Analytics", "Manage Administrative Credentials", "Manage System Subscriptions", "Manage Platform Terms & Policies", "Manage Cloud Sync & DB Health", "View Audit Logs" };

        protected SuperAdminPageForm(DataRow user, LoginForm loginForm, string currentPage)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            User = user;
            LoginForm = loginForm;
            CompanyId = ReadInt("CompanyId", 1);
            StaffUserId = ReadInt("StaffUserId", 0);
            Username = ReadText("Username");
            StaffName = ReadText("FullName");
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | Super Admin";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            PageHost = BuildShell(currentPage);
        }

        protected void ShowPageError(string message, Exception exception)
        {
            MessageBox.Show(this, message + " " + exception.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        protected static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Margin = new Padding(4) };
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(234, 88, 12) : Canvas;
            button.FlatAppearance.BorderColor = primary ? Orange : Border;
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        protected static void ConfigureBorderlessModal(Form dialog, Button cancelButton)
        {
            SaaSThemeHelper.ConfigureBorderlessModal(dialog, cancelButton);
        }

        protected static Button DarkActionButton(string text)
        {
            var button = new Button { Text = text, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Margin = new Padding(4) };
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.FlatAppearance.BorderColor = Navy;
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        protected static DataGridView CreateGrid()
        {
            var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            SaaSThemeHelper.ApplyUnifiedGridStyle(grid);
            return grid;
        }

        protected static void ConfigureGovernanceGrid(DataGridView grid, params string[] pillColumns)
        {
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.RowTemplate.Height = 46;
            grid.DataBindingComplete += delegate
            {
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    column.HeaderText = column.HeaderText.Replace('_', ' ').ToUpperInvariant();
                    if (column.ValueType == typeof(DateTime)) column.DefaultCellStyle.Format = "dd MMM yyyy hh:mm tt";
                }
            };
            if (pillColumns == null || pillColumns.Length == 0) return;
            var names = new HashSet<string>(pillColumns, StringComparer.OrdinalIgnoreCase);
            grid.CellPainting += delegate(object sender, DataGridViewCellPaintingEventArgs e)
            {
                if (e.RowIndex < 0 || !names.Contains(grid.Columns[e.ColumnIndex].Name) || e.Value == null) return;
                var text = Convert.ToString(e.Value) ?? string.Empty;
                var fill = Color.FromArgb(241, 245, 249); var fore = Color.FromArgb(71, 85, 105);
                if (text.Equals("Healthy", StringComparison.OrdinalIgnoreCase) || text.Equals("Published", StringComparison.OrdinalIgnoreCase) || text.Equals("Success", StringComparison.OrdinalIgnoreCase) || text.Equals("Active", StringComparison.OrdinalIgnoreCase)) { fill = Color.FromArgb(220, 252, 231); fore = Color.FromArgb(21, 128, 61); }
                else if (text.Equals("Degraded", StringComparison.OrdinalIgnoreCase) || text.Equals("Draft", StringComparison.OrdinalIgnoreCase) || text.Equals("Warning", StringComparison.OrdinalIgnoreCase) || text.Equals("Renewal due", StringComparison.OrdinalIgnoreCase) || text.Equals("Required", StringComparison.OrdinalIgnoreCase)) { fill = Color.FromArgb(254, 243, 199); fore = Color.FromArgb(180, 83, 9); }
                else if (text.Equals("Blocked", StringComparison.OrdinalIgnoreCase) || text.Equals("Suspended", StringComparison.OrdinalIgnoreCase) || text.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)) { fill = Color.FromArgb(254, 226, 226); fore = Color.FromArgb(185, 28, 28); }
                e.PaintBackground(e.CellBounds, true);
                var size = TextRenderer.MeasureText(text, grid.Font);
                var scale = grid.DeviceDpi / 96f;
                var horizontalInset = (int)Math.Round(6 * scale);
                var pillHeight = (int)Math.Round(22 * scale);
                var width = Math.Min(e.CellBounds.Width - horizontalInset * 2, size.Width + (int)Math.Round(18 * scale));
                var rect = new Rectangle(e.CellBounds.X + Math.Max(horizontalInset, (e.CellBounds.Width - width) / 2), e.CellBounds.Y + (e.CellBounds.Height - pillHeight) / 2, width, pillHeight);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(rect, Math.Max(1, (int)Math.Round(10 * scale)))) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font(grid.Font, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, font, rect, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                e.Handled = true;
            };
        }

        protected static DateTime ToPht(DateTime value)
        {
            var utc = value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time"));
        }

        protected static string PhtDateTime(DateTime? value, string format = "dd MMM yyyy, hh:mm tt")
        {
            return value.HasValue ? ToPht(value.Value).ToString(format, System.Globalization.CultureInfo.InvariantCulture) + " PHT" : "—";
        }

        protected static Panel Surface()
        {
            var panel = new RoundedSurface();
            panel.Dock = DockStyle.Fill;
            return panel;
        }

        protected static Panel Card(Control content, Padding padding)
        {
            var panel = Surface(); panel.Padding = padding; panel.Margin = Padding.Empty; panel.Controls.Add(content); return panel;
        }

        protected static Panel PageHeading(string title, string subtitle)
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            var breadcrumb = title == "Dashboard" ? "WORKSPACE  /  SUPERADMIN  /  DASHBOARD" : title == "Sales Analytics" ? "WORKSPACE  /  SUPERADMIN  /  SALES ANALYTICS" : title == "Administrative Credentials" ? "WORKSPACE  /  SUPERADMIN  /  CREDENTIALS" : title == "System Subscriptions" ? "WORKSPACE  /  SUPERADMIN  /  SUBSCRIPTIONS" : title == "Platform Terms & Policies" ? "WORKSPACE  /  SUPERADMIN  /  POLICIES" : title == "Cloud Sync & DB Health" ? "WORKSPACE  /  SUPERADMIN  /  CLOUD SYNC" : title == "Audit Logs" ? "WORKSPACE  /  SUPERADMIN  /  AUDIT LOGS" : "WORKSPACE  /  SUPERADMIN";
            heading.Controls.Add(new Label { Text = breadcrumb, AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = title, AutoSize = false, Location = new Point(0, 18), Size = new Size(700, 34), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false, AutoEllipsis = true });
            if (!string.IsNullOrEmpty(subtitle)) heading.Controls.Add(new Label { Text = subtitle, AutoSize = false, Location = new Point(2, 56), Size = new Size(760, 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), UseMnemonic = false, AutoEllipsis = true });
            return heading;
        }

        protected static TextBox Input(Control parent, string label, int x, int y, int width, string placeholder, string value)
        {
            parent.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var box = new TextBox { Location = new Point(x, y + 22), Size = new Size(width, 36), MaxLength = label.IndexOf("PASSWORD", StringComparison.OrdinalIgnoreCase) >= 0 ? 255 : 120, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = value ?? string.Empty };
            if (string.IsNullOrEmpty(value)) SetPlaceholder(box, placeholder);
            parent.Controls.Add(box);
            return box;
        }

        protected static void SetPlaceholder(TextBox box, string placeholder)
        {
            box.Text = placeholder; box.ForeColor = Muted;
            box.GotFocus += delegate { if (box.Text == placeholder) { box.Clear(); box.ForeColor = Navy; } };
            box.LostFocus += delegate { if (string.IsNullOrWhiteSpace(box.Text)) { box.Text = placeholder; box.ForeColor = Muted; } };
        }

        protected static string InputValue(TextBox box, string placeholder) { return box == null || box.Text == placeholder ? string.Empty : box.Text.Trim(); }

        private Panel BuildShell(string currentPage)
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = Padding.Empty };
            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            var brand = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            brand.Controls.Add(new BrandLogoMark { Location = new Point(16, 20), Size = new Size(40, 40) });
            brand.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            brand.Controls.Add(new Label { Text = "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false });
            left.Controls.Add(brand, 0, 0);
            left.Controls.Add(new Label { Text = "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty }, 0, 1);
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            foreach (var name in Navigation) AddNavButton(nav, name, name == currentPage);
            nav.Resize += delegate { foreach (Control control in nav.Controls) control.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            left.Controls.Add(nav, 0, 2);
            left.Controls.Add(new Label { Text = "PRINTCRAFT / SUPER ADMIN\r\nPlatform operations workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty }, 0, 3);
            sidebar.Controls.Add(left);
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var top = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            var badge = new RoundedBadge { Size = new Size(238, 38), Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            badge.Controls.Add(new Label { Text = "Sage Platform · SuperAdmin", Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, BackColor = Color.Transparent });
            var signout = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Navy, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Padding = Padding.Empty };
            signout.FlatAppearance.BorderColor = Border; signout.FlatAppearance.BorderSize = 1; signout.Click += delegate { SignOut(); };
            var date = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy").ToUpperInvariant() + "  |  PrintCraft - Platform Operations", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            top.Controls.Add(badge); top.Controls.Add(signout); top.Controls.Add(date);
            top.Resize += delegate { signout.Left = top.ClientSize.Width - signout.Width - 20; badge.Left = signout.Left - badge.Width - 10; date.Left = Math.Max(20, badge.Left - date.Width - 24); };
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty, AutoScroll = true };
            right.Controls.Add(top, 0, 0); right.Controls.Add(host, 0, 1); root.Controls.Add(sidebar, 0, 0); root.Controls.Add(right, 1, 0); Controls.Add(root);
            return host;
        }

        private void AddNavButton(Control parent, string text, bool selected)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = selected ? Color.White : Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Tag = selected };
            button.FlatAppearance.BorderSize = 0; button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += delegate(object sender, PaintEventArgs e) { var b = (Button)sender; var rect = new Rectangle(2, 2, b.Width - 5, b.Height - 5); using (var path = RoundedPath(rect, 9)) using (var brush = new SolidBrush(Convert.ToBoolean(b.Tag) ? Blue : b.BackColor)) e.Graphics.FillPath(brush, path); if (Convert.ToBoolean(b.Tag)) using (var brush = new SolidBrush(Orange)) e.Graphics.FillRectangle(brush, rect.X, rect.Y + 7, 4, rect.Height - 14); TextRenderer.DrawText(e.Graphics, b.Text, b.Font, new Rectangle(14, 0, b.Width - 22, b.Height), b.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); };
            button.Click += delegate { NavigateTo(text); };
            navigationButtons.Add(button); parent.Controls.Add(button); if (selected) activeNavigation = button;
        }

        protected void NavigateTo(string destination)
        {
            var type = PageType(destination);
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (form == this || form.IsDisposed || form.GetType() != type) continue;
                form.Show(); form.WindowState = FormWindowState.Maximized; form.BringToFront(); form.Activate(); Hide(); return;
            }
            try
            {
                var target = (Form)Activator.CreateInstance(type, new object[] { User, LoginForm });
                target.Show(); target.WindowState = FormWindowState.Maximized; target.BringToFront(); target.Activate(); Hide();
            }
            catch (Exception exception)
            {
                var cause = exception is System.Reflection.TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                MessageBox.Show(this, "The " + destination + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Type PageType(string page)
        {
            switch (page)
            {
                case "Dashboard": return typeof(SuperAdminDashboardForm);
                case "View Sales Analytics": return typeof(SuperAdminSalesAnalyticsForm);
                case "Manage Administrative Credentials": return typeof(SuperAdminCredentialsForm);
                case "Manage System Subscriptions": return typeof(SuperAdminSubscriptionsForm);
                case "Manage Platform Terms & Policies": return typeof(SuperAdminPoliciesForm);
                case "Manage Cloud Sync & DB Health": return typeof(SuperAdminCloudHealthForm);
                case "View Audit Logs": return typeof(SuperAdminAuditLogsForm);
                default: return null;
            }
        }

        private void SignOut()
        {
            var roleForms = Application.OpenForms.Cast<Form>().Where(form => form != null && form != LoginForm && form.GetType().Namespace != null && form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.SuperAdmin", StringComparison.Ordinal)).ToArray();
            foreach (var form in roleForms) if (!form.IsDisposed) form.Close();
            if (!IsDisposed) Close();
            if (LoginForm != null && !LoginForm.IsDisposed) { if (LoginForm.WindowState == FormWindowState.Minimized) LoginForm.WindowState = FormWindowState.Normal; LoginForm.Show(); LoginForm.BringToFront(); LoginForm.Activate(); }
        }

        private string ReadText(string column) { return User.Table != null && User.Table.Columns.Contains(column) && !User.IsNull(column) ? Convert.ToString(User[column]) : string.Empty; }
        private int ReadInt(string column, int fallback) { int value; return int.TryParse(ReadText(column), out value) && value > 0 ? value : fallback; }
        private static GraphicsPath RoundedPath(Rectangle rect, int radius) { var path = new GraphicsPath(); var d = radius * 2; path.AddArc(rect.X, rect.Y, d, d, 180, 90); path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90); path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90); path.CloseFigure(); return path; }

        protected static StatusPillLabel CreateStatusPill(string text, string status)
        {
            return new StatusPillLabel(text, status);
        }

        private sealed class RoundedSurface : Panel
        {
            public RoundedSurface() { BackColor = Color.White; Resize += delegate { using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), 12)) { var old = Region; Region = new Region(path); if (old != null) old.Dispose(); } }; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), 12)) using (var brush = new SolidBrush(Color.White)) e.Graphics.FillPath(brush, path); }
            protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), 12)) using (var pen = new Pen(Border)) e.Graphics.DrawPath(pen, path); }
        }

        private sealed class RoundedBadge : Panel
        {
            public RoundedBadge() { BackColor = Navy; }
            protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1)); }
        }

        protected sealed class StatusPillLabel : Label
        {
            public StatusPillLabel(string text, string status)
            {
                AutoSize = true;
                TextAlign = ContentAlignment.MiddleCenter;
                Padding = new Padding(8, 3, 8, 3);
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
                UseMnemonic = false;
                SetStatus(text, status);
                Resize += delegate { UpdateRegion(); };
            }

            public void SetStatus(string text, string status)
            {
                Text = text ?? string.Empty;
                var normalized = status ?? string.Empty;
                if (normalized.Equals("Healthy", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Success", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Published", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Active", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Good", StringComparison.OrdinalIgnoreCase))
                {
                    BackColor = Color.FromArgb(220, 252, 231); ForeColor = Color.FromArgb(21, 128, 61);
                }
                else if (normalized.Equals("Alert", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Blocked", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Critical", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Suspended", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    BackColor = Color.FromArgb(254, 226, 226); ForeColor = Color.FromArgb(185, 28, 28);
                }
                else if (normalized.Equals("Warning", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Degraded", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Draft", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Needs review", StringComparison.OrdinalIgnoreCase) || normalized.Equals("Quiet", StringComparison.OrdinalIgnoreCase) || normalized.Equals("No data", StringComparison.OrdinalIgnoreCase))
                {
                    BackColor = Color.FromArgb(254, 243, 199); ForeColor = Color.FromArgb(180, 83, 9);
                }
                else
                {
                    BackColor = Color.FromArgb(241, 245, 249); ForeColor = Color.FromArgb(71, 85, 105);
                }
                UpdateRegion();
                Invalidate();
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Math.Max(1, Height / 2)))
                using (var brush = new SolidBrush(BackColor)) e.Graphics.FillPath(brush, path);
            }

            private void UpdateRegion()
            {
                if (Width <= 0 || Height <= 0) return;
                using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Math.Max(1, Height / 2)))
                {
                    var previous = Region;
                    Region = new Region(path);
                    if (previous != null) previous.Dispose();
                }
            }
        }
    }
}
